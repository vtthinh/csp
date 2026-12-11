<?php
declare(strict_types=1);

namespace App\Controllers\Catalog;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;

/**
 * Danh mục Chứng chỉ ISO / Nhà máy sản xuất (tblchungchi + tblloaicc).
 * Tính sẵn số ngày còn lại để cảnh báo sắp hết hạn (<50 ngày) và đã hết hạn (<=0 ngày).
 */
final class IsoController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $q = trim((string) $request->input('q', ''));
        $duyet = trim((string) $request->input('duyet', ''));
        $expiry = trim((string) $request->input('expiry', '')); // expired | expiring_soon | valid

        $where = ['1 = 1'];
        $params = [];

        if ($q !== '') {
            $where[] = '(so_gcn_iso_pt1 LIKE :q1 OR nha_may_san_xuat LIKE :q2 OR dia_chi_noi_san_xuat LIKE :q3 OR to_chuc_cap_iso_pt1 LIKE :q4)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
            $params[':q3'] = $like;
            $params[':q4'] = $like;
        }
        if ($duyet !== '' && in_array($duyet, ['Đã duyệt', 'Chưa duyệt'], true)) {
            $where[] = 'duyet = :d';
            $params[':d'] = $duyet;
        }
        if ($expiry === 'expired') {
            $where[] = 'ngay_het_han_iso_pt1 IS NOT NULL AND DATEDIFF(ngay_het_han_iso_pt1, CURDATE()) <= 0';
        } elseif ($expiry === 'expiring_soon') {
            $where[] = 'ngay_het_han_iso_pt1 IS NOT NULL AND DATEDIFF(ngay_het_han_iso_pt1, CURDATE()) BETWEEN 1 AND 49';
        } elseif ($expiry === 'valid') {
            $where[] = 'ngay_het_han_iso_pt1 IS NOT NULL AND DATEDIFF(ngay_het_han_iso_pt1, CURDATE()) >= 50';
        }

        $sql = 'SELECT id, so_gcn_iso_pt1, ngay_cap_iso_pt1, ngay_het_han_iso_pt1,
                       DATEDIFF(ngay_het_han_iso_pt1, CURDATE()) AS so_ngay_con_lai,
                       to_chuc_cap_iso_pt1, nha_may_san_xuat, dia_chi_noi_san_xuat, loai_chung_chi, duyet
                FROM tblchungchi
                WHERE ' . implode(' AND ', $where) . '
                ORDER BY (duyet = \'Chưa duyệt\') DESC, so_gcn_iso_pt1 ASC';

        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $items = $stmt->fetchAll();

        foreach ($items as &$item) {
            $days = $item['so_ngay_con_lai'] !== null ? (int) $item['so_ngay_con_lai'] : null;
            $item['so_ngay_con_lai'] = $days;
            if ($days === null) {
                $item['expiry_status'] = 'unknown';
            } elseif ($days <= 0) {
                $item['expiry_status'] = 'expired';
            } elseif ($days < 50) {
                $item['expiry_status'] = 'expiring_soon';
            } else {
                $item['expiry_status'] = 'valid';
            }
        }
        unset($item);

        $types = $pdo->query('SELECT loai_chung_chi FROM tblloaicc ORDER BY id ASC')->fetchAll(\PDO::FETCH_COLUMN);

        Response::ok([
            'items' => $items,
            'cert_types' => $types,
        ]);
    }

    public function store(Request $request): void
    {
        $soIso = trim((string) $request->input('so_gcn_iso_pt1', ''));
        $nhaMay = trim((string) $request->input('nha_may_san_xuat', ''));
        if ($soIso === '' || $nhaMay === '') {
            Response::error('VALIDATION_ERROR', 'Số GCN chứng chỉ ISO và Nhà máy sản xuất là bắt buộc.', 422);
        }

        $ngayCap = $this->validateNullableDate($request->input('ngay_cap_iso_pt1'));
        $ngayHh = $this->validateNullableDate($request->input('ngay_het_han_iso_pt1'));
        $canApprove = $this->userCan($request, 'catalog.iso.approve');
        $duyet = $canApprove ? 'Đã duyệt' : 'Chưa duyệt';

        $pdo = Database::pdo();
        $stmt = $pdo->prepare(
            'INSERT INTO tblchungchi (
                so_gcn_iso_pt1, ngay_cap_iso_pt1, ngay_het_han_iso_pt1,
                to_chuc_cap_iso_pt1, nha_may_san_xuat, dia_chi_noi_san_xuat, loai_chung_chi, duyet
             ) VALUES (:so, :nc, :nhh, :tc, :nm, :dc, :loai, :duyet)'
        );
        $stmt->execute([
            ':so' => $soIso,
            ':nc' => $ngayCap,
            ':nhh' => $ngayHh,
            ':tc' => trim((string) $request->input('to_chuc_cap_iso_pt1', '')),
            ':nm' => $nhaMay,
            ':dc' => trim((string) $request->input('dia_chi_noi_san_xuat', '')),
            ':loai' => trim((string) $request->input('loai_chung_chi', '')),
            ':duyet' => $duyet,
        ]);
        $newId = (int) $pdo->lastInsertId();

        AuditLogService::record($request, sprintf('Thêm chứng chỉ ISO #%d: %s (%s)', $newId, $soIso, $duyet), 'tblchungchi', $pdo);
        Response::ok(['id' => $newId, 'duyet' => $duyet, 'message' => 'Đã thêm chứng chỉ ISO.'], null, 201);
    }

    public function update(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $soIso = trim((string) $request->input('so_gcn_iso_pt1', ''));
        $nhaMay = trim((string) $request->input('nha_may_san_xuat', ''));
        if ($id <= 0 || $soIso === '' || $nhaMay === '') {
            Response::error('VALIDATION_ERROR', 'ID, Số GCN ISO và Nhà máy sản xuất là bắt buộc.', 422);
        }

        $ngayCap = $this->validateNullableDate($request->input('ngay_cap_iso_pt1'));
        $ngayHh = $this->validateNullableDate($request->input('ngay_het_han_iso_pt1'));

        $pdo = Database::pdo();
        $pdo->prepare(
            'UPDATE tblchungchi SET
                so_gcn_iso_pt1 = :so,
                ngay_cap_iso_pt1 = :nc,
                ngay_het_han_iso_pt1 = :nhh,
                to_chuc_cap_iso_pt1 = :tc,
                nha_may_san_xuat = :nm,
                dia_chi_noi_san_xuat = :dc,
                loai_chung_chi = :loai
             WHERE id = :id'
        )->execute([
            ':so' => $soIso,
            ':nc' => $ngayCap,
            ':nhh' => $ngayHh,
            ':tc' => trim((string) $request->input('to_chuc_cap_iso_pt1', '')),
            ':nm' => $nhaMay,
            ':dc' => trim((string) $request->input('dia_chi_noi_san_xuat', '')),
            ':loai' => trim((string) $request->input('loai_chung_chi', '')),
            ':id' => $id,
        ]);

        AuditLogService::record($request, sprintf('Cập nhật chứng chỉ ISO #%d: %s', $id, $soIso), 'tblchungchi', $pdo);
        Response::ok(['message' => 'Đã cập nhật chứng chỉ ISO.']);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID chứng chỉ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('DELETE FROM tblchungchi WHERE id = :id')->execute([':id' => $id]);
        AuditLogService::record($request, sprintf('Xóa chứng chỉ ISO #%d', $id), 'tblchungchi', $pdo);
        Response::ok(['message' => 'Đã xóa chứng chỉ ISO.']);
    }

    public function approve(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $status = trim((string) $request->input('duyet', 'Đã duyệt'));
        if ($id <= 0 || !in_array($status, ['Đã duyệt', 'Chưa duyệt'], true)) {
            Response::error('VALIDATION_ERROR', 'Trạng thái duyệt không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('UPDATE tblchungchi SET duyet = :d WHERE id = :id')->execute([':d' => $status, ':id' => $id]);
        AuditLogService::record($request, sprintf('Duyệt chứng chỉ ISO #%d -> %s', $id, $status), 'tblchungchi', $pdo);
        Response::ok(['duyet' => $status, 'message' => "Đã cập nhật trạng thái: {$status}."]);
    }

    private function validateNullableDate(mixed $val): ?string
    {
        $s = trim((string) ($val ?? ''));
        if ($s === '') {
            return null;
        }
        $dt = \DateTimeImmutable::createFromFormat('!Y-m-d', $s);
        if (!($dt instanceof \DateTimeImmutable) || $dt->format('Y-m-d') !== $s) {
            Response::error('VALIDATION_ERROR', 'Định dạng ngày phải là YYYY-MM-DD.', 422);
        }
        return $s;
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
