<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;
use App\Services\NotificationService;
use PDO;
use RuntimeException;

/**
 * Tiếp nhận Góp ý, Phản hồi & Báo lỗi từ Người dùng (Nội bộ + Cổng Doanh nghiệp) gửi ADMIN.
 */
final class FeedbackController
{
    private const MAX_SCREENSHOT_BYTES = 5 * 1024 * 1024; // 5 MB

    /** @var array<int, string> */
    private const VALID_TYPES = ['ERROR', 'FEEDBACK', 'IMPROVEMENT'];

    /** @var array<int, string> */
    private const VALID_SEVERITIES = ['LOW', 'MEDIUM', 'HIGH', 'CRITICAL'];

    /** @var array<int, string> */
    private const VALID_STATUSES = ['NEW', 'IN_PROGRESS', 'RESOLVED', 'CLOSED'];

    // =========================================================================
    // STAFF ENDPOINTS
    // =========================================================================

    public function storeStaff(Request $request): void
    {
        $user = $request->user ?? [];
        $uid = (int) ($user['id'] ?? 0);
        if ($uid <= 0) {
            Response::error('UNAUTHENTICATED', 'Vui lòng đăng nhập.', 401);
        }

        $pdo = Database::pdo();
        $created = $this->createFeedbackRecord(
            $pdo,
            $request,
            'STAFF',
            $uid,
            (string) ($user['hoten'] ?: ($user['email'] ?? 'Cán bộ')),
            (string) ($user['email'] ?? ''),
            (string) ($user['ma_i'] ?? '')
        );

        AuditLogService::record(
            $request,
            sprintf('Gửi %s [%s]: %s', $created['report_type'], $created['report_code'], $created['title']),
            'cnhq_feedbacks',
            $pdo
        );

        Response::ok([
            'item' => $created,
            'message' => "Đã gửi phản hồi ({$created['report_code']}) tới Quản trị viên.",
        ], null, 201);
    }

    public function myStaff(Request $request): void
    {
        $uid = (int) ($request->user['id'] ?? 0);
        $pdo = Database::pdo();
        $stmt = $pdo->prepare(
            "SELECT id, report_code, report_type, severity, title, description, page_url, page_title,
                    error_detail, CASE WHEN screenshot_path IS NOT NULL AND screenshot_path <> '' THEN 1 ELSE 0 END AS has_screenshot,
                    status, admin_note, handled_by_name, handled_at, created_at, updated_at
             FROM cnhq_feedbacks
             WHERE reporter_type = 'STAFF' AND reporter_id = :uid
             ORDER BY id DESC
             LIMIT 100"
        );
        $stmt->execute([':uid' => $uid]);
        $items = $this->castFeedbackList($stmt->fetchAll());
        Response::ok(['items' => $items]);
    }

    public function screenshotStaff(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID phản hồi không hợp lệ.', 422);
        }
        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT * FROM cnhq_feedbacks WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::error('NOT_FOUND', 'Không tìm thấy phản hồi.', 404);
        }

        $uid = (int) ($request->user['id'] ?? 0);
        $perms = (array) ($request->user['permissions'] ?? []);
        $roles = (array) ($request->user['roles'] ?? []);
        $isAdmin = in_array('*', $perms, true)
            || in_array('system.feedback.manage', $perms, true)
            || in_array('SUPER_ADMIN', $roles, true);
        $isOwner = ($row['reporter_type'] === 'STAFF' && (int) $row['reporter_id'] === $uid);

        if (!$isAdmin && !$isOwner) {
            Response::error('FORBIDDEN', 'Bạn không có quyền xem tệp đính kèm này.', 403);
        }

        $this->streamScreenshot($row);
    }

    // =========================================================================
    // PORTAL CUSTOMER ENDPOINTS
    // =========================================================================

    public function storePortal(Request $request): void
    {
        $dn = $request->portalEnterprise;
        if ($dn === null) {
            Response::error('PORTAL_UNAUTHENTICATED', 'Chưa đăng nhập Cổng Doanh nghiệp.', 401);
        }

        $pdo = Database::pdo();
        $created = $this->createFeedbackRecord(
            $pdo,
            $request,
            'PORTAL',
            (int) $dn['id'],
            (string) ($dn['don_vi_de_nghi_cnhq_vn'] ?? ($dn['portal_username'] ?? 'Doanh nghiệp')),
            (string) ($dn['portal_email'] ?: ($dn['email_nhan_hoa_don'] ?? '')),
            ''
        );

        AuditLogService::record(
            $request,
            sprintf('DN gửi %s [%s]: %s', $created['report_type'], $created['report_code'], $created['title']),
            'cnhq_feedbacks',
            $pdo
        );

        Response::ok([
            'item' => $created,
            'message' => "Đã gửi phản hồi ({$created['report_code']}) tới Quản trị viên hệ thống.",
        ], null, 201);
    }

    public function myPortal(Request $request): void
    {
        $dn = $request->portalEnterprise;
        if ($dn === null) {
            Response::error('PORTAL_UNAUTHENTICATED', 'Chưa đăng nhập Cổng Doanh nghiệp.', 401);
        }
        $pdo = Database::pdo();
        $stmt = $pdo->prepare(
            "SELECT id, report_code, report_type, severity, title, description, page_url, page_title,
                    error_detail, CASE WHEN screenshot_path IS NOT NULL AND screenshot_path <> '' THEN 1 ELSE 0 END AS has_screenshot,
                    status, admin_note, handled_by_name, handled_at, created_at, updated_at
             FROM cnhq_feedbacks
             WHERE reporter_type = 'PORTAL' AND reporter_id = :dnid
             ORDER BY id DESC
             LIMIT 100"
        );
        $stmt->execute([':dnid' => (int) $dn['id']]);
        Response::ok(['items' => $this->castFeedbackList($stmt->fetchAll())]);
    }

    public function screenshotPortal(Request $request): void
    {
        $dn = $request->portalEnterprise;
        if ($dn === null) {
            Response::error('PORTAL_UNAUTHENTICATED', 'Chưa đăng nhập Cổng Doanh nghiệp.', 401);
        }
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID phản hồi không hợp lệ.', 422);
        }
        $pdo = Database::pdo();
        $stmt = $pdo->prepare("SELECT * FROM cnhq_feedbacks WHERE id = :id AND reporter_type = 'PORTAL' AND reporter_id = :dnid LIMIT 1");
        $stmt->execute([':id' => $id, ':dnid' => (int) $dn['id']]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::error('NOT_FOUND', 'Không tìm thấy phản hồi.', 404);
        }
        $this->streamScreenshot($row);
    }

    // =========================================================================
    // ADMIN MANAGEMENT ENDPOINTS
    // =========================================================================

    public function adminSummary(Request $request): void
    {
        $pdo = Database::pdo();
        try {
            $counts = $pdo->query(
                "SELECT
                    COUNT(*) AS total,
                    SUM(CASE WHEN status = 'NEW' THEN 1 ELSE 0 END) AS new_count,
                    SUM(CASE WHEN status = 'IN_PROGRESS' THEN 1 ELSE 0 END) AS in_progress_count,
                    SUM(CASE WHEN status IN ('RESOLVED', 'CLOSED') THEN 1 ELSE 0 END) AS resolved_count
                 FROM cnhq_feedbacks"
            )->fetch() ?: [];
        } catch (\Throwable) {
            $counts = [];
        }

        Response::ok([
            'total' => (int) ($counts['total'] ?? 0),
            'new_count' => (int) ($counts['new_count'] ?? 0),
            'in_progress_count' => (int) ($counts['in_progress_count'] ?? 0),
            'resolved_count' => (int) ($counts['resolved_count'] ?? 0),
        ]);
    }

    public function adminIndex(Request $request): void
    {
        $pdo = Database::pdo();
        $status = strtoupper(trim((string) $request->input('status', '')));
        $reportType = strtoupper(trim((string) $request->input('report_type', '')));
        $severity = strtoupper(trim((string) $request->input('severity', '')));
        $reporterType = strtoupper(trim((string) $request->input('reporter_type', '')));
        $q = trim((string) $request->input('q', ''));
        $page = max(1, (int) $request->input('page', 1));
        $perPage = min(100, max(10, (int) $request->input('per_page', 25)));
        $offset = ($page - 1) * $perPage;

        $where = ['1 = 1'];
        $params = [];

        if ($status !== '' && in_array($status, self::VALID_STATUSES, true)) {
            $where[] = 'status = :st';
            $params[':st'] = $status;
        }
        if ($reportType !== '' && in_array($reportType, self::VALID_TYPES, true)) {
            $where[] = 'report_type = :rt';
            $params[':rt'] = $reportType;
        }
        if ($severity !== '' && in_array($severity, self::VALID_SEVERITIES, true)) {
            $where[] = 'severity = :sev';
            $params[':sev'] = $severity;
        }
        if ($reporterType !== '' && in_array($reporterType, ['STAFF', 'PORTAL'], true)) {
            $where[] = 'reporter_type = :rpt';
            $params[':rpt'] = $reporterType;
        }
        if ($q !== '') {
            $where[] = '(report_code LIKE :q OR title LIKE :q OR description LIKE :q OR reporter_name LIKE :q OR page_url LIKE :q)';
            $params[':q'] = '%' . $q . '%';
        }

        $whereSql = implode(' AND ', $where);
        $cntStmt = $pdo->prepare("SELECT COUNT(*) FROM cnhq_feedbacks WHERE {$whereSql}");
        $cntStmt->execute($params);
        $totalFiltered = (int) $cntStmt->fetchColumn();

        $sql = "SELECT id, report_code, reporter_type, reporter_id, reporter_name, reporter_email, reporter_region,
                       report_type, severity, title, description, page_url, page_title, error_detail, browser_info,
                       CASE WHEN screenshot_path IS NOT NULL AND screenshot_path <> '' THEN 1 ELSE 0 END AS has_screenshot,
                       status, admin_note, handled_by_id, handled_by_name, handled_at, created_at, updated_at
                FROM cnhq_feedbacks
                WHERE {$whereSql}
                ORDER BY CASE status WHEN 'NEW' THEN 1 WHEN 'IN_PROGRESS' THEN 2 WHEN 'RESOLVED' THEN 3 ELSE 4 END ASC, id DESC
                LIMIT {$perPage} OFFSET {$offset}";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $items = $this->castFeedbackList($stmt->fetchAll());

        $counts = $pdo->query(
            "SELECT
                COUNT(*) AS total,
                SUM(CASE WHEN status = 'NEW' THEN 1 ELSE 0 END) AS new_count,
                SUM(CASE WHEN status = 'IN_PROGRESS' THEN 1 ELSE 0 END) AS in_progress_count,
                SUM(CASE WHEN status IN ('RESOLVED', 'CLOSED') THEN 1 ELSE 0 END) AS resolved_count
             FROM cnhq_feedbacks"
        )->fetch() ?: [];

        Response::ok([
            'items' => $items,
            'summary' => [
                'total' => (int) ($counts['total'] ?? 0),
                'new_count' => (int) ($counts['new_count'] ?? 0),
                'in_progress_count' => (int) ($counts['in_progress_count'] ?? 0),
                'resolved_count' => (int) ($counts['resolved_count'] ?? 0),
            ],
        ], [
            'page' => $page,
            'per_page' => $perPage,
            'total' => $totalFiltered,
        ]);
    }

    public function adminUpdate(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID phản hồi không hợp lệ.', 422);
        }

        $status = strtoupper(trim((string) $request->input('status', '')));
        if (!in_array($status, self::VALID_STATUSES, true)) {
            Response::error('VALIDATION_ERROR', 'Trạng thái xử lý không hợp lệ.', 422);
        }
        $adminNote = trim((string) $request->input('admin_note', ''));

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT * FROM cnhq_feedbacks WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $existing = $stmt->fetch();
        if (!$existing) {
            Response::error('NOT_FOUND', 'Không tìm thấy phản hồi.', 404);
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? 'Quản trị viên');

        $pdo->prepare(
            'UPDATE cnhq_feedbacks
             SET status = :st,
                 admin_note = :note,
                 handled_by_id = :hid,
                 handled_by_name = :hname,
                 handled_at = NOW()
             WHERE id = :id'
        )->execute([
            ':st' => $status,
            ':note' => $adminNote !== '' ? $adminNote : null,
            ':hid' => $actorId > 0 ? $actorId : null,
            ':hname' => $actorName,
            ':id' => $id,
        ]);

        // Thông báo lại cho cán bộ gửi biết khi Admin cập nhật trạng thái/trả lời
        if ($existing['reporter_type'] === 'STAFF' && !empty($existing['reporter_id'])) {
            $statusLabel = match ($status) {
                'IN_PROGRESS' => 'Đang xử lý',
                'RESOLVED' => 'Đã khắc phục',
                'CLOSED' => 'Đã đóng',
                default => 'Mới tiếp nhận',
            };
            $msg = "Quản trị viên {$actorName} đã cập nhật trạng thái thành \"{$statusLabel}\""
                . ($adminNote !== '' ? ": {$adminNote}" : '.');
            NotificationService::notifyUsers(
                $pdo,
                [(int) $existing['reporter_id']],
                'FEEDBACK_UPDATED',
                "Phản hồi {$existing['report_code']}: {$statusLabel}",
                $msg,
                null,
                null,
                '/dossiers',
                'system',
                $actorId,
                $actorName
            );
        }

        AuditLogService::record(
            $request,
            sprintf('Cập nhật phản hồi %s -> %s', (string) $existing['report_code'], $status),
            'cnhq_feedbacks',
            $pdo
        );

        Response::ok(['message' => "Đã cập nhật phản hồi {$existing['report_code']} thành công."]);
    }

    public function adminDestroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID phản hồi không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT id, report_code, screenshot_path FROM cnhq_feedbacks WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::error('NOT_FOUND', 'Không tìm thấy phản hồi.', 404);
        }

        $rel = trim((string) ($row['screenshot_path'] ?? ''));
        if ($rel !== '') {
            $abs = $this->screenshotBaseDir() . '/' . str_replace('..', '', ltrim($rel, '/'));
            if (is_file($abs)) {
                @unlink($abs);
            }
        }

        $pdo->prepare('DELETE FROM cnhq_feedbacks WHERE id = :id')->execute([':id' => $id]);
        AuditLogService::record($request, "Xóa phản hồi {$row['report_code']}", 'cnhq_feedbacks', $pdo);

        Response::ok(['message' => "Đã xóa phản hồi {$row['report_code']}."]);
    }

    // =========================================================================
    // INTERNAL HELPERS
    // =========================================================================

    /** @return array<string, mixed> */
    private function createFeedbackRecord(
        PDO $pdo,
        Request $request,
        string $reporterType,
        int $reporterId,
        string $reporterName,
        string $reporterEmail,
        string $reporterRegion
    ): array {
        $reportType = strtoupper(trim((string) $request->input('report_type', 'ERROR')));
        if (!in_array($reportType, self::VALID_TYPES, true)) {
            $reportType = 'ERROR';
        }
        $severity = strtoupper(trim((string) $request->input('severity', 'MEDIUM')));
        if (!in_array($severity, self::VALID_SEVERITIES, true)) {
            $severity = 'MEDIUM';
        }

        $title = trim((string) $request->input('title', ''));
        $description = trim((string) $request->input('description', ''));
        if ($title === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập Tiêu đề góp ý / lỗi gặp phải.', 422);
        }
        if ($description === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng mô tả chi tiết nội dung góp ý hoặc thao tác gây lỗi.', 422);
        }

        $pageUrl = mb_substr(trim((string) $request->input('page_url', '')), 0, 500, 'UTF-8');
        $pageTitle = mb_substr(trim((string) $request->input('page_title', '')), 0, 255, 'UTF-8');
        $errorDetail = mb_substr(trim((string) $request->input('error_detail', '')), 0, 8000, 'UTF-8');
        $browserInfo = mb_substr(trim((string) $request->input('browser_info', '')), 0, 500, 'UTF-8');

        $screenshotPath = $this->handleScreenshotUpload();
        $code = 'FB-' . date('Ymd') . '-' . strtoupper(substr(bin2hex(random_bytes(3)), 0, 6));

        $pdo->prepare(
            'INSERT INTO cnhq_feedbacks (
                report_code, reporter_type, reporter_id, reporter_name, reporter_email, reporter_region,
                report_type, severity, title, description, page_url, page_title, error_detail, browser_info,
                screenshot_path, status
             ) VALUES (
                :code, :rtype, :rid, :rname, :remail, :rreg,
                :type, :sev, :title, :desc, :purl, :ptitle, :edet, :binfo,
                :spath, "NEW"
             )'
        )->execute([
            ':code' => $code,
            ':rtype' => $reporterType,
            ':rid' => $reporterId > 0 ? $reporterId : null,
            ':rname' => mb_substr($reporterName, 0, 200, 'UTF-8'),
            ':remail' => $reporterEmail !== '' ? mb_substr($reporterEmail, 0, 200, 'UTF-8') : null,
            ':rreg' => $reporterRegion !== '' ? mb_substr($reporterRegion, 0, 2, 'UTF-8') : null,
            ':type' => $reportType,
            ':sev' => $severity,
            ':title' => mb_substr($title, 0, 255, 'UTF-8'),
            ':desc' => $description,
            ':purl' => $pageUrl !== '' ? $pageUrl : null,
            ':ptitle' => $pageTitle !== '' ? $pageTitle : null,
            ':edet' => $errorDetail !== '' ? $errorDetail : null,
            ':binfo' => $browserInfo !== '' ? $browserInfo : null,
            ':spath' => $screenshotPath,
        ]);

        $newId = (int) $pdo->lastInsertId();
        $adminIds = $this->findAdminRecipientIds($pdo);
        $typeLabel = match ($reportType) {
            'FEEDBACK' => 'Góp ý',
            'IMPROVEMENT' => 'Đề xuất cải tiến',
            default => 'Báo lỗi',
        };
        $sourceLabel = $reporterType === 'PORTAL' ? '[Doanh nghiệp]' : '[Cán bộ]';
        NotificationService::notifyUsers(
            $pdo,
            $adminIds,
            'FEEDBACK_SUBMITTED',
            "{$typeLabel} mới {$sourceLabel}: {$title}",
            "{$reporterName} vừa gửi {$typeLabel} ({$code}): " . mb_substr($description, 0, 180, 'UTF-8'),
            null,
            null,
            '/admin/feedbacks',
            'system',
            $reporterType === 'STAFF' ? $reporterId : 0,
            $reporterName
        );

        $rowStmt = $pdo->prepare(
            "SELECT id, report_code, report_type, severity, title, description, page_url, page_title,
                    error_detail, CASE WHEN screenshot_path IS NOT NULL AND screenshot_path <> '' THEN 1 ELSE 0 END AS has_screenshot,
                    status, admin_note, handled_by_name, handled_at, created_at
             FROM cnhq_feedbacks WHERE id = :id LIMIT 1"
        );
        $rowStmt->execute([':id' => $newId]);
        $row = $rowStmt->fetch() ?: ['id' => $newId, 'report_code' => $code, 'report_type' => $reportType, 'title' => $title];
        $row['id'] = (int) ($row['id'] ?? $newId);
        $row['has_screenshot'] = !empty($row['has_screenshot']);
        return $row;
    }

    /** @return array<int, int> */
    private function findAdminRecipientIds(PDO $pdo): array
    {
        try {
            $rows = $pdo->query(
                "SELECT DISTINCT c.id
                 FROM tblcanbo c
                 LEFT JOIN sys_user_roles ur ON ur.canbo_id = c.id
                 LEFT JOIN sys_roles r ON r.id = ur.role_id
                 LEFT JOIN sys_role_permissions rp ON rp.role_id = r.id
                 LEFT JOIN sys_permissions p ON p.id = rp.permission_id
                 WHERE c.trangthai = 'Enable'
                   AND (
                     r.code = 'SUPER_ADMIN'
                     OR c.level = 0
                     OR p.code IN ('system.feedback.manage', 'system.config.manage')
                   )"
            )->fetchAll(PDO::FETCH_COLUMN);
            return array_map('intval', $rows);
        } catch (\Throwable) {
            return [];
        }
    }

    private function handleScreenshotUpload(): ?string
    {
        if (empty($_FILES['screenshot']) || !is_array($_FILES['screenshot'])) {
            return null;
        }
        $f = $_FILES['screenshot'];
        $err = (int) ($f['error'] ?? UPLOAD_ERR_NO_FILE);
        if ($err === UPLOAD_ERR_NO_FILE) {
            return null;
        }
        if ($err !== UPLOAD_ERR_OK || empty($f['tmp_name']) || !is_file((string) $f['tmp_name'])) {
            Response::error('UPLOAD_ERROR', 'Không nhận được ảnh chụp màn hình tải lên.', 422);
        }

        $tmp = (string) $f['tmp_name'];
        $size = (int) ($f['size'] ?? 0);
        if ($size <= 0 || $size > self::MAX_SCREENSHOT_BYTES) {
            Response::error('UPLOAD_ERROR', 'Ảnh chụp màn hình vượt quá 5 MB cho phép.', 422);
        }

        $fh = @fopen($tmp, 'rb');
        $head = $fh !== false ? (string) fread($fh, 16) : '';
        if ($fh !== false) {
            fclose($fh);
        }

        $ext = null;
        if (str_starts_with($head, "\x89PNG\r\n\x1A\n")) {
            $ext = 'png';
        } elseif (str_starts_with($head, "\xFF\xD8\xFF")) {
            $ext = 'jpg';
        } elseif (str_starts_with($head, 'RIFF') && substr($head, 8, 4) === 'WEBP') {
            $ext = 'webp';
        }

        if ($ext === null) {
            Response::error('UPLOAD_ERROR', 'Ảnh chụp màn hình chỉ chấp nhận định dạng PNG, JPG hoặc WEBP.', 422);
        }

        $sub = date('Y/m');
        $dir = $this->screenshotBaseDir() . '/' . $sub;
        if (!is_dir($dir) && !@mkdir($dir, 0775, true) && !is_dir($dir)) {
            throw new RuntimeException('Không thể tạo thư mục lưu ảnh phản hồi.');
        }

        $fname = date('His') . '_' . substr(bin2hex(random_bytes(4)), 0, 8) . '.' . $ext;
        $rel = "{$sub}/{$fname}";
        $target = $this->screenshotBaseDir() . '/' . $rel;

        $moved = is_uploaded_file($tmp) ? @move_uploaded_file($tmp, $target) : @copy($tmp, $target);
        if (!$moved || !is_file($target)) {
            throw new RuntimeException('Không thể lưu ảnh chụp màn hình lên máy chủ.');
        }

        return $rel;
    }

    /** @param array<string, mixed> $row */
    private function streamScreenshot(array $row): never
    {
        $rel = trim((string) ($row['screenshot_path'] ?? ''));
        if ($rel === '') {
            Response::error('NOT_FOUND', 'Phản hồi này không có ảnh đính kèm.', 404);
        }
        $abs = $this->screenshotBaseDir() . '/' . str_replace('..', '', ltrim($rel, '/'));
        if (!is_file($abs)) {
            Response::error('NOT_FOUND', 'Không tìm thấy tệp ảnh trên máy chủ.', 404);
        }

        $ext = strtolower(pathinfo($abs, PATHINFO_EXTENSION));
        $mime = match ($ext) {
            'jpg', 'jpeg' => 'image/jpeg',
            'webp' => 'image/webp',
            default => 'image/png',
        };
        $bytes = file_get_contents($abs);
        if ($bytes === false) {
            Response::error('READ_ERROR', 'Không đọc được tệp ảnh.', 500);
        }

        header('Content-Type: ' . $mime);
        header('Content-Length: ' . strlen($bytes));
        header('Cache-Control: private, max-age=3600');
        echo $bytes;
        exit;
    }

    private function screenshotBaseDir(): string
    {
        $dir = dirname(__DIR__, 2) . '/storage/feedback_screenshots';
        if (!is_dir($dir)) {
            @mkdir($dir, 0775, true);
        }
        $htaccess = $dir . '/.htaccess';
        if (!is_file($htaccess)) {
            @file_put_contents($htaccess, "Order deny,allow\nDeny from all\n");
        }
        return $dir;
    }

    /**
     * @param array<int, array<string, mixed>> $rows
     * @return array<int, array<string, mixed>>
     */
    private function castFeedbackList(array $rows): array
    {
        foreach ($rows as &$r) {
            $r['id'] = (int) $r['id'];
            if (isset($r['reporter_id']) && $r['reporter_id'] !== null) {
                $r['reporter_id'] = (int) $r['reporter_id'];
            }
            if (isset($r['handled_by_id']) && $r['handled_by_id'] !== null) {
                $r['handled_by_id'] = (int) $r['handled_by_id'];
            }
            $r['has_screenshot'] = !empty($r['has_screenshot']);
        }
        unset($r);
        return $rows;
    }
}
