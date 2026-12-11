<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Policies\PolicyGuard;
use App\Services\AuditLogService;
use App\Services\CommentLogService;
use App\Services\DeadlineService;
use App\Services\DocxTemplateService;
use App\Services\NotificationService;
use PDO;

/**
 * Điều phối Quy trình nghiệp vụ cấp Hồ sơ (Giai đoạn 3):
 * - Thống kê tải công việc & Giao xử lý (NXL, NTĐ, DeadlineService bỏ T7/CN/tblletet)
 * - Đề nghị & Phê duyệt/Từ chối Gia hạn deadline (reset deadline_new khi từ chối)
 * - Luân chuyển hồ sơ giữa các miền (Đề nghị / Phê duyệt / Từ chối / Luân chuyển trực tiếp)
 * - Đoàn đánh giá (CRUD + xác nhận hoàn thành + xuất 5 phiếu Word)
 * - Lấy mẫu PT7 (tbllaymau2 + đồng bộ serial mẫu + xuất BBLV/BCĐG)
 * - Xuất PĐG & Phiếu ĐXPD (.docx)
 * - Dừng xử lý & Khôi phục hồ sơ dừng (LĐĐV / LĐTT / SUPER_ADMIN)
 */
final class WorkflowController
{
    public function workload(Request $request): void
    {
        $pdo = Database::pdo();
        $user = $request->user ?? [];
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));

        $where = ["c.trangthai = 'Enable'"];
        $params = [];

        if ($maI !== '' && in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
            $where[] = 'c.ma_i = :ma_i';
            $params[':ma_i'] = $maI;
        } elseif (($user['data_scope'] ?? 'OWN') !== 'ALL') {
            $regions = (array) ($user['allowed_regions'] ?? [$user['ma_i'] ?? 'A']);
            $ph = [];
            foreach (array_values($regions) as $idx => $reg) {
                $k = ':reg_' . $idx;
                $ph[] = $k;
                $params[$k] = $reg;
            }
            if (!empty($ph)) {
                $where[] = 'c.ma_i IN (' . implode(', ', $ph) . ')';
            }
        }

        $sql = "SELECT
                    c.id, c.hoten, c.email, c.ma_i, c.phongban, c.chucdanh,
                    c.quyenxl, c.quyentd,
                    (SELECT COUNT(DISTINCT d.id)
                     FROM cnhq_dossiers d
                     INNER JOIN cnhq_products p ON p.dossier_id = d.id
                     WHERE d.nguoi_xu_ly_id = c.id
                       AND p.trang_thai IN ('Chờ xử lý','Đang xử lý','Thẩm định chưa nhất trí','Không phê duyệt','Không nhất trí','Chờ phê duyệt gia hạn xử lý')
                    ) AS active_nxl_count,
                    (SELECT COUNT(DISTINCT d.id)
                     FROM cnhq_dossiers d
                     INNER JOIN cnhq_products p ON p.dossier_id = d.id
                     WHERE d.nguoi_tham_dinh_id = c.id
                       AND p.trang_thai IN ('Chờ thẩm định','Đang thẩm định')
                    ) AS active_ntd_count
                FROM tblcanbo c
                WHERE " . implode(' AND ', $where) . '
                ORDER BY active_nxl_count ASC, c.hoten ASC';

        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $staff = $stmt->fetchAll();

        $nxlStaff = [];
        $ntdStaff = [];
        foreach ($staff as &$s) {
            $s['id'] = (int) $s['id'];
            $s['quyenxl'] = (int) ($s['quyenxl'] ?? 0) === 1;
            $s['quyentd'] = (int) ($s['quyentd'] ?? 0) === 1;
            $s['active_nxl_count'] = (int) $s['active_nxl_count'];
            $s['active_ntd_count'] = (int) $s['active_ntd_count'];
            if ($s['quyenxl']) {
                $nxlStaff[] = $s;
            }
            if ($s['quyentd']) {
                $ntdStaff[] = $s;
            }
        }
        unset($s);

        Response::ok([
            'staff' => $staff,
            'nxl_staff' => $nxlStaff,
            'ntd_staff' => $ntdStaff,
        ]);
    }

    public function assign(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $nxlId = (int) $request->input('nguoi_xu_ly_id', 0);
        $ntdId = (int) $request->input('nguoi_tham_dinh_id', 0);
        $customDeadline = trim((string) $request->input('deadline', ''));
        $note = trim((string) $request->input('ghi_chu', ''));

        if ($id <= 0 || $nxlId <= 0 || $ntdId <= 0) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn đầy đủ Người xử lý và Người thẩm định nội bộ.', 422);
        }
        if ($nxlId === $ntdId) {
            Response::error('CONFLICT_OF_INTEREST', 'Người xử lý và Người thẩm định nội bộ không được trùng nhau.', 422);
        }
        if ($customDeadline !== '' && !$this->isValidDate($customDeadline)) {
            Response::error('VALIDATION_ERROR', 'Ngày hạn xử lý phải đúng định dạng YYYY-MM-DD.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $stStmt = $pdo->prepare('SELECT DISTINCT trang_thai FROM cnhq_products WHERE dossier_id = :did');
        $stStmt->execute([':did' => $id]);
        $statuses = $stStmt->fetchAll(PDO::FETCH_COLUMN);
        if (empty($statuses)) {
            Response::error('EMPTY_DOSSIER', 'Hồ sơ chưa có sản phẩm.', 422);
        }

        $allowed = ['Chờ phân công', 'Chờ xử lý', 'Đang xử lý', 'Chờ thẩm định', 'Đang thẩm định', 'Thẩm định nhất trí', 'Thẩm định chưa nhất trí'];
        foreach ($statuses as $st) {
            PolicyGuard::assertWorkflowTransition((string) $st, $allowed, 'Phân công / Giao xử lý');
        }

        $nxl = $this->findActiveStaff($pdo, $nxlId, 'Người xử lý');
        if ((int) ($nxl['quyenxl'] ?? 0) !== 1) {
            Response::error('INVALID_STAFF_ROLE', "Cán bộ \"{$nxl['hoten']}\" không được cấp quyền Xử lý hồ sơ.", 422);
        }
        $ntd = $this->findActiveStaff($pdo, $ntdId, 'Người thẩm định nội bộ');
        if ((int) ($ntd['quyentd'] ?? 0) !== 1) {
            Response::error('INVALID_STAFF_ROLE', "Cán bộ \"{$ntd['hoten']}\" không được cấp quyền Thẩm định nội bộ.", 422);
        }

        $ptStmt = $pdo->prepare('SELECT DISTINCT phuong_thuc_chung_nhan FROM cnhq_products WHERE dossier_id = :did');
        $ptStmt->execute([':did' => $id]);
        $methods = $ptStmt->fetchAll(PDO::FETCH_COLUMN);

        $today = date('Y-m-d');
        $deadline = $customDeadline !== ''
            ? $customDeadline
            : DeadlineService::calculateDeadline($pdo, $today, array_map('strval', $methods));

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');
        $prevStatus = implode(', ', $statuses);

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $nxl, $ntd, $today, $deadline, $actorId, $actorName, $prevStatus, $note): void {
            $db->prepare(
                'UPDATE cnhq_dossiers SET
                    nguoi_giao_id = :ng_id,
                    nguoigiao = :ng,
                    ngay_giao_xu_ly = :ngay_giao,
                    nguoi_xu_ly_id = :nxl_id,
                    nguoi_xu_ly = :nxl,
                    email_nxl = :email_nxl,
                    nguoi_tham_dinh_id = :ntd_id,
                    nguoi_tham_dinh = :ntd,
                    email_ntd = :email_ntd,
                    deadline = :dl,
                    deadline_new = NULL
                 WHERE id = :id'
            )->execute([
                ':ng_id' => $actorId > 0 ? $actorId : null,
                ':ng' => $actorName,
                ':ngay_giao' => $today,
                ':nxl_id' => (int) $nxl['id'],
                ':nxl' => (string) $nxl['hoten'],
                ':email_nxl' => (string) $nxl['email'],
                ':ntd_id' => (int) $ntd['id'],
                ':ntd' => (string) $ntd['hoten'],
                ':email_ntd' => (string) $ntd['email'],
                ':dl' => $deadline,
                ':id' => $id,
            ]);

            $db->prepare(
                "UPDATE cnhq_products
                 SET trang_thai = 'Chờ xử lý', last_edit_by_id = :uid, last_edit = :uname
                 WHERE dossier_id = :did AND trang_thai IN ('Chờ phân công','Chờ xử lý','Đang xử lý')"
            )->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);

            $dx1 = CommentLogService::salutation((string) ($nxl['gioitinh'] ?? ''));
            $dx2 = CommentLogService::salutation((string) ($ntd['gioitinh'] ?? ''));
            $assignComment = sprintf('Phân công %s %s xử lý, %s %s thẩm định', $dx1, $nxl['hoten'], $dx2, $ntd['hoten']);
            CommentLogService::recordForDossier($db, $id, (string) $dossier['so_ho_so'], $assignComment, $actorName, $note !== '' ? $note : null, 0);

            $reason = sprintf('Giao NXL: %s | NTĐ: %s | Hạn XL: %s%s', $nxl['hoten'], $ntd['hoten'], $deadline, $note !== '' ? " ({$note})" : '');
            $this->recordHistory($db, $id, null, null, $prevStatus, 'Chờ xử lý', 'ASSIGN', $actorId, $actorName, $reason);
            AuditLogService::record($request, sprintf('Giao xử lý HS %s -> NXL: %s, NTĐ: %s, Deadline: %s', $dossier['so_ho_so'], $nxl['hoten'], $ntd['hoten'], $deadline), 'cnhq_dossiers', $db);
            NotificationService::notifyUsers(
                $db,
                [(int) $nxl['id'], (int) $ntd['id']],
                'ASSIGN',
                "Phân công hồ sơ {$dossier['so_ho_so']}",
                "{$actorName} đã phân công HS {$dossier['so_ho_so']} — NXL: {$nxl['hoten']}, NTĐ: {$ntd['hoten']}, Hạn: {$deadline}.",
                $id,
                (string) $dossier['so_ho_so'],
                "/dossiers/{$id}",
                'dossier',
                $actorId,
                $actorName
            );
        });

        Response::ok([
            'deadline' => $deadline,
            'nguoi_xu_ly' => $nxl['hoten'],
            'nguoi_tham_dinh' => $ntd['hoten'],
            'message' => "Đã giao hồ sơ cho {$nxl['hoten']} (NTĐ: {$ntd['hoten']}, hạn xử lý {$deadline}).",
        ]);
    }

    public function requestDeadline(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $newDate = trim((string) $request->input('deadline_new', ''));
        $reason = trim((string) $request->input('reason', ''));

        if ($id <= 0 || !$this->isValidDate($newDate) || $reason === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập ngày gia hạn mới (YYYY-MM-DD) và lý do gia hạn.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        if (!empty($dossier['deadline']) && $newDate <= (string) $dossier['deadline']) {
            Response::error('VALIDATION_ERROR', 'Ngày gia hạn mới phải lớn hơn hạn xử lý hiện tại (' . $dossier['deadline'] . ').', 422);
        }

        $stStmt = $pdo->prepare('SELECT DISTINCT trang_thai FROM cnhq_products WHERE dossier_id = :did');
        $stStmt->execute([':did' => $id]);
        $statuses = $stStmt->fetchAll(PDO::FETCH_COLUMN);
        $eligible = array_intersect($statuses, ['Chờ xử lý', 'Đang xử lý']);
        if (empty($eligible)) {
            Response::error('INVALID_STATE_TRANSITION', 'Chỉ được đề nghị gia hạn khi hồ sơ đang ở trạng thái Chờ xử lý / Đang xử lý.', 409);
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $newDate, $reason, $actorId, $actorName): void {
            $db->prepare('UPDATE cnhq_dossiers SET deadline_new = :dl WHERE id = :id')
                ->execute([':dl' => $newDate, ':id' => $id]);
            $db->prepare(
                "UPDATE cnhq_products SET trang_thai = 'Chờ phê duyệt gia hạn xử lý', last_edit_by_id = :uid, last_edit = :uname
                 WHERE dossier_id = :did AND trang_thai IN ('Chờ xử lý', 'Đang xử lý')"
            )->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);

            $this->recordHistory($db, $id, null, null, 'Đang xử lý', 'Chờ phê duyệt gia hạn xử lý', 'DEADLINE_REQUEST', $actorId, $actorName, "Đề nghị gia hạn tới {$newDate}: {$reason}", ['deadline_new' => $newDate]);
            CommentLogService::recordForDossier($db, $id, (string) $dossier['so_ho_so'], $reason, $actorName, 'Đề nghị gia hạn', 0);
            AuditLogService::record($request, sprintf('Đề nghị gia hạn HS %s đến %s', $dossier['so_ho_so'], $newDate), 'cnhq_dossiers', $db);
            NotificationService::notifyUsers(
                $db,
                NotificationService::findStopResumeApprovers($db, (string) ($dossier['ma_i'] ?? 'A')),
                'DEADLINE_REQUEST',
                "Đề nghị gia hạn HS {$dossier['so_ho_so']}",
                "{$actorName} đề nghị gia hạn đến {$newDate}. Lý do: {$reason}",
                $id,
                (string) $dossier['so_ho_so'],
                "/dossiers/{$id}",
                'dossier',
                $actorId,
                $actorName
            );
        });

        Response::ok(['deadline_new' => $newDate, 'message' => "Đã gửi đề nghị gia hạn xử lý đến ngày {$newDate}."]);
    }

    public function decideDeadline(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $decision = strtolower(trim((string) $request->input('decision', '')));
        $reason = trim((string) $request->input('reason', ''));

        if ($id <= 0 || !in_array($decision, ['approve', 'reject'], true)) {
            Response::error('VALIDATION_ERROR', 'Quyết định gia hạn phải là approve hoặc reject.', 422);
        }
        if ($decision === 'reject' && $reason === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập lý do từ chối gia hạn.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $chk = $pdo->prepare("SELECT COUNT(*) FROM cnhq_products WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt gia hạn xử lý'");
        $chk->execute([':did' => $id]);
        if ((int) $chk->fetchColumn() === 0) {
            Response::error('INVALID_STATE_TRANSITION', 'Hồ sơ không ở trạng thái "Chờ phê duyệt gia hạn xử lý".', 409);
        }

        $proposed = $dossier['deadline_new'] ? (string) $dossier['deadline_new'] : null;
        if ($decision === 'approve' && $proposed === null) {
            Response::error('MISSING_DEADLINE_NEW', 'Không tìm thấy ngày gia hạn đề xuất (deadline_new).', 422);
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $decision, $proposed, $reason, $actorId, $actorName): void {
            if ($decision === 'approve') {
                $db->prepare('UPDATE cnhq_dossiers SET deadline = :dl, deadline_new = NULL WHERE id = :id')
                    ->execute([':dl' => $proposed, ':id' => $id]);
                $msg = "Phê duyệt gia hạn deadline mới: {$proposed}" . ($reason !== '' ? " ({$reason})" : '');
                $action = 'DEADLINE_APPROVE';
            } else {
                // Fix lỗi cũ: luôn reset deadline_new = NULL khi từ chối
                $db->prepare('UPDATE cnhq_dossiers SET deadline_new = NULL WHERE id = :id')
                    ->execute([':id' => $id]);
                $msg = "Từ chối gia hạn deadline: {$reason}";
                $action = 'DEADLINE_REJECT';
            }

            $db->prepare(
                "UPDATE cnhq_products SET trang_thai = 'Đang xử lý', last_edit_by_id = :uid, last_edit = :uname
                 WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt gia hạn xử lý'"
            )->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);

            $this->recordHistory($db, $id, null, null, 'Chờ phê duyệt gia hạn xử lý', 'Đang xử lý', $action, $actorId, $actorName, $msg);
            CommentLogService::recordForDossier($db, $id, (string) $dossier['so_ho_so'], $msg, $actorName, 'Phê duyệt gia hạn', 0);
            AuditLogService::record($request, sprintf('%s HS %s', $msg, $dossier['so_ho_so']), 'cnhq_dossiers', $db);
            NotificationService::notifyUsers(
                $db,
                [$dossier['nguoi_xu_ly_id'] ?? null],
                $action,
                ($decision === 'approve' ? 'Đã duyệt gia hạn: ' : 'Từ chối gia hạn: ') . $dossier['so_ho_so'],
                "{$actorName}: {$msg}",
                $id,
                (string) $dossier['so_ho_so'],
                "/dossiers/{$id}",
                'dossier',
                $actorId,
                $actorName
            );
        });

        Response::ok([
            'message' => $decision === 'approve'
                ? "Đã phê duyệt gia hạn hạn xử lý đến {$proposed}."
                : 'Đã từ chối đề nghị gia hạn và đặt lại trạng thái Đang xử lý.',
        ]);
    }

    public function listTransfers(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');

        $sql = "SELECT
                    d.id, d.so_ho_so, d.ma_i, d.ngay_dang_ky, d.ngay_tiep_nhan, d.ngay_luan_chuyen,
                    d.don_vi_de_nghi_cnhq_vn, d.ma_so_dn, d.nguoi_tiep_nhan,
                    (SELECT COUNT(*) FROM cnhq_products p WHERE p.dossier_id = d.id) AS product_count,
                    (SELECT GROUP_CONCAT(DISTINCT p.trang_thai SEPARATOR ' | ') FROM cnhq_products p WHERE p.dossier_id = d.id) AS trang_thai_summary,
                    (SELECT h.meta_json FROM cnhq_status_history h WHERE h.dossier_id = d.id AND h.action = 'TRANSFER_REQUEST' ORDER BY h.id DESC LIMIT 1) AS last_transfer_meta,
                    (SELECT h.reason FROM cnhq_status_history h WHERE h.dossier_id = d.id AND h.action = 'TRANSFER_REQUEST' ORDER BY h.id DESC LIMIT 1) AS last_transfer_reason,
                    (SELECT h.actor_name FROM cnhq_status_history h WHERE h.dossier_id = d.id AND h.action = 'TRANSFER_REQUEST' ORDER BY h.id DESC LIMIT 1) AS requested_by
                FROM cnhq_dossiers d
                WHERE {$scope['sql']}
                  AND EXISTS (
                      SELECT 1 FROM cnhq_products p2
                      WHERE p2.dossier_id = d.id AND p2.trang_thai IN ('Chờ luân chuyển', 'Chờ phân công')
                  )
                ORDER BY
                  CASE WHEN EXISTS (SELECT 1 FROM cnhq_products p3 WHERE p3.dossier_id = d.id AND p3.trang_thai = 'Chờ luân chuyển') THEN 0 ELSE 1 END,
                  d.id DESC
                LIMIT 200";

        $stmt = $pdo->prepare($sql);
        $stmt->execute($scope['params']);
        $rows = $stmt->fetchAll();

        foreach ($rows as &$r) {
            $r['id'] = (int) $r['id'];
            $r['product_count'] = (int) $r['product_count'];
            $meta = is_string($r['last_transfer_meta']) ? json_decode($r['last_transfer_meta'], true) : null;
            $r['target_ma_i'] = is_array($meta) ? ($meta['target_ma_i'] ?? null) : null;
        }
        unset($r);

        $histSql = "SELECT h.*, d.so_ho_so, d.don_vi_de_nghi_cnhq_vn
                    FROM cnhq_status_history h
                    INNER JOIN cnhq_dossiers d ON d.id = h.dossier_id
                    WHERE {$scope['sql']} AND h.action IN ('TRANSFER_REQUEST', 'TRANSFER_APPROVE', 'TRANSFER_REJECT', 'TRANSFER_DIRECT')
                    ORDER BY h.id DESC LIMIT 50";
        $hStmt = $pdo->prepare($histSql);
        $hStmt->execute($scope['params']);

        Response::ok([
            'items' => $rows,
            'history' => $hStmt->fetchAll(),
        ]);
    }

    public function requestTransfer(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $targetMaI = strtoupper(trim((string) $request->input('target_ma_i', '')));
        $reason = trim((string) $request->input('reason', ''));

        if ($id <= 0 || !in_array($targetMaI, ['A', 'B', 'C'], true) || $reason === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn miền đích (A/B/C) và nhập lý do luân chuyển.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);
        if (strtoupper((string) $dossier['ma_i']) === $targetMaI) {
            Response::error('SAME_REGION', 'Miền đích phải khác miền hiện tại của hồ sơ.', 422);
        }

        $stStmt = $pdo->prepare('SELECT DISTINCT trang_thai FROM cnhq_products WHERE dossier_id = :did');
        $stStmt->execute([':did' => $id]);
        foreach ($stStmt->fetchAll(PDO::FETCH_COLUMN) as $st) {
            PolicyGuard::assertWorkflowTransition((string) $st, ['Chờ phân công'], 'Đề nghị luân chuyển miền');
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $targetMaI, $reason, $actorId, $actorName): void {
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Chờ luân chuyển', last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);

            $this->recordHistory(
                $db,
                $id,
                null,
                null,
                'Chờ phân công',
                'Chờ luân chuyển',
                'TRANSFER_REQUEST',
                $actorId,
                $actorName,
                sprintf('Đề nghị luân chuyển từ miền %s sang miền %s: %s', $dossier['ma_i'], $targetMaI, $reason),
                ['from_ma_i' => $dossier['ma_i'], 'target_ma_i' => $targetMaI]
            );
            AuditLogService::record($request, sprintf('Đề nghị luân chuyển HS %s (%s -> %s)', $dossier['so_ho_so'], $dossier['ma_i'], $targetMaI), 'cnhq_dossiers', $db);
            NotificationService::notifyUsers(
                $db,
                NotificationService::findCenterLeaders($db),
                'TRANSFER_REQUEST',
                "Đề nghị luân chuyển HS {$dossier['so_ho_so']}",
                "{$actorName} đề nghị luân chuyển HS {$dossier['so_ho_so']} từ miền {$dossier['ma_i']} sang miền {$targetMaI}. Lý do: {$reason}",
                $id,
                (string) $dossier['so_ho_so'],
                '/transfers',
                'transfer',
                $actorId,
                $actorName
            );
        });

        Response::ok(['message' => "Đã gửi đề nghị luân chuyển hồ sơ sang miền {$targetMaI}."]);
    }

    public function decideTransfer(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $decision = strtolower(trim((string) $request->input('decision', ''))); // approve | reject | direct
        $targetMaI = strtoupper(trim((string) $request->input('target_ma_i', '')));
        $reason = trim((string) $request->input('reason', ''));

        if ($id <= 0 || !in_array($decision, ['approve', 'reject', 'direct'], true)) {
            Response::error('VALIDATION_ERROR', 'Hành động phải là approve, reject hoặc direct.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $stStmt = $pdo->prepare('SELECT DISTINCT trang_thai FROM cnhq_products WHERE dossier_id = :did');
        $stStmt->execute([':did' => $id]);
        $statuses = $stStmt->fetchAll(PDO::FETCH_COLUMN);

        if ($decision === 'direct') {
            foreach ($statuses as $st) {
                PolicyGuard::assertWorkflowTransition((string) $st, ['Chờ phân công', 'Chờ luân chuyển'], 'Luân chuyển trực tiếp');
            }
            if (!in_array($targetMaI, ['A', 'B', 'C'], true) || $targetMaI === strtoupper((string) $dossier['ma_i'])) {
                Response::error('VALIDATION_ERROR', 'Miền đích không hợp lệ hoặc trùng miền hiện tại.', 422);
            }
        } else {
            foreach ($statuses as $st) {
                PolicyGuard::assertWorkflowTransition((string) $st, ['Chờ luân chuyển'], 'Phê duyệt / Từ chối luân chuyển');
            }
            if ($decision === 'approve' && !in_array($targetMaI, ['A', 'B', 'C'], true)) {
                // Lấy từ đề xuất gần nhất nếu frontend không gửi đè
                $metaStmt = $pdo->prepare("SELECT meta_json FROM cnhq_status_history WHERE dossier_id = :did AND action = 'TRANSFER_REQUEST' ORDER BY id DESC LIMIT 1");
                $metaStmt->execute([':did' => $id]);
                $meta = json_decode((string) $metaStmt->fetchColumn(), true);
                $targetMaI = strtoupper((string) ($meta['target_ma_i'] ?? ''));
                if (!in_array($targetMaI, ['A', 'B', 'C'], true)) {
                    Response::error('VALIDATION_ERROR', 'Vui lòng chọn miền đích (A/B/C).', 422);
                }
            }
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');
        $fromRegion = (string) $dossier['ma_i'];

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $decision, $fromRegion, $targetMaI, $reason, $actorId, $actorName): void {
            if ($decision === 'approve' || $decision === 'direct') {
                $db->prepare('UPDATE cnhq_dossiers SET ma_i = :ma_i, ngay_luan_chuyen = CURDATE() WHERE id = :id')
                    ->execute([':ma_i' => $targetMaI, ':id' => $id]);
                $action = $decision === 'direct' ? 'TRANSFER_DIRECT' : 'TRANSFER_APPROVE';
                $msg = sprintf('Luân chuyển miền %s -> %s%s', $fromRegion, $targetMaI, $reason !== '' ? ": {$reason}" : '');
            } else {
                $action = 'TRANSFER_REJECT';
                $msg = 'Từ chối đề nghị luân chuyển' . ($reason !== '' ? ": {$reason}" : '');
            }

            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Chờ phân công', last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);

            $this->recordHistory($db, $id, null, null, $decision === 'direct' ? 'Chờ phân công' : 'Chờ luân chuyển', 'Chờ phân công', $action, $actorId, $actorName, $msg, ['from_ma_i' => $fromRegion, 'target_ma_i' => $targetMaI]);
            AuditLogService::record($request, sprintf('%s cho HS %s', $msg, $dossier['so_ho_so']), 'cnhq_dossiers', $db);
            $notifyRegion = ($decision === 'reject') ? $fromRegion : $targetMaI;
            NotificationService::notifyUsers(
                $db,
                NotificationService::findRegionLeaders($db, $notifyRegion, false),
                $action,
                ($decision === 'reject' ? 'Từ chối luân chuyển: ' : 'Đã luân chuyển HS: ') . $dossier['so_ho_so'],
                "{$actorName}: {$msg}",
                $id,
                (string) $dossier['so_ho_so'],
                "/dossiers/{$id}",
                'transfer',
                $actorId,
                $actorName
            );
        });

        Response::ok([
            'message' => $decision === 'reject'
                ? 'Đã từ chối đề nghị luân chuyển (trả về Chờ phân công).'
                : "Đã luân chuyển hồ sơ sang miền {$targetMaI}.",
        ]);
    }

    // =========================================================================
    // ĐOÀN ĐÁNH GIÁ & XUẤT 5 PHIẾU WORD
    // =========================================================================

    public function getEvaluation(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $pdo = Database::pdo();
        $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $stmt = $pdo->prepare('SELECT * FROM cnhq_evaluations WHERE dossier_id = :did ORDER BY id DESC LIMIT 1');
        $stmt->execute([':did' => $id]);
        $evaluation = $stmt->fetch() ?: null;

        $staff = $pdo->query("SELECT id, hoten, email, ma_i, chucdanh FROM tblcanbo WHERE trangthai = 'Enable' ORDER BY hoten ASC")->fetchAll();

        Response::ok([
            'evaluation' => $evaluation,
            'staff' => $staff,
        ]);
    }

    public function saveEvaluation(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $ngayDg = $this->nullableDate($request->input('ngay_danh_gia'));
        $ngayHt = $this->nullableDate($request->input('ngay_hoan_thanh_dg'));

        $tdId = $this->nullableInt($request->input('truong_doan_id'));
        $tvId = $this->nullableInt($request->input('thanh_vien_id'));
        $lxId = $this->nullableInt($request->input('lai_xe_id'));
        $ndxId = $this->nullableInt($request->input('nguoi_de_xuat_id'));
        $ptbpId = $this->nullableInt($request->input('phu_trach_bp_id'));

        $staffMap = [];
        foreach ($pdo->query('SELECT id, hoten, email FROM tblcanbo') as $c) {
            $staffMap[(int) $c['id']] = $c;
        }

        $td = $tdId && isset($staffMap[$tdId]) ? $staffMap[$tdId] : null;
        $tv = $tvId && isset($staffMap[$tvId]) ? $staffMap[$tvId] : null;
        $lx = $lxId && isset($staffMap[$lxId]) ? $staffMap[$lxId] : null;
        $ndx = $ndxId && isset($staffMap[$ndxId]) ? $staffMap[$ndxId] : null;
        $ptbp = $ptbpId && isset($staffMap[$ptbpId]) ? $staffMap[$ptbpId] : null;

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        $evalId = Database::transaction(function (PDO $db) use ($request, $id, $dossier, $ngayDg, $ngayHt, $tdId, $tvId, $lxId, $ndxId, $ptbpId, $td, $tv, $lx, $ndx, $ptbp, $actorId, $actorName): int {
            $sel = $db->prepare('SELECT id FROM cnhq_evaluations WHERE dossier_id = :did ORDER BY id DESC LIMIT 1');
            $sel->execute([':did' => $id]);
            $existingId = $sel->fetchColumn();

            $params = [
                ':dc' => $this->nullIfEmpty($request->input('dia_chi_danh_gia')),
                ':ng_id' => $actorId > 0 ? $actorId : null,
                ':ng' => $actorName,
                ':ndx_id' => $ndxId,
                ':ndx' => $ndx ? (string) $ndx['hoten'] : $this->nullIfEmpty($request->input('nguoidexuat')),
                ':ptbp_id' => $ptbpId,
                ':ptbp' => $ptbp ? (string) $ptbp['hoten'] : $this->nullIfEmpty($request->input('phutrachbp')),
                ':td_id' => $tdId,
                ':td' => $td ? (string) $td['hoten'] : $this->nullIfEmpty($request->input('truongdoan')),
                ':email_td' => $td ? (string) $td['email'] : $this->nullIfEmpty($request->input('email_td')),
                ':tv_id' => $tvId,
                ':tv' => $tv ? (string) $tv['hoten'] : $this->nullIfEmpty($request->input('thanhvien')),
                ':email_tv' => $tv ? (string) $tv['email'] : $this->nullIfEmpty($request->input('email_tv')),
                ':lx_id' => $lxId,
                ':lx' => $lx ? (string) $lx['hoten'] : ($this->nullIfEmpty($request->input('laixe')) ?? 'Không sử dụng xe Trung tâm'),
                ':email_lx' => $lx ? (string) $lx['email'] : $this->nullIfEmpty($request->input('email_lx')),
                ':ndd' => $this->nullIfEmpty($request->input('nguoi_dai_dien')),
                ':ddlm' => $this->nullIfEmpty($request->input('dai_dien_lay_mau')),
                ':ngay_dg' => $ngayDg,
                ':ngay_ht' => $ngayHt,
            ];

            if ($existingId) {
                $params[':eid'] = (int) $existingId;
                $db->prepare(
                    'UPDATE cnhq_evaluations SET
                        dia_chi_danh_gia = :dc, nguoi_giao_dg_id = :ng_id, nguoigiaodg = :ng,
                        nguoi_de_xuat_id = :ndx_id, nguoidexuat = :ndx,
                        phu_trach_bp_id = :ptbp_id, phutrachbp = :ptbp,
                        truong_doan_id = :td_id, truongdoan = :td, email_td = :email_td,
                        thanh_vien_id = :tv_id, thanhvien = :tv, email_tv = :email_tv,
                        lai_xe_id = :lx_id, laixe = :lx, email_lx = :email_lx,
                        nguoi_dai_dien = :ndd, dai_dien_lay_mau = :ddlm,
                        ngay_danh_gia = :ngay_dg, ngay_hoan_thanh_dg = :ngay_ht
                     WHERE id = :eid'
                )->execute($params);
                $eid = (int) $existingId;
            } else {
                $params[':did'] = $id;
                $db->prepare(
                    'INSERT INTO cnhq_evaluations (
                        dossier_id, dia_chi_danh_gia, nguoi_giao_dg_id, nguoigiaodg,
                        nguoi_de_xuat_id, nguoidexuat, phu_trach_bp_id, phutrachbp,
                        truong_doan_id, truongdoan, email_td, thanh_vien_id, thanhvien, email_tv,
                        lai_xe_id, laixe, email_lx, nguoi_dai_dien, dai_dien_lay_mau,
                        ngay_danh_gia, ngay_hoan_thanh_dg
                     ) VALUES (
                        :did, :dc, :ng_id, :ng, :ndx_id, :ndx, :ptbp_id, :ptbp,
                        :td_id, :td, :email_td, :tv_id, :tv, :email_tv,
                        :lx_id, :lx, :email_lx, :ndd, :ddlm, :ngay_dg, :ngay_ht
                     )'
                )->execute($params);
                $eid = (int) $db->lastInsertId();
            }

            AuditLogService::record($request, sprintf('Cập nhật Đoàn đánh giá HS %s (Ngày ĐG: %s)', $dossier['so_ho_so'], $ngayDg ?? '-'), 'cnhq_evaluations', $db);
            return $eid;
        });

        Response::ok(['id' => $evalId, 'message' => 'Đã lưu thông tin Đoàn đánh giá thành công.']);
    }

    public function exportEvaluationDoc(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $docType = strtolower(trim((string) ($request->params['docType'] ?? '')));
        if (!in_array($docType, ['pdx', 'khdg', 'qdct', 'bblv', 'bcdg'], true)) {
            Response::error('INVALID_DOC_TYPE', 'Loại phiếu không hợp lệ (chấp nhận: pdx, khdg, qdct, bblv, bcdg).', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $eStmt = $pdo->prepare('SELECT * FROM cnhq_evaluations WHERE dossier_id = :did ORDER BY id DESC LIMIT 1');
        $eStmt->execute([':did' => $id]);
        $evaluation = $eStmt->fetch() ?: [];

        $pStmt = $pdo->prepare('SELECT * FROM cnhq_products WHERE dossier_id = :did ORDER BY stt ASC');
        $pStmt->execute([':did' => $id]);
        $products = $pStmt->fetchAll();

        $binary = DocxTemplateService::generateEvaluationDocx($docType, $dossier, $evaluation, $products);
        $safe = preg_replace('/[^A-Za-z0-9_-]/', '_', (string) $dossier['so_ho_so']) ?: ('HS_' . $id);
        $fileName = strtoupper($docType) . '_' . $safe . '.docx';

        AuditLogService::record($request, "Xuất phiếu Đoàn đánh giá ({$docType}) cho HS {$dossier['so_ho_so']}", 'cnhq_evaluations', $pdo);
        $this->streamDocx($binary, $fileName);
    }

    // =========================================================================
    // LẤY MẪU PT7 (tbllaymau2) & XUẤT BIÊN BẢN
    // =========================================================================

    public function getSamplingPt7(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $sStmt = $pdo->prepare('SELECT id, dossier_id, so_ho_so, stt_ky_hieu, id_lo_hang, stt, ky_hieu, serial, ghi_chu, created FROM cnhq_sampling_items WHERE dossier_id = :did ORDER BY id_lo_hang ASC, stt ASC, id ASC');
        $sStmt->execute([':did' => $id]);
        $samples = $sStmt->fetchAll();

        $pStmt = $pdo->prepare("SELECT id, stt, ten_san_pham_vn, ky_hieu FROM cnhq_products WHERE dossier_id = :did AND phuong_thuc_chung_nhan = '7' ORDER BY stt ASC");
        $pStmt->execute([':did' => $id]);

        Response::ok([
            'samples' => $samples,
            'pt7_products' => $pStmt->fetchAll(),
        ]);
    }

    public function saveSamplingPt7(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $samples = (array) $request->input('samples', []);
        $syncToReports = filter_var($request->input('sync_serials_to_reports', false), FILTER_VALIDATE_BOOLEAN);

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);
        $soHoSo = (string) $dossier['so_ho_so'];

        $savedCount = Database::transaction(function (PDO $db) use ($request, $id, $soHoSo, $samples, $syncToReports): int {
            $db->prepare('DELETE FROM cnhq_sampling_items WHERE dossier_id = :did')->execute([':did' => $id]);
            $ins = $db->prepare(
                'INSERT INTO cnhq_sampling_items (dossier_id, so_ho_so, stt_ky_hieu, id_lo_hang, stt, ky_hieu, serial, ghi_chu)
                 VALUES (:did, :shs, :stt_kh, :lo, :stt, :kh, :serial, :gc)'
            );
            $count = 0;
            $serialsByKyHieu = [];
            foreach ($samples as $idx => $s) {
                $kh = trim((string) ($s['ky_hieu'] ?? ''));
                $serial = trim((string) ($s['serial'] ?? ''));
                if ($kh === '' && $serial === '') {
                    continue;
                }
                $count++;
                $ins->execute([
                    ':did' => $id,
                    ':shs' => $soHoSo,
                    ':stt_kh' => $this->nullableInt($s['stt_ky_hieu'] ?? null),
                    ':lo' => trim((string) ($s['id_lo_hang'] ?? 'Lô hàng 1')) ?: 'Lô hàng 1',
                    ':stt' => (int) ($s['stt'] ?? $count),
                    ':kh' => $kh,
                    ':serial' => $serial,
                    ':gc' => trim((string) ($s['ghi_chu'] ?? '')),
                ]);
                if ($kh !== '' && $serial !== '') {
                    $serialsByKyHieu[$kh][] = $serial;
                }
            }

            // Tùy chọn đồng bộ chuỗi serial sang dòng KQĐK của sản phẩm cùng ký hiệu
            if ($syncToReports && !empty($serialsByKyHieu)) {
                $pStmt = $db->prepare('SELECT id, ky_hieu FROM cnhq_products WHERE dossier_id = :did');
                $pStmt->execute([':did' => $id]);
                foreach ($pStmt->fetchAll() as $p) {
                    $kh = trim((string) ($p['ky_hieu'] ?? ''));
                    if (isset($serialsByKyHieu[$kh])) {
                        $joined = implode(', ', array_unique($serialsByKyHieu[$kh]));
                        $db->prepare('UPDATE cnhq_product_test_reports SET serial_mau_san_pham_do_kiem = :ser WHERE product_id = :pid')
                            ->execute([':ser' => $joined, ':pid' => (int) $p['id']]);
                    }
                }
            }

            AuditLogService::record($request, sprintf('Cập nhật bảng lấy mẫu PT7 (%d mẫu) cho HS %s', $count, $soHoSo), 'cnhq_sampling_items', $db);
            return $count;
        });

        Response::ok(['count' => $savedCount, 'message' => "Đã lưu {$savedCount} dòng mẫu PT7."]);
    }

    public function exportSamplingDoc(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $docType = strtolower(trim((string) ($request->params['docType'] ?? 'bblv')));
        if (!in_array($docType, ['bblv', 'bcdg'], true)) {
            Response::error('INVALID_DOC_TYPE', 'Loại phiếu lấy mẫu chỉ chấp nhận bblv hoặc bcdg.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $eStmt = $pdo->prepare('SELECT * FROM cnhq_evaluations WHERE dossier_id = :did ORDER BY id DESC LIMIT 1');
        $eStmt->execute([':did' => $id]);
        $evaluation = $eStmt->fetch() ?: null;

        $pStmt = $pdo->prepare("SELECT * FROM cnhq_products WHERE dossier_id = :did AND phuong_thuc_chung_nhan = '7' ORDER BY stt ASC");
        $pStmt->execute([':did' => $id]);
        $products = $pStmt->fetchAll();

        $sStmt = $pdo->prepare('SELECT * FROM cnhq_sampling_items WHERE dossier_id = :did ORDER BY id_lo_hang ASC, stt ASC, id ASC');
        $sStmt->execute([':did' => $id]);
        $samples = $sStmt->fetchAll();

        $binary = DocxTemplateService::generateSamplingDocx($docType, $dossier, $evaluation, $products, $samples);
        $safe = preg_replace('/[^A-Za-z0-9_-]/', '_', (string) $dossier['so_ho_so']) ?: ('HS_' . $id);
        $this->streamDocx($binary, strtoupper($docType) . '_LayMau_PT7_' . $safe . '.docx');
    }

    public function exportPdg(Request $request): void
    {
        $this->exportPdgDoc($request, 'pdg');
    }

    public function exportDxpd(Request $request): void
    {
        $this->exportPdgDoc($request, 'dxpd');
    }

    private function exportPdgDoc(Request $request, string $docType): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $rawProductIds = trim((string) $request->input('product_ids', ''));
        $selectedIds = [];
        if ($rawProductIds !== '') {
            foreach (explode(',', $rawProductIds) as $tok) {
                $pid = (int) trim($tok);
                if ($pid > 0) {
                    $selectedIds[$pid] = $pid;
                }
            }
        }

        if (!empty($selectedIds)) {
            $in = implode(',', array_fill(0, count($selectedIds), '?'));
            $pStmt = $pdo->prepare("SELECT * FROM cnhq_products WHERE dossier_id = ? AND id IN ({$in}) ORDER BY stt ASC, id ASC");
            $pStmt->execute(array_merge([$id], array_values($selectedIds)));
        } else {
            $pStmt = $pdo->prepare('SELECT * FROM cnhq_products WHERE dossier_id = :did ORDER BY stt ASC, id ASC');
            $pStmt->execute([':did' => $id]);
        }
        $products = $pStmt->fetchAll();

        if (empty($products)) {
            Response::error('EMPTY_DOSSIER', 'Không có sản phẩm nào được chọn để xuất phiếu.', 422);
        }

        $pids = array_map(static fn (array $r): int => (int) $r['id'], $products);
        $in = implode(',', array_fill(0, count($pids), '?'));
        $cMap = [];
        $cs = $pdo->prepare("SELECT * FROM cnhq_certificates WHERE product_id IN ({$in})");
        $cs->execute($pids);
        foreach ($cs->fetchAll() as $r) {
            $cMap[(int) $r['product_id']] = $r;
        }
        $tMap = [];
        $ts = $pdo->prepare("SELECT * FROM cnhq_product_test_reports WHERE product_id IN ({$in}) ORDER BY sort_order ASC");
        $ts->execute($pids);
        foreach ($ts->fetchAll() as $r) {
            $tMap[(int) $r['product_id']][] = $r;
        }
        $lMap = [];
        $ls = $pdo->prepare("SELECT * FROM cnhq_product_pt7_lots WHERE product_id IN ({$in})");
        $ls->execute($pids);
        foreach ($ls->fetchAll() as $r) {
            $lMap[(int) $r['product_id']] = $r;
        }
        foreach ($products as &$p) {
            $pid = (int) $p['id'];
            $p['certificate'] = $cMap[$pid] ?? null;
            $p['test_reports'] = $tMap[$pid] ?? [];
            $p['pt7_lot'] = $lMap[$pid] ?? null;
        }
        unset($p);

        $fnByBatch = [];
        $fnStmt = $pdo->prepare('SELECT batch_id, so_thong_bao_nop_tien, ngay_tbp, tong_sau_vat FROM cnhq_fee_notices WHERE dossier_id = :did ORDER BY id DESC');
        $fnStmt->execute([':did' => $id]);
        $allFees = $fnStmt->fetchAll();
        foreach ($allFees as $fn) {
            $bid = (int) ($fn['batch_id'] ?? 0);
            if ($bid > 0 && !isset($fnByBatch[$bid])) {
                $fnByBatch[$bid] = $fn;
            }
        }
        $defaultFee = $allFees[0] ?? null;

        // Lấy ý kiến nội bộ (cnhq_comments) — lọc theo từng sản phẩm (idtn = product.id hoặc 0)
        $cmtAllStmt = $pdo->prepare('SELECT idtn, y_kien, created, nguoi_y_kien, ghi_chu FROM cnhq_comments WHERE dossier_id = :did AND trang_thai_xl = 0 ORDER BY id ASC');
        $cmtAllStmt->execute([':did' => $id]);
        $allComments = $cmtAllStmt->fetchAll();

        $commentsForProduct = static function (int $pid) use ($allComments): array {
            $res = [];
            foreach ($allComments as $c) {
                $idtn = (int) ($c['idtn'] ?? 0);
                if ($idtn === $pid || $idtn === 0) {
                    $res[] = $c;
                }
            }
            return $res;
        };

        $safeHs = preg_replace('/[^A-Za-z0-9_-]/', '_', (string) $dossier['so_ho_so']) ?: ('HS_' . $id);

        // Xuất PĐG: khớp frmPdg.vb — xuất cho từng sản phẩm (1 SP -> .docx; nhiều SP -> .zip chứa từng .docx)
        if ($docType === 'pdg') {
            AuditLogService::record($request, sprintf('Xuất Phiếu ĐG (%d SP) cho HS %s', count($products), $dossier['so_ho_so']), 'cnhq_dossiers', $pdo);

            if (count($products) === 1) {
                $p0 = $products[0];
                $pid = (int) $p0['id'];
                $bid = (int) ($p0['batch_id'] ?? 0);
                $fee = ($bid > 0 && isset($fnByBatch[$bid])) ? $fnByBatch[$bid] : $defaultFee;
                $binary = DocxTemplateService::generatePdgOrDxpdDocx('pdg', $dossier, [$p0], $commentsForProduct($pid), $fee);
                $safeKh = preg_replace('/[^A-Za-z0-9_-]/', '_', (string) ($p0['ky_hieu'] ?? 'SP')) ?: 'SP';
                $pt = (string) ($p0['phuong_thuc_chung_nhan'] ?? '3');
                $stt = (string) ($p0['stt'] ?? '1');
                $this->streamDocx($binary, "HS-{$safeHs}-PDG-PT{$pt}-KH-{$safeKh}-{$stt}.docx");
            }

            $tmpZip = tempnam(sys_get_temp_dir(), 'pdg_zip_');
            if ($tmpZip === false) {
                Response::error('ZIP_ERROR', 'Không thể tạo tệp nén tạm thời.', 500);
            }
            $zip = new \ZipArchive();
            if ($zip->open($tmpZip, \ZipArchive::CREATE | \ZipArchive::OVERWRITE) !== true) {
                @unlink($tmpZip);
                Response::error('ZIP_ERROR', 'Không thể khởi tạo tệp ZIP xuất PĐG.', 500);
            }

            foreach ($products as $p) {
                $pid = (int) $p['id'];
                $bid = (int) ($p['batch_id'] ?? 0);
                $fee = ($bid > 0 && isset($fnByBatch[$bid])) ? $fnByBatch[$bid] : $defaultFee;
                $binary = DocxTemplateService::generatePdgOrDxpdDocx('pdg', $dossier, [$p], $commentsForProduct($pid), $fee);
                $safeKh = preg_replace('/[^A-Za-z0-9_-]/', '_', (string) ($p['ky_hieu'] ?? 'SP')) ?: 'SP';
                $pt = (string) ($p['phuong_thuc_chung_nhan'] ?? '3');
                $stt = (string) ($p['stt'] ?? '1');
                $zip->addFromString("HS-{$safeHs}-PDG-PT{$pt}-KH-{$safeKh}-{$stt}.docx", $binary);
            }
            $zip->close();

            $zipBytes = (string) file_get_contents($tmpZip);
            @unlink($tmpZip);
            http_response_code(200);
            header('Content-Type: application/zip');
            header('Content-Disposition: attachment; filename="Bo_PDG_' . $safeHs . '.zip"');
            header('Content-Length: ' . strlen($zipBytes));
            echo $zipBytes;
            exit;
        }

        // Phiếu đề xuất phê duyệt (ĐXPD)
        $binary = DocxTemplateService::generatePdgOrDxpdDocx($docType, $dossier, $products, $allComments, $defaultFee);
        AuditLogService::record($request, "Xuất Phieu_DXPD_ cho HS {$dossier['so_ho_so']}", 'cnhq_dossiers', $pdo);
        $this->streamDocx($binary, 'Phieu_DXPD_' . $safeHs . '.docx');
    }

    // =========================================================================
    // DỪNG XỬ LÝ & KHÔI PHỤC HỒ SƠ DỪNG
    // =========================================================================

    public function stopDossier(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $reason = trim((string) $request->input('reason', ''));
        if ($id <= 0 || $reason === '') {
            Response::error('VALIDATION_ERROR', 'Bắt buộc nhập nội dung / lý do dừng xử lý hồ sơ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $pStmt = $pdo->prepare('SELECT id, trang_thai FROM cnhq_products WHERE dossier_id = :did');
        $pStmt->execute([':did' => $id]);
        $prods = $pStmt->fetchAll();
        if (empty($prods)) {
            Response::error('EMPTY_DOSSIER', 'Hồ sơ chưa có sản phẩm.', 422);
        }

        $allowed = ['Đang xử lý', 'Thẩm định chưa nhất trí', 'Thẩm định không nhất trí'];
        $prevMap = [];
        foreach ($prods as $p) {
            $st = (string) $p['trang_thai'];
            if (!in_array($st, $allowed, true)) {
                Response::error(
                    'INVALID_STATE_TRANSITION',
                    "Chỉ được yêu cầu Dừng xử lý khi hồ sơ đang ở trạng thái \"Đang xử lý\" hoặc \"Thẩm định không nhất trí\" (hiện tại: \"{$st}\").",
                    409
                );
            }
            $prevMap[(string) $p['id']] = $st;
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');
        $prevSummary = implode(', ', array_unique(array_values($prevMap)));

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $reason, $prevMap, $prevSummary, $actorId, $actorName): void {
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Chờ phê duyệt dừng xử lý', last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);
            $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Chờ phê duyệt dừng xử lý' WHERE dossier_id = :did AND trang_thai NOT IN ('Đã trả GCN','Hoàn thành')")
                ->execute([':did' => $id]);

            $this->recordHistory(
                $db,
                $id,
                null,
                null,
                $prevSummary,
                'Chờ phê duyệt dừng xử lý',
                'STOP_REQUEST',
                $actorId,
                $actorName,
                $reason,
                ['previous_statuses' => $prevMap, 'requester_id' => $actorId]
            );
            CommentLogService::recordForDossier($db, $id, (string) $dossier['so_ho_so'], "Đề nghị dừng xử lý: {$reason}", $actorName, 'Dừng xử lý', 0);
            AuditLogService::record($request, sprintf('Đề nghị dừng xử lý HS %s. Nội dung: %s', $dossier['so_ho_so'], $reason), 'cnhq_dossiers', $db);

            $approvers = NotificationService::findStopResumeApprovers($db, (string) ($dossier['ma_i'] ?? 'A'));
            NotificationService::notifyUsers(
                $db,
                $approvers,
                'STOP_REQUEST',
                "Chờ phê duyệt dừng xử lý: {$dossier['so_ho_so']}",
                "{$actorName} yêu cầu dừng xử lý HS {$dossier['so_ho_so']}. Nội dung: {$reason}",
                $id,
                (string) $dossier['so_ho_so'],
                "/dossiers/{$id}",
                'dossier',
                $actorId,
                $actorName
            );
        });

        Response::ok(['message' => 'Đã gửi yêu cầu dừng xử lý (trạng thái chuyển sang "Chờ phê duyệt dừng xử lý").']);
    }

    public function decideStop(Request $request): void
    {
        $this->assertCanApproveStopResume($request->user ?? []);

        $id = (int) ($request->params['id'] ?? 0);
        $decision = strtolower(trim((string) $request->input('decision', '')));
        $reason = trim((string) $request->input('reason', ''));

        if ($id <= 0 || !in_array($decision, ['approve', 'reject'], true)) {
            Response::error('VALIDATION_ERROR', 'Quyết định phải là approve hoặc reject.', 422);
        }
        if ($decision === 'reject' && $reason === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập lý do từ chối dừng xử lý.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $chk = $pdo->prepare("SELECT COUNT(*) FROM cnhq_products WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt dừng xử lý'");
        $chk->execute([':did' => $id]);
        if ((int) $chk->fetchColumn() === 0) {
            Response::error('INVALID_STATE_TRANSITION', 'Hồ sơ không ở trạng thái "Chờ phê duyệt dừng xử lý".', 409);
        }

        $hStmt = $pdo->prepare("SELECT actor_id, from_status, meta_json FROM cnhq_status_history WHERE dossier_id = :did AND action = 'STOP_REQUEST' ORDER BY id DESC LIMIT 1");
        $hStmt->execute([':did' => $id]);
        $reqHist = $hStmt->fetch() ?: [];
        $reqMeta = !empty($reqHist['meta_json']) ? json_decode((string) $reqHist['meta_json'], true) : [];
        $prevMap = is_array($reqMeta['previous_statuses'] ?? null) ? $reqMeta['previous_statuses'] : [];
        $requesterId = (int) ($reqHist['actor_id'] ?? ($reqMeta['requester_id'] ?? 0));

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $decision, $reason, $prevMap, $requesterId, $actorId, $actorName): void {
            if ($decision === 'approve') {
                $db->prepare("UPDATE cnhq_products SET trang_thai = 'Dừng xử lý', last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt dừng xử lý'")
                    ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);
                $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Dừng xử lý' WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt dừng xử lý'")
                    ->execute([':did' => $id]);

                $note = $reason !== '' ? $reason : 'Đã phê duyệt dừng xử lý hồ sơ';
                $this->recordHistory($db, $id, null, null, 'Chờ phê duyệt dừng xử lý', 'Dừng xử lý', 'STOP_APPROVED', $actorId, $actorName, $note);
                CommentLogService::recordForDossier($db, $id, (string) $dossier['so_ho_so'], $note, $actorName, 'Dừng xử lý', 0);
                AuditLogService::record($request, sprintf('Phê duyệt dừng xử lý HS %s. Ghi chú: %s', $dossier['so_ho_so'], $note), 'cnhq_dossiers', $db);

                NotificationService::notifyUsers(
                    $db,
                    [$dossier['nguoi_xu_ly_id'] ?? null, $requesterId],
                    'STOP_APPROVED',
                    "Đã phê duyệt dừng xử lý: {$dossier['so_ho_so']}",
                    "{$actorName} đã phê duyệt dừng xử lý HS {$dossier['so_ho_so']}.",
                    $id,
                    (string) $dossier['so_ho_so'],
                    "/dossiers/{$id}",
                    'dossier',
                    $actorId,
                    $actorName
                );
            } else {
                $pStmt = $db->prepare("SELECT id FROM cnhq_products WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt dừng xử lý'");
                $pStmt->execute([':did' => $id]);
                $pids = $pStmt->fetchAll(PDO::FETCH_COLUMN);
                $updProd = $db->prepare('UPDATE cnhq_products SET trang_thai = :st, last_edit_by_id = :uid, last_edit = :uname WHERE id = :pid');
                $restoredList = [];
                foreach ($pids as $pid) {
                    $st = (string) ($prevMap[(string) $pid] ?? 'Đang xử lý');
                    if (!in_array($st, ['Đang xử lý', 'Thẩm định chưa nhất trí', 'Thẩm định không nhất trí'], true)) {
                        $st = 'Đang xử lý';
                    }
                    $updProd->execute([':st' => $st, ':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':pid' => (int) $pid]);
                    $restoredList[$st] = $st;
                }
                $restoreBatchSt = count($restoredList) === 1 ? reset($restoredList) : 'Đang xử lý';
                $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = :st WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt dừng xử lý'")
                    ->execute([':st' => $restoreBatchSt, ':did' => $id]);

                $this->recordHistory($db, $id, null, null, 'Chờ phê duyệt dừng xử lý', (string) $restoreBatchSt, 'STOP_REJECTED', $actorId, $actorName, $reason);
                CommentLogService::recordForDossier($db, $id, (string) $dossier['so_ho_so'], "Từ chối dừng xử lý: {$reason}", $actorName, 'Dừng xử lý', 0);
                AuditLogService::record($request, sprintf('Từ chối dừng xử lý HS %s. Lý do: %s', $dossier['so_ho_so'], $reason), 'cnhq_dossiers', $db);

                NotificationService::notifyUsers(
                    $db,
                    [$dossier['nguoi_xu_ly_id'] ?? null, $requesterId],
                    'STOP_REJECTED',
                    "Từ chối dừng xử lý: {$dossier['so_ho_so']}",
                    "{$actorName} không phê duyệt dừng xử lý HS {$dossier['so_ho_so']}. Lý do: {$reason}",
                    $id,
                    (string) $dossier['so_ho_so'],
                    "/dossiers/{$id}",
                    'dossier',
                    $actorId,
                    $actorName
                );
            }
        });

        $msg = $decision === 'approve'
            ? 'Đã phê duyệt dừng xử lý (trạng thái: "Dừng xử lý").'
            : 'Đã từ chối yêu cầu dừng xử lý và trả hồ sơ về trạng thái trước đó.';
        Response::ok(['message' => $msg]);
    }

    public function resumeDossier(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $reason = trim((string) $request->input('reason', ''));

        if ($id <= 0 || $reason === '') {
            Response::error('VALIDATION_ERROR', 'Bắt buộc nhập nội dung / lý do đề nghị tiếp tục xử lý hồ sơ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $chk = $pdo->prepare("SELECT COUNT(*) FROM cnhq_products WHERE dossier_id = :did AND trang_thai = 'Dừng xử lý'");
        $chk->execute([':did' => $id]);
        if ((int) $chk->fetchColumn() === 0) {
            Response::error('INVALID_STATE_TRANSITION', 'Hồ sơ không ở trạng thái "Dừng xử lý".', 409);
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $reason, $actorId, $actorName): void {
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Chờ phê duyệt tiếp tục xử lý', last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did AND trang_thai = 'Dừng xử lý'")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);
            $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Chờ phê duyệt tiếp tục xử lý' WHERE dossier_id = :did AND trang_thai = 'Dừng xử lý'")
                ->execute([':did' => $id]);

            $this->recordHistory($db, $id, null, null, 'Dừng xử lý', 'Chờ phê duyệt tiếp tục xử lý', 'RESUME_REQUEST', $actorId, $actorName, $reason, ['requester_id' => $actorId]);
            CommentLogService::recordForDossier($db, $id, (string) $dossier['so_ho_so'], "Đề nghị tiếp tục xử lý: {$reason}", $actorName, 'Tiếp tục xử lý', 0);
            AuditLogService::record($request, sprintf('Đề nghị tiếp tục xử lý HS %s. Nội dung: %s', $dossier['so_ho_so'], $reason), 'cnhq_dossiers', $db);

            $approvers = NotificationService::findStopResumeApprovers($db, (string) ($dossier['ma_i'] ?? 'A'));
            NotificationService::notifyUsers(
                $db,
                $approvers,
                'RESUME_REQUEST',
                "Chờ phê duyệt tiếp tục xử lý: {$dossier['so_ho_so']}",
                "{$actorName} đề nghị tiếp tục xử lý HS {$dossier['so_ho_so']}. Nội dung: {$reason}",
                $id,
                (string) $dossier['so_ho_so'],
                "/dossiers/{$id}",
                'dossier',
                $actorId,
                $actorName
            );
        });

        Response::ok(['message' => 'Đã gửi đề nghị tiếp tục xử lý (trạng thái chuyển sang "Chờ phê duyệt tiếp tục xử lý").']);
    }

    public function decideResume(Request $request): void
    {
        $this->assertCanApproveStopResume($request->user ?? []);

        $id = (int) ($request->params['id'] ?? 0);
        $decision = strtolower(trim((string) $request->input('decision', '')));
        $reason = trim((string) $request->input('reason', ''));

        if ($id <= 0 || !in_array($decision, ['approve', 'reject'], true)) {
            Response::error('VALIDATION_ERROR', 'Quyết định phải là approve hoặc reject.', 422);
        }
        if ($decision === 'reject' && $reason === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập lý do từ chối tiếp tục xử lý.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $chk = $pdo->prepare("SELECT COUNT(*) FROM cnhq_products WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt tiếp tục xử lý'");
        $chk->execute([':did' => $id]);
        if ((int) $chk->fetchColumn() === 0) {
            Response::error('INVALID_STATE_TRANSITION', 'Hồ sơ không ở trạng thái "Chờ phê duyệt tiếp tục xử lý".', 409);
        }

        $hStmt = $pdo->prepare("SELECT actor_id FROM cnhq_status_history WHERE dossier_id = :did AND action = 'RESUME_REQUEST' ORDER BY id DESC LIMIT 1");
        $hStmt->execute([':did' => $id]);
        $requesterId = (int) $hStmt->fetchColumn();

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $decision, $reason, $requesterId, $actorId, $actorName): void {
            if ($decision === 'approve') {
                $db->prepare("UPDATE cnhq_products SET trang_thai = 'Đang xử lý', last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt tiếp tục xử lý'")
                    ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);
                $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Đang xử lý' WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt tiếp tục xử lý'")
                    ->execute([':did' => $id]);

                $note = $reason !== '' ? $reason : 'Đã phê duyệt tiếp tục xử lý hồ sơ';
                $this->recordHistory($db, $id, null, null, 'Chờ phê duyệt tiếp tục xử lý', 'Đang xử lý', 'RESUME_APPROVED', $actorId, $actorName, $note);
                CommentLogService::recordForDossier($db, $id, (string) $dossier['so_ho_so'], $note, $actorName, 'Tiếp tục xử lý', 0);
                AuditLogService::record($request, sprintf('Phê duyệt tiếp tục xử lý HS %s. Ghi chú: %s', $dossier['so_ho_so'], $note), 'cnhq_dossiers', $db);

                NotificationService::notifyUsers(
                    $db,
                    [$dossier['nguoi_xu_ly_id'] ?? null, $requesterId],
                    'RESUME_APPROVED',
                    "Đã phê duyệt tiếp tục xử lý: {$dossier['so_ho_so']}",
                    "{$actorName} đã phê duyệt cho phép tiếp tục xử lý HS {$dossier['so_ho_so']}.",
                    $id,
                    (string) $dossier['so_ho_so'],
                    "/dossiers/{$id}",
                    'dossier',
                    $actorId,
                    $actorName
                );
            } else {
                $db->prepare("UPDATE cnhq_products SET trang_thai = 'Dừng xử lý', last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt tiếp tục xử lý'")
                    ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);
                $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Dừng xử lý' WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt tiếp tục xử lý'")
                    ->execute([':did' => $id]);

                $this->recordHistory($db, $id, null, null, 'Chờ phê duyệt tiếp tục xử lý', 'Dừng xử lý', 'RESUME_REJECTED', $actorId, $actorName, $reason);
                CommentLogService::recordForDossier($db, $id, (string) $dossier['so_ho_so'], "Từ chối tiếp tục xử lý: {$reason}", $actorName, 'Tiếp tục xử lý', 0);
                AuditLogService::record($request, sprintf('Từ chối tiếp tục xử lý HS %s. Lý do: %s', $dossier['so_ho_so'], $reason), 'cnhq_dossiers', $db);

                NotificationService::notifyUsers(
                    $db,
                    [$dossier['nguoi_xu_ly_id'] ?? null, $requesterId],
                    'RESUME_REJECTED',
                    "Từ chối tiếp tục xử lý: {$dossier['so_ho_so']}",
                    "{$actorName} từ chối yêu cầu tiếp tục xử lý HS {$dossier['so_ho_so']}. Lý do: {$reason}",
                    $id,
                    (string) $dossier['so_ho_so'],
                    "/dossiers/{$id}",
                    'dossier',
                    $actorId,
                    $actorName
                );
            }
        });

        $msg = $decision === 'approve'
            ? 'Đã phê duyệt tiếp tục xử lý (trạng thái chuyển về "Đang xử lý").'
            : 'Đã từ chối yêu cầu tiếp tục xử lý (giữ nguyên trạng thái "Dừng xử lý").';
        Response::ok(['message' => $msg]);
    }

    /** @param array<string, mixed> $user */
    private function assertCanApproveStopResume(array $user): void
    {
        if (!empty($user['can_approve_stop_resume'])) {
            return;
        }
        Response::error(
            'FORBIDDEN',
            'Chỉ cán bộ có quyền Phê duyệt (quyenpd) hoặc Giám đốc mới được phép phê duyệt dừng / tiếp tục xử lý hồ sơ.',
            403
        );
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    /**
     * @param array<string, mixed> $user
     * @return array<string, mixed>
     */
    private function findAuthorizedDossier(PDO $pdo, int $dossierId, array $user): array
    {
        if ($dossierId <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }
        $stmt = $pdo->prepare('SELECT * FROM cnhq_dossiers WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $dossierId]);
        $dossier = $stmt->fetch();
        if (!$dossier) {
            Response::error('NOT_FOUND', 'Không tìm thấy hồ sơ.', 404);
        }
        if (!PolicyGuard::canAccessDossier($user, $dossier)) {
            Response::error('FORBIDDEN', 'Bạn không có quyền thao tác hồ sơ thuộc phạm vi đơn vị hoặc cán bộ khác.', 403);
        }
        return $dossier;
    }

    /** @return array<string, mixed> */
    private function findActiveStaff(PDO $pdo, int $staffId, string $label): array
    {
        $stmt = $pdo->prepare("SELECT id, hoten, email, ma_i, gioitinh, quyenxl, quyentd FROM tblcanbo WHERE id = :id AND trangthai = 'Enable' LIMIT 1");
        $stmt->execute([':id' => $staffId]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::error('INVALID_STAFF', "{$label} không tồn tại hoặc đang bị khóa.", 422);
        }
        return $row;
    }

    /** @param array<string, mixed>|null $meta */
    private function recordHistory(
        PDO $db,
        int $dossierId,
        ?int $batchId,
        ?int $productId,
        ?string $from,
        string $to,
        string $action,
        int $actorId,
        string $actorName,
        ?string $reason = null,
        ?array $meta = null
    ): void {
        $db->prepare(
            'INSERT INTO cnhq_status_history (dossier_id, batch_id, product_id, from_status, to_status, action, actor_id, actor_name, reason, meta_json)
             VALUES (:did, :bid, :pid, :f, :t, :act, :uid, :uname, :reason, :meta)'
        )->execute([
            ':did' => $dossierId,
            ':bid' => $batchId,
            ':pid' => $productId,
            ':f' => $from,
            ':t' => $to,
            ':act' => $action,
            ':uid' => $actorId > 0 ? $actorId : null,
            ':uname' => $actorName,
            ':reason' => $reason,
            ':meta' => $meta !== null ? json_encode($meta, JSON_UNESCAPED_UNICODE) : null,
        ]);
    }

    private function streamDocx(string $binary, string $fileName): void
    {
        http_response_code(200);
        header('Content-Type: application/vnd.openxmlformats-officedocument.wordprocessingml.document');
        header('Content-Disposition: attachment; filename="' . $fileName . '"');
        header('Content-Length: ' . strlen($binary));
        echo $binary;
        exit;
    }

    private function isValidDate(string $val): bool
    {
        $dt = \DateTimeImmutable::createFromFormat('!Y-m-d', $val);
        return $dt instanceof \DateTimeImmutable && $dt->format('Y-m-d') === $val;
    }

    private function nullableDate(mixed $val): ?string
    {
        $s = trim((string) ($val ?? ''));
        if ($s === '') {
            return null;
        }
        if (!$this->isValidDate($s)) {
            Response::error('VALIDATION_ERROR', "Giá trị ngày '{$s}' không đúng định dạng YYYY-MM-DD.", 422);
        }
        return $s;
    }

    private function nullableInt(mixed $val): ?int
    {
        if ($val === null || $val === '') {
            return null;
        }
        return is_numeric($val) ? (int) $val : null;
    }

    private function nullIfEmpty(mixed $val): ?string
    {
        if ($val === null) {
            return null;
        }
        $s = trim((string) $val);
        return $s === '' ? null : $s;
    }
}
