<?php
declare(strict_types=1);

namespace App\Controllers\Catalog;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;
use App\Services\CounterService;
use App\Services\MailerService;
use PDO;

/**
 * Danh mục Doanh nghiệp 3 cấp (tbldn1 -> tbldn2 -> tbldn3) & Cấp mã CODE nguyên tử (tblcode + CounterService).
 * Khắc phục các lỗi cũ: race condition FrmCode, update theo tên DN thay vì id, và lỗi nút btAdd1 ở frmDn.
 */
final class EnterpriseController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $q = trim((string) $request->input('q', ''));
        $duyet = trim((string) $request->input('duyet', ''));
        $onlyPendingCode = filter_var($request->input('pending_code', false), FILTER_VALIDATE_BOOLEAN);
        $page = max(1, (int) $request->input('page', 1));
        $perPage = max(10, min(100, (int) $request->input('per_page', 25)));
        $offset = ($page - 1) * $perPage;

        $where = ['1 = 1'];
        $params = [];

        if ($q !== '') {
            $where[] = '(don_vi_de_nghi_cnhq_vn LIKE :q1 OR don_vi_de_nghi_cnhq_en LIKE :q2 OR ma_so_dn LIKE :q3 OR maquanly LIKE :q4)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
            $params[':q3'] = $like;
            $params[':q4'] = $like;
        }
        if ($duyet !== '' && in_array($duyet, ['Đã duyệt', 'Chưa duyệt'], true)) {
            $where[] = 'duyet = :duyet';
            $params[':duyet'] = $duyet;
        }
        if ($onlyPendingCode) {
            $where[] = '(ngaydenghi IS NOT NULL AND (maquanly IS NULL OR maquanly = ""))';
        }

        $whereSql = implode(' AND ', $where);

        $countStmt = $pdo->prepare("SELECT COUNT(*) FROM tbldn1 WHERE {$whereSql}");
        $countStmt->execute($params);
        $total = (int) $countStmt->fetchColumn();

        $hasPortalCols = false;
        try {
            $cChk = $pdo->query("SHOW COLUMNS FROM tbldn1 LIKE 'portal_username'");
            $hasPortalCols = $cChk !== false && $cChk->fetch() !== false;
        } catch (\Throwable) {
            $hasPortalCols = false;
        }

        $portalSelect = $hasPortalCols
            ? ', portal_username, portal_email, portal_status, portal_must_change_password, portal_last_login_at,
                 (portal_password IS NOT NULL AND portal_password <> \'\') AS has_portal_account'
            : ', NULL AS portal_username, NULL AS portal_email, \'Enable\' AS portal_status, 1 AS portal_must_change_password, NULL AS portal_last_login_at,
                 0 AS has_portal_account';

        $sql = "SELECT id, don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn,
                       dia_chi_dang_ky_kinh_doanh, dia_chi_en, email_nhan_hoa_don, quoc_gia, quymo,
                       duyet, maquanly, tenviettat, ngaydenghi, ngaycapcode, ngayindau, created{$portalSelect}
                FROM tbldn1
                WHERE {$whereSql}
                ORDER BY (ngaydenghi IS NOT NULL AND (maquanly IS NULL OR maquanly = '')) DESC,
                         (duyet = 'Chưa duyệt') DESC,
                         don_vi_de_nghi_cnhq_vn ASC
                LIMIT :lim OFFSET :off";

        $stmt = $pdo->prepare($sql);
        foreach ($params as $k => $v) {
            $stmt->bindValue($k, $v);
        }
        $stmt->bindValue(':lim', $perPage, PDO::PARAM_INT);
        $stmt->bindValue(':off', $offset, PDO::PARAM_INT);
        $stmt->execute();

        $quymoOptions = [];
        try {
            $quymoOptions = $pdo->query('SELECT id, quymo, dongia FROM tblpt5 ORDER BY id ASC')->fetchAll();
        } catch (\Throwable) {
        }

        Response::ok([
            'items' => $stmt->fetchAll(),
            'quymo_options' => $quymoOptions,
        ], [
            'page' => $page,
            'per_page' => $perPage,
            'total' => $total,
        ]);
    }

    public function store(Request $request): void
    {
        $vn = trim((string) $request->input('don_vi_de_nghi_cnhq_vn', ''));
        if ($vn === '') {
            Response::error('VALIDATION_ERROR', 'Tên doanh nghiệp (Tiếng Việt) là bắt buộc.', 422);
        }

        $canApprove = $this->userCan($request, 'catalog.dn.approve');
        $duyet = $canApprove ? 'Đã duyệt' : 'Chưa duyệt';

        $pdo = Database::pdo();
        $quymo = trim((string) $request->input('quymo', ''));
        $stmt = $pdo->prepare(
            'INSERT INTO tbldn1 (
                don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn,
                dia_chi_dang_ky_kinh_doanh, dia_chi_en, email_nhan_hoa_don, quoc_gia, quymo, duyet
             ) VALUES (:vn, :en, :mst, :dc_vn, :dc_en, :email, :qg, :quymo, :duyet)'
        );
        $stmt->execute([
            ':vn' => $vn,
            ':en' => trim((string) $request->input('don_vi_de_nghi_cnhq_en', '')),
            ':mst' => trim((string) $request->input('ma_so_dn', '')),
            ':dc_vn' => trim((string) $request->input('dia_chi_dang_ky_kinh_doanh', '')),
            ':dc_en' => trim((string) $request->input('dia_chi_en', '')),
            ':email' => trim((string) $request->input('email_nhan_hoa_don', '')),
            ':qg' => trim((string) $request->input('quoc_gia', 'Việt Nam')),
            ':quymo' => $quymo !== '' ? $quymo : null,
            ':duyet' => $duyet,
        ]);

        $newId = (int) $pdo->lastInsertId();
        AuditLogService::record($request, sprintf('Thêm doanh nghiệp #%d: %s (%s)', $newId, $vn, $duyet), 'tbldn1', $pdo);

        Response::ok(['id' => $newId, 'duyet' => $duyet, 'message' => 'Đã thêm doanh nghiệp thành công.'], null, 201);
    }

    public function update(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $vn = trim((string) $request->input('don_vi_de_nghi_cnhq_vn', ''));
        if ($id <= 0 || $vn === '') {
            Response::error('VALIDATION_ERROR', 'ID và Tên doanh nghiệp (Tiếng Việt) là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $quymo = trim((string) $request->input('quymo', ''));
        $stmt = $pdo->prepare(
            'UPDATE tbldn1 SET
                don_vi_de_nghi_cnhq_vn = :vn,
                don_vi_de_nghi_cnhq_en = :en,
                ma_so_dn = :mst,
                dia_chi_dang_ky_kinh_doanh = :dc_vn,
                dia_chi_en = :dc_en,
                email_nhan_hoa_don = :email,
                quoc_gia = :qg,
                quymo = :quymo
             WHERE id = :id'
        );
        $stmt->execute([
            ':vn' => $vn,
            ':en' => trim((string) $request->input('don_vi_de_nghi_cnhq_en', '')),
            ':mst' => trim((string) $request->input('ma_so_dn', '')),
            ':dc_vn' => trim((string) $request->input('dia_chi_dang_ky_kinh_doanh', '')),
            ':dc_en' => trim((string) $request->input('dia_chi_en', '')),
            ':email' => trim((string) $request->input('email_nhan_hoa_don', '')),
            ':qg' => trim((string) $request->input('quoc_gia', '')),
            ':quymo' => $quymo !== '' ? $quymo : null,
            ':id' => $id,
        ]);

        AuditLogService::record($request, sprintf('Cập nhật doanh nghiệp #%d: %s', $id, $vn), 'tbldn1', $pdo);
        Response::ok(['message' => 'Đã cập nhật thông tin doanh nghiệp.']);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID doanh nghiệp không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT id, don_vi_de_nghi_cnhq_vn, maquanly FROM tbldn1 WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $dn = $stmt->fetch();
        if (!$dn) {
            Response::error('NOT_FOUND', 'Không tìm thấy doanh nghiệp.', 404);
        }

        if (trim((string) ($dn['maquanly'] ?? '')) !== '') {
            Response::error('CODE_ALREADY_ISSUED', 'Không được xóa doanh nghiệp đã được cấp mã CODE quản lý.', 422);
        }

        Database::transaction(static function (PDO $db) use ($request, $id, $dn): void {
            // Xóa sạch liên hệ & đơn vị báo phí con thuộc DN1
            $dn2Ids = $db->prepare('SELECT id FROM tbldn2 WHERE id1 = :id');
            $dn2Ids->execute([':id' => $id]);
            $childIds = $dn2Ids->fetchAll(PDO::FETCH_COLUMN);
            if (!empty($childIds)) {
                $in = implode(',', array_fill(0, count($childIds), '?'));
                $db->prepare("DELETE FROM tbldn3 WHERE CAST(id2 AS UNSIGNED) IN ({$in})")->execute(array_map('intval', $childIds));
                $db->prepare('DELETE FROM tbldn2 WHERE id1 = :id')->execute([':id' => $id]);
            }
            $db->prepare('DELETE FROM tbldn1 WHERE id = :id')->execute([':id' => $id]);
            AuditLogService::record($request, sprintf('Xóa doanh nghiệp #%d: %s', $id, (string) $dn['don_vi_de_nghi_cnhq_vn']), 'tbldn1', $db);
        });

        Response::ok(['message' => 'Đã xóa doanh nghiệp.']);
    }

    public function approve(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $status = trim((string) $request->input('duyet', 'Đã duyệt'));
        if ($id <= 0 || !in_array($status, ['Đã duyệt', 'Chưa duyệt'], true)) {
            Response::error('VALIDATION_ERROR', 'Trạng thái duyệt không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('UPDATE tbldn1 SET duyet = :d WHERE id = :id')->execute([':d' => $status, ':id' => $id]);
        AuditLogService::record($request, sprintf('Cập nhật duyệt doanh nghiệp #%d -> %s', $id, $status), 'tbldn1', $pdo);

        Response::ok(['duyet' => $status, 'message' => "Đã cập nhật trạng thái duyệt: {$status}."]);
    }

    public function requestCode(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID doanh nghiệp không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT id, don_vi_de_nghi_cnhq_vn, maquanly FROM tbldn1 WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $dn = $stmt->fetch();
        if (!$dn) {
            Response::error('NOT_FOUND', 'Không tìm thấy doanh nghiệp.', 404);
        }
        if (trim((string) ($dn['maquanly'] ?? '')) !== '') {
            Response::error('CODE_EXISTS', 'Doanh nghiệp này đã được cấp mã CODE.', 409);
        }

        $pdo->prepare('UPDATE tbldn1 SET ngaydenghi = NOW() WHERE id = :id')->execute([':id' => $id]);
        AuditLogService::record($request, sprintf('Gửi yêu cầu cấp CODE cho doanh nghiệp #%d: %s', $id, (string) $dn['don_vi_de_nghi_cnhq_vn']), 'tbldn1', $pdo);

        Response::ok(['message' => 'Đã ghi nhận yêu cầu cấp mã CODE doanh nghiệp.']);
    }

    public function previewCode(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID doanh nghiệp không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT id, don_vi_de_nghi_cnhq_vn, dia_chi_dang_ky_kinh_doanh, maquanly, tenviettat, ngayindau FROM tbldn1 WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $dn = $stmt->fetch();
        if (!$dn) {
            Response::error('NOT_FOUND', 'Không tìm thấy doanh nghiệp.', 404);
        }

        $areas = $pdo->query('SELECT id, tinh, makhuvuc FROM tblcode ORDER BY tinh ASC')->fetchAll();
        $suggestedPrefix = $this->detectAreaPrefix($pdo, (string) ($dn['dia_chi_dang_ky_kinh_doanh'] ?? ''));

        $maxVn = (int) $pdo->query(
            "SELECT GREATEST(
                COALESCE((SELECT current_value FROM cnhq_counters WHERE counter_key = 'MA_QUAN_LY:VN' AND nam = 0), 0),
                COALESCE((SELECT MAX(CAST(RIGHT(maquanly, 5) AS UNSIGNED)) FROM tbldn1 WHERE LEFT(maquanly, 1) IN ('A','B','C') AND CHAR_LENGTH(maquanly) >= 8), 0)
            )"
        )->fetchColumn();

        $maxInt = (int) $pdo->query(
            "SELECT GREATEST(
                COALESCE((SELECT current_value FROM cnhq_counters WHERE counter_key = 'MA_QUAN_LY:INT' AND nam = 0), 0),
                COALESCE((SELECT MAX(CAST(RIGHT(maquanly, 5) AS UNSIGNED)) FROM tbldn1 WHERE LEFT(maquanly, 1) = 'I' AND CHAR_LENGTH(maquanly) >= 8), 0)
            )"
        )->fetchColumn();

        Response::ok([
            'enterprise' => $dn,
            'suggested_prefix' => $suggestedPrefix,
            'current_max_vn' => $maxVn,
            'current_max_int' => $maxInt,
            'areas' => $areas,
        ]);
    }

    public function issueOrUpdateCode(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID doanh nghiệp không hợp lệ.', 422);
        }

        $ngayInDau = trim((string) $request->input('ngayindau', ''));
        if ($ngayInDau !== '') {
            $dt = \DateTimeImmutable::createFromFormat('!Y-m-d', $ngayInDau);
            if (!($dt instanceof \DateTimeImmutable) || $dt->format('Y-m-d') !== $ngayInDau) {
                Response::error('VALIDATION_ERROR', 'Ngày in dấu phải đúng định dạng YYYY-MM-DD.', 422);
            }
        } else {
            $ngayInDau = null;
        }

        $areaPrefix = strtoupper(trim((string) $request->input('area_prefix', '')));
        $tenVietTat = strtoupper(trim((string) $request->input('tenviettat', 'TQC'))) ?: 'TQC';

        $result = Database::transaction(function (PDO $db) use ($request, $id, $areaPrefix, $tenVietTat, $ngayInDau): array {
            $stmt = $db->prepare('SELECT id, don_vi_de_nghi_cnhq_vn, dia_chi_dang_ky_kinh_doanh, maquanly FROM tbldn1 WHERE id = :id FOR UPDATE');
            $stmt->execute([':id' => $id]);
            $dn = $stmt->fetch();
            if (!$dn) {
                Response::error('NOT_FOUND', 'Không tìm thấy doanh nghiệp.', 404);
            }

            $existingCode = trim((string) ($dn['maquanly'] ?? ''));
            if ($existingCode !== '') {
                // Đã có CODE -> chỉ cập nhật ngày in dấu & tên viết tắt
                $db->prepare('UPDATE tbldn1 SET ngayindau = :nid, tenviettat = :tvt WHERE id = :id')
                    ->execute([':nid' => $ngayInDau, ':tvt' => $tenVietTat, ':id' => $id]);
                AuditLogService::record(
                    $request,
                    sprintf('Cập nhật ngày in dấu (%s) cho DN #%d (%s)', $ngayInDau ?? 'NULL', $id, $existingCode),
                    'tbldn1',
                    $db
                );
                return ['maquanly' => $existingCode, 'action' => 'updated_print_date'];
            }

            $prefix = $areaPrefix !== '' ? $areaPrefix : $this->detectAreaPrefix($db, (string) ($dn['dia_chi_dang_ky_kinh_doanh'] ?? ''));
            if (!preg_match('/^([ABC][0-9A-Z]{2}|INT)$/', $prefix)) {
                Response::error('VALIDATION_ERROR', 'Mã khu vực không hợp lệ (VD: A01, B01, C01 hoặc INT).', 422);
            }

            // Đồng bộ counter tối thiểu từ tbldn1 trước khi cấp số nguyên tử để tránh trùng số cũ
            $counter = new CounterService($db);
            $group = str_starts_with($prefix, 'I') ? 'INT' : 'VN';
            $legacyMax = (int) $db->query(
                $group === 'INT'
                    ? "SELECT COALESCE(MAX(CAST(RIGHT(maquanly, 5) AS UNSIGNED)), 0) FROM tbldn1 WHERE LEFT(maquanly, 1) = 'I' AND CHAR_LENGTH(maquanly) >= 8"
                    : "SELECT COALESCE(MAX(CAST(RIGHT(maquanly, 5) AS UNSIGNED)), 0) FROM tbldn1 WHERE LEFT(maquanly, 1) IN ('A','B','C') AND CHAR_LENGTH(maquanly) >= 8"
            )->fetchColumn();
            $counter->syncMinValue('MA_QUAN_LY:' . $group, 0, $legacyMax);

            $newCode = $counter->nextEnterpriseCode($prefix);

            $db->prepare(
                'UPDATE tbldn1
                 SET maquanly = :code, tenviettat = :tvt, ngaycapcode = NOW(), ngayindau = :nid
                 WHERE id = :id'
            )->execute([
                ':code' => $newCode,
                ':tvt' => $tenVietTat,
                ':nid' => $ngayInDau,
                ':id' => $id,
            ]);

            AuditLogService::record(
                $request,
                sprintf('Cấp CODE nguyên tử (%s / %s) cho doanh nghiệp #%d: %s', $newCode, $tenVietTat, $id, (string) $dn['don_vi_de_nghi_cnhq_vn']),
                'tbldn1',
                $db
            );

            return ['maquanly' => $newCode, 'action' => 'issued'];
        });

        Response::ok([
            'maquanly' => $result['maquanly'],
            'message' => $result['action'] === 'issued'
                ? "Đã cấp mã CODE {$result['maquanly']} thành công."
                : 'Đã cập nhật ngày in dấu hợp quy thành công.',
        ]);
    }

    public function deleteCode(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID doanh nghiệp không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT id, don_vi_de_nghi_cnhq_vn, maquanly FROM tbldn1 WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $dn = $stmt->fetch();
        if (!$dn) {
            Response::error('NOT_FOUND', 'Không tìm thấy doanh nghiệp.', 404);
        }

        $pdo->prepare('UPDATE tbldn1 SET maquanly = NULL, tenviettat = NULL, ngaycapcode = NULL, ngayindau = NULL WHERE id = :id')
            ->execute([':id' => $id]);

        AuditLogService::record(
            $request,
            sprintf('Xóa CODE (%s) của doanh nghiệp #%d: %s', (string) ($dn['maquanly'] ?? ''), $id, (string) $dn['don_vi_de_nghi_cnhq_vn']),
            'tbldn1',
            $pdo
        );

        Response::ok(['message' => 'Đã xóa mã CODE của doanh nghiệp.']);
    }

    // ===== Cấp 2: Đơn vị báo phí (tbldn2) =====
    public function listBillingUnits(Request $request): void
    {
        $dn1Id = (int) ($request->params['id'] ?? 0);
        $pdo = Database::pdo();
        $stmt = $pdo->prepare(
            'SELECT id, id1, ten_don_vi_bao_phi, ma_so_dn_bao_phi, dia_chi_dkkd_don_vi_bao_phi, email_dvbp
             FROM tbldn2 WHERE id1 = :id1 ORDER BY ten_don_vi_bao_phi ASC'
        );
        $stmt->execute([':id1' => $dn1Id]);
        Response::ok(['items' => $stmt->fetchAll()]);
    }

    public function storeBillingUnit(Request $request): void
    {
        $dn1Id = (int) ($request->params['id'] ?? 0);
        if ($dn1Id <= 0) {
            Response::error('INVALID_ID', 'ID doanh nghiệp đề nghị không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        if (filter_var($request->input('copy_from_dn1', false), FILTER_VALIDATE_BOOLEAN)) {
            $s1 = $pdo->prepare('SELECT don_vi_de_nghi_cnhq_vn, ma_so_dn, dia_chi_dang_ky_kinh_doanh, email_nhan_hoa_don FROM tbldn1 WHERE id = :id LIMIT 1');
            $s1->execute([':id' => $dn1Id]);
            $dn1 = $s1->fetch();
            if (!$dn1) {
                Response::error('NOT_FOUND', 'Không tìm thấy doanh nghiệp đề nghị.', 404);
            }
            $ten = (string) $dn1['don_vi_de_nghi_cnhq_vn'];
            $mst = (string) ($dn1['ma_so_dn'] ?? '');
            $dc = (string) ($dn1['dia_chi_dang_ky_kinh_doanh'] ?? '');
            $email = (string) ($dn1['email_nhan_hoa_don'] ?? '');
        } else {
            $ten = trim((string) $request->input('ten_don_vi_bao_phi', ''));
            $mst = trim((string) $request->input('ma_so_dn_bao_phi', ''));
            $dc = trim((string) $request->input('dia_chi_dkkd_don_vi_bao_phi', ''));
            $email = trim((string) $request->input('email_dvbp', ''));
        }

        if ($ten === '') {
            Response::error('VALIDATION_ERROR', 'Tên đơn vị báo phí là bắt buộc.', 422);
        }

        $ins = $pdo->prepare(
            'INSERT INTO tbldn2 (id1, ten_don_vi_bao_phi, ma_so_dn_bao_phi, dia_chi_dkkd_don_vi_bao_phi, email_dvbp)
             VALUES (:id1, :ten, :mst, :dc, :email)'
        );
        $ins->execute([':id1' => $dn1Id, ':ten' => $ten, ':mst' => $mst, ':dc' => $dc, ':email' => $email]);
        $newId = (int) $pdo->lastInsertId();

        AuditLogService::record($request, sprintf('Thêm đơn vị báo phí #%d cho DN1 #%d: %s', $newId, $dn1Id, $ten), 'tbldn2', $pdo);
        Response::ok(['id' => $newId, 'message' => 'Đã thêm đơn vị báo phí.'], null, 201);
    }

    public function updateBillingUnit(Request $request): void
    {
        $id = (int) ($request->params['dn2Id'] ?? 0);
        $ten = trim((string) $request->input('ten_don_vi_bao_phi', ''));
        if ($id <= 0 || $ten === '') {
            Response::error('VALIDATION_ERROR', 'ID và tên đơn vị báo phí là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare(
            'UPDATE tbldn2 SET ten_don_vi_bao_phi = :ten, ma_so_dn_bao_phi = :mst,
                               dia_chi_dkkd_don_vi_bao_phi = :dc, email_dvbp = :email
             WHERE id = :id'
        )->execute([
            ':ten' => $ten,
            ':mst' => trim((string) $request->input('ma_so_dn_bao_phi', '')),
            ':dc' => trim((string) $request->input('dia_chi_dkkd_don_vi_bao_phi', '')),
            ':email' => trim((string) $request->input('email_dvbp', '')),
            ':id' => $id,
        ]);

        AuditLogService::record($request, sprintf('Cập nhật đơn vị báo phí #%d: %s', $id, $ten), 'tbldn2', $pdo);
        Response::ok(['message' => 'Đã cập nhật đơn vị báo phí.']);
    }

    public function destroyBillingUnit(Request $request): void
    {
        $id = (int) ($request->params['dn2Id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID đơn vị báo phí không hợp lệ.', 422);
        }

        Database::transaction(static function (PDO $db) use ($request, $id): void {
            $db->prepare('DELETE FROM tbldn3 WHERE CAST(id2 AS UNSIGNED) = :id2')->execute([':id2' => $id]);
            $db->prepare('DELETE FROM tbldn2 WHERE id = :id')->execute([':id' => $id]);
            AuditLogService::record($request, sprintf('Xóa đơn vị báo phí #%d', $id), 'tbldn2', $db);
        });

        Response::ok(['message' => 'Đã xóa đơn vị báo phí.']);
    }

    // ===== Cấp 3: Người liên hệ (tbldn3) =====
    public function listContacts(Request $request): void
    {
        $dn2Id = (int) ($request->params['dn2Id'] ?? 0);
        $pdo = Database::pdo();
        $stmt = $pdo->prepare(
            'SELECT id, id2, nguoi_lien_he, so_dien_thoai, email_nlh, cccd
             FROM tbldn3 WHERE CAST(id2 AS UNSIGNED) = :id2 ORDER BY nguoi_lien_he ASC'
        );
        $stmt->execute([':id2' => $dn2Id]);
        Response::ok(['items' => $stmt->fetchAll()]);
    }

    public function storeContact(Request $request): void
    {
        $dn2Id = (int) ($request->params['dn2Id'] ?? 0);
        $name = trim((string) $request->input('nguoi_lien_he', ''));
        if ($dn2Id <= 0 || $name === '') {
            Response::error('VALIDATION_ERROR', 'Tên người liên hệ là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare(
            'INSERT INTO tbldn3 (id2, nguoi_lien_he, so_dien_thoai, email_nlh, cccd)
             VALUES (:id2, :name, :sdt, :email, :cccd)'
        );
        $stmt->execute([
            ':id2' => (string) $dn2Id,
            ':name' => $name,
            ':sdt' => trim((string) $request->input('so_dien_thoai', '')),
            ':email' => trim((string) $request->input('email_nlh', '')),
            ':cccd' => trim((string) $request->input('cccd', '')),
        ]);
        $newId = (int) $pdo->lastInsertId();

        AuditLogService::record($request, sprintf('Thêm người liên hệ #%d (%s) cho ĐVBP #%d', $newId, $name, $dn2Id), 'tbldn3', $pdo);
        Response::ok(['id' => $newId, 'message' => 'Đã thêm người liên hệ.'], null, 201);
    }

    public function updateContact(Request $request): void
    {
        $id = (int) ($request->params['dn3Id'] ?? 0);
        $name = trim((string) $request->input('nguoi_lien_he', ''));
        if ($id <= 0 || $name === '') {
            Response::error('VALIDATION_ERROR', 'ID và tên người liên hệ là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare(
            'UPDATE tbldn3 SET nguoi_lien_he = :name, so_dien_thoai = :sdt, email_nlh = :email, cccd = :cccd WHERE id = :id'
        )->execute([
            ':name' => $name,
            ':sdt' => trim((string) $request->input('so_dien_thoai', '')),
            ':email' => trim((string) $request->input('email_nlh', '')),
            ':cccd' => trim((string) $request->input('cccd', '')),
            ':id' => $id,
        ]);

        AuditLogService::record($request, sprintf('Cập nhật người liên hệ #%d: %s', $id, $name), 'tbldn3', $pdo);
        Response::ok(['message' => 'Đã cập nhật người liên hệ.']);
    }

    public function destroyContact(Request $request): void
    {
        $id = (int) ($request->params['dn3Id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID người liên hệ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('DELETE FROM tbldn3 WHERE id = :id')->execute([':id' => $id]);
        AuditLogService::record($request, sprintf('Xóa người liên hệ #%d', $id), 'tbldn3', $pdo);
        Response::ok(['message' => 'Đã xóa người liên hệ.']);
    }

    /**
     * Admin gán hoặc reset tài khoản đăng nhập Cổng Khách hàng (tbldn1.portal_username / portal_password)
     * và gửi mật khẩu mặc định qua email của khách hàng.
     */
    public function assignPortalAccount(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID doanh nghiệp không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $cChk = $pdo->query("SHOW COLUMNS FROM tbldn1 LIKE 'portal_username'");
        if ($cChk === false || $cChk->fetch() === false) {
            Response::error('MIGRATION_REQUIRED', 'Hệ thống chưa cập nhật CSDL Cổng Khách hàng (09_online_intake_portal.sql). Vui lòng chạy install_schema.php.', 500);
        }

        $stmt = $pdo->prepare('SELECT id, don_vi_de_nghi_cnhq_vn, email_nhan_hoa_don, duyet, portal_username, portal_password, portal_email FROM tbldn1 WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $id]);
        $dn = $stmt->fetch();
        if (!$dn) {
            Response::error('NOT_FOUND', 'Không tìm thấy doanh nghiệp.', 404);
        }
        if ((string) ($dn['duyet'] ?? '') !== 'Đã duyệt') {
            Response::error('UNAPPROVED_ENTERPRISE', 'Chỉ được cấp tài khoản nộp hồ sơ trực tuyến cho doanh nghiệp ở trạng thái Đã duyệt.', 422);
        }

        $username = trim((string) $request->input('portal_username', $dn['portal_username'] ?: ($dn['email_nhan_hoa_don'] ?? '')));
        $portalEmail = trim((string) $request->input('portal_email', $dn['portal_email'] ?: ($dn['email_nhan_hoa_don'] ?? $username)));
        $rawPassword = (string) $request->input('portal_password', '');
        $status = trim((string) $request->input('portal_status', 'Enable'));
        if (!in_array($status, ['Enable', 'Disable'], true)) {
            $status = 'Enable';
        }
        $sendEmail = filter_var($request->input('send_email', true), FILTER_VALIDATE_BOOLEAN);

        if ($username === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập Tên đăng nhập (thường là email của doanh nghiệp).', 422);
        }
        if ($sendEmail && !filter_var($portalEmail, FILTER_VALIDATE_EMAIL)) {
            Response::error('VALIDATION_ERROR', 'Địa chỉ email nhận mật khẩu của khách hàng không hợp lệ.', 422);
        }

        // Kiểm tra trùng portal_username với doanh nghiệp khác
        $dupStmt = $pdo->prepare('SELECT id FROM tbldn1 WHERE LOWER(TRIM(portal_username)) = LOWER(:u) AND id <> :id LIMIT 1');
        $dupStmt->execute([':u' => $username, ':id' => $id]);
        if ($dupStmt->fetchColumn()) {
            Response::error('DUPLICATE_USERNAME', "Tên đăng nhập '{$username}' đã được gán cho doanh nghiệp khác.", 409);
        }

        $hasExistingPassword = trim((string) ($dn['portal_password'] ?? '')) !== '';
        $plainPassToShow = null;
        if ($rawPassword !== '') {
            if (mb_strlen($rawPassword, 'UTF-8') < 6) {
                Response::error('VALIDATION_ERROR', 'Mật khẩu mặc định phải có ít nhất 6 ký tự.', 422);
            }
            $plainPassToShow = $rawPassword;
        } elseif (!$hasExistingPassword) {
            $plainPassToShow = 'Tqc@' . random_int(100000, 999999);
        }

        Database::transaction(function (PDO $db) use ($request, $id, $dn, $username, $portalEmail, $status, $plainPassToShow): void {
            if ($plainPassToShow !== null) {
                $hash = password_hash($plainPassToShow, PASSWORD_DEFAULT);
                $db->prepare(
                    'UPDATE tbldn1
                     SET portal_username = :u,
                         portal_password = :p,
                         portal_email = :e,
                         portal_must_change_password = 1,
                         portal_status = :st,
                         portal_failed_attempts = 0,
                         portal_locked_until = NULL
                     WHERE id = :id'
                )->execute([
                    ':u' => $username,
                    ':p' => $hash,
                    ':e' => $portalEmail !== '' ? $portalEmail : null,
                    ':st' => $status,
                    ':id' => $id,
                ]);
            } else {
                $db->prepare(
                    'UPDATE tbldn1
                     SET portal_username = :u,
                         portal_email = :e,
                         portal_status = :st
                     WHERE id = :id'
                )->execute([
                    ':u' => $username,
                    ':e' => $portalEmail !== '' ? $portalEmail : null,
                    ':st' => $status,
                    ':id' => $id,
                ]);
            }

            AuditLogService::record(
                $request,
                sprintf('Cấp/cập nhật tài khoản Portal (%s) cho DN #%d: %s', $username, $id, (string) $dn['don_vi_de_nghi_cnhq_vn']),
                'tbldn1',
                $db
            );
        });

        $emailResult = ['sent' => false, 'error' => null];
        if ($sendEmail && $plainPassToShow !== null && filter_var($portalEmail, FILTER_VALIDATE_EMAIL)) {
            $portalUrl = '';
            try {
                $portalUrl = trim((string) ($pdo->query("SELECT setting_value FROM cnhq_settings WHERE setting_key = 'portal_public_url' LIMIT 1")->fetchColumn() ?: ''));
            } catch (\Throwable) {
            }
            if ($portalUrl === '') {
                $scheme = (!empty($_SERVER['HTTPS']) && $_SERVER['HTTPS'] !== 'off') ? 'https' : 'http';
                $host = (string) ($_SERVER['HTTP_HOST'] ?? 'localhost');
                $portalUrl = "{$scheme}://{$host}/portal/login";
            }

            $dnNameEsc = htmlspecialchars((string) $dn['don_vi_de_nghi_cnhq_vn'], ENT_QUOTES, 'UTF-8');
            $userEsc = htmlspecialchars($username, ENT_QUOTES, 'UTF-8');
            $passEsc = htmlspecialchars($plainPassToShow, ENT_QUOTES, 'UTF-8');
            $urlEsc = htmlspecialchars($portalUrl, ENT_QUOTES, 'UTF-8');

            $html = "<div style='font-family:Arial,sans-serif;line-height:1.6;color:#1e293b;'>"
                . "<h3 style='color:#0f172a;'>Thông báo cấp tài khoản nộp hồ sơ Chứng nhận Hợp quy trực tuyến</h3>"
                . "<p>Kính gửi Quý doanh nghiệp: <strong>{$dnNameEsc}</strong>,</p>"
                . "<p>Trung tâm Đo lường Chất lượng Viễn thông (TQC) đã khởi tạo / cập nhật tài khoản nộp hồ sơ trực tuyến cho Quý doanh nghiệp với thông tin sau:</p>"
                . "<ul>"
                . "<li><strong>Đường dẫn đăng nhập:</strong> <a href='{$urlEsc}'>{$urlEsc}</a></li>"
                . "<li><strong>Tên đăng nhập:</strong> <code>{$userEsc}</code></li>"
                . "<li><strong>Mật khẩu mặc định:</strong> <code>{$passEsc}</code></li>"
                . "</ul>"
                . "<p style='color:#b91c1c;'><strong>Lưu ý quan trọng:</strong> Quý doanh nghiệp bắt buộc phải <strong>đổi mật khẩu mới</strong> ngay ở lần đăng nhập đầu tiên trước khi nộp hồ sơ.</p>"
                . "<p>Trân trọng,<br/>Trung tâm Đo lường Chất lượng Viễn thông (TQC)</p>"
                . "</div>";

            $emailResult = MailerService::sendFromSettings(
                $pdo,
                $portalEmail,
                '[TQC - CNHQ] Thông tin tài khoản nộp hồ sơ trực tuyến',
                $html
            );
        }

        $msg = 'Đã cập nhật tài khoản Cổng Khách hàng.';
        if ($plainPassToShow !== null) {
            $msg = $emailResult['sent']
                ? "Đã cấp tài khoản và gửi mật khẩu mặc định tới email {$portalEmail}."
                : ('Đã cấp tài khoản và lưu mật khẩu mặc định' . ($emailResult['error'] ? " (chưa gửi được email tự động: {$emailResult['error']})" : '.'));
        }

        Response::ok([
            'portal_username' => $username,
            'portal_email' => $portalEmail,
            'temporary_password' => $plainPassToShow,
            'email_sent' => $emailResult['sent'],
            'email_error' => $emailResult['error'],
            'message' => $msg,
        ]);
    }

    private function detectAreaPrefix(PDO $pdo, string $address): string
    {
        $clean = mb_strtolower(trim($address), 'UTF-8');
        $clean = str_replace(['tp.', 'tp ', 'việt nam'], '', $clean);
        $clean = rtrim(trim($clean), ',.');
        if ($clean === '') {
            return 'INT';
        }
        $parts = explode(',', $clean);
        $tinh = trim(str_replace(['thành phố', 'tỉnh'], '', end($parts)));
        $tinh = rtrim($tinh, '.');

        if ($tinh !== '') {
            $stmt = $pdo->prepare('SELECT makhuvuc FROM tblcode WHERE LOWER(TRIM(tinh)) = :t LIMIT 1');
            $stmt->execute([':t' => $tinh]);
            $code = trim((string) $stmt->fetchColumn());
            if ($code !== '') {
                return strtoupper($code);
            }
        }
        return 'INT';
    }

    private function userCan(Request $request, string $permission): bool
    {
        $roles = $request->user['roles'] ?? [];
        if (in_array('SUPER_ADMIN', $roles, true)) {
            return true;
        }
        return in_array($permission, $request->user['permissions'] ?? [], true);
    }
}
