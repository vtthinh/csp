<?php
declare(strict_types=1);

namespace App\Controllers\Catalog;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;

/**
 * Danh mục Tên sản phẩm (tbltensp) & Nhóm sản phẩm (tblnhomsp).
 */
final class ProductCatalogController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $q = trim((string) $request->input('q', ''));
        $duyet = trim((string) $request->input('duyet', ''));

        $where = ['1 = 1'];
        $params = [];
        if ($q !== '') {
            $where[] = '(ten_san_pham_vn LIKE :q1 OR ten_san_pham_en LIKE :q2 OR qcvn LIKE :q3)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
            $params[':q3'] = $like;
        }
        if ($duyet !== '' && in_array($duyet, ['Đã duyệt', 'Chưa duyệt'], true)) {
            $where[] = 'duyet = :d';
            $params[':d'] = $duyet;
        }

        $stmt = $pdo->prepare(
            'SELECT id, ten_san_pham_vn, ten_san_pham_en, ma_s, qcvn, duyet
             FROM tbltensp WHERE ' . implode(' AND ', $where) . '
             ORDER BY (duyet = \'Chưa duyệt\') DESC, ten_san_pham_vn ASC'
        );
        $stmt->execute($params);

        $qcvnList = $pdo->query('SELECT qcvn FROM tblqcvn ORDER BY qcvn ASC')->fetchAll(\PDO::FETCH_COLUMN);
        $groups = $pdo->query('SELECT id, nhom_sp, ten_sp, ma_nhom, ma_sp, ghi_chu FROM tblnhomsp ORDER BY ma_nhom ASC, ma_sp ASC')->fetchAll();

        Response::ok([
            'items' => $stmt->fetchAll(),
            'qcvn_options' => $qcvnList,
            'groups' => $groups,
        ]);
    }

    public function store(Request $request): void
    {
        $vn = trim((string) $request->input('ten_san_pham_vn', ''));
        if ($vn === '') {
            Response::error('VALIDATION_ERROR', 'Tên sản phẩm (Tiếng Việt) là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $chk = $pdo->prepare('SELECT id FROM tbltensp WHERE LOWER(TRIM(ten_san_pham_vn)) = LOWER(:vn) LIMIT 1');
        $chk->execute([':vn' => $vn]);
        if ($chk->fetchColumn()) {
            Response::error('DUPLICATE_PRODUCT', 'Tên sản phẩm này đã tồn tại trong danh mục.', 409);
        }

        $canApprove = $this->userCan($request, 'catalog.product.approve');
        $duyet = $canApprove ? trim((string) $request->input('duyet', 'Đã duyệt')) : 'Chưa duyệt';
        if (!in_array($duyet, ['Đã duyệt', 'Chưa duyệt'], true)) {
            $duyet = 'Chưa duyệt';
        }

        $qcvn = $this->normalizeQcvnInput($request->input('qcvn', ''));

        $stmt = $pdo->prepare(
            'INSERT INTO tbltensp (ten_san_pham_vn, ten_san_pham_en, ma_s, qcvn, duyet)
             VALUES (:vn, :en, :ma_s, :qcvn, :duyet)'
        );
        $stmt->execute([
            ':vn' => $vn,
            ':en' => trim((string) $request->input('ten_san_pham_en', '')),
            ':ma_s' => strtoupper(trim((string) $request->input('ma_s', 'A'))) ?: 'A',
            ':qcvn' => $qcvn,
            ':duyet' => $duyet,
        ]);

        $newId = (int) $pdo->lastInsertId();
        AuditLogService::record($request, sprintf('Thêm tên sản phẩm #%d: %s (%s)', $newId, $vn, $duyet), 'tbltensp', $pdo);

        Response::ok(['id' => $newId, 'duyet' => $duyet, 'message' => 'Đã thêm tên sản phẩm thành công.'], null, 201);
    }

    public function update(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $vn = trim((string) $request->input('ten_san_pham_vn', ''));
        if ($id <= 0 || $vn === '') {
            Response::error('VALIDATION_ERROR', 'ID và Tên sản phẩm (Tiếng Việt) là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $chk = $pdo->prepare('SELECT id FROM tbltensp WHERE LOWER(TRIM(ten_san_pham_vn)) = LOWER(:vn) AND id <> :id LIMIT 1');
        $chk->execute([':vn' => $vn, ':id' => $id]);
        if ($chk->fetchColumn()) {
            Response::error('DUPLICATE_PRODUCT', 'Tên sản phẩm này bị trùng với bản ghi khác.', 409);
        }

        $qcvn = $this->normalizeQcvnInput($request->input('qcvn', ''));

        $pdo->prepare(
            'UPDATE tbltensp SET ten_san_pham_vn = :vn, ten_san_pham_en = :en, ma_s = :ma_s, qcvn = :qcvn WHERE id = :id'
        )->execute([
            ':vn' => $vn,
            ':en' => trim((string) $request->input('ten_san_pham_en', '')),
            ':ma_s' => strtoupper(trim((string) $request->input('ma_s', 'A'))) ?: 'A',
            ':qcvn' => $qcvn,
            ':id' => $id,
        ]);

        AuditLogService::record($request, sprintf('Cập nhật tên sản phẩm #%d: %s', $id, $vn), 'tbltensp', $pdo);
        Response::ok(['message' => 'Đã cập nhật tên sản phẩm.']);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID sản phẩm không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('DELETE FROM tbltensp WHERE id = :id')->execute([':id' => $id]);
        AuditLogService::record($request, sprintf('Xóa tên sản phẩm #%d', $id), 'tbltensp', $pdo);
        Response::ok(['message' => 'Đã xóa tên sản phẩm.']);
    }

    public function approve(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $status = trim((string) $request->input('duyet', 'Đã duyệt'));
        if ($id <= 0 || !in_array($status, ['Đã duyệt', 'Chưa duyệt'], true)) {
            Response::error('VALIDATION_ERROR', 'Trạng thái duyệt không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('UPDATE tbltensp SET duyet = :d WHERE id = :id')->execute([':d' => $status, ':id' => $id]);
        AuditLogService::record($request, sprintf('Duyệt tên sản phẩm #%d -> %s', $id, $status), 'tbltensp', $pdo);
        Response::ok(['duyet' => $status, 'message' => "Đã cập nhật trạng thái: {$status}."]);
    }

    // ===== Quản lý Nhóm sản phẩm (tblnhomsp) =====
    public function storeGroup(Request $request): void
    {
        $nhomSp = trim((string) $request->input('nhom_sp', ''));
        $tenSp = trim((string) $request->input('ten_sp', ''));
        $maNhom = trim((string) $request->input('ma_nhom', ''));
        $maSp = trim((string) $request->input('ma_sp', ''));
        if ($nhomSp === '' || $tenSp === '' || $maNhom === '' || $maSp === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập đầy đủ Nhóm SP, Tên SP, Mã nhóm và Mã SP.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare(
            'INSERT INTO tblnhomsp (nhom_sp, ten_sp, ma_nhom, ma_sp, ghi_chu) VALUES (:n, :t, :mn, :ms, :g)'
        );
        $stmt->execute([
            ':n' => $nhomSp,
            ':t' => $tenSp,
            ':mn' => $maNhom,
            ':ms' => $maSp,
            ':g' => trim((string) $request->input('ghi_chu', '')),
        ]);
        $newId = (int) $pdo->lastInsertId();
        AuditLogService::record($request, sprintf('Thêm nhóm sản phẩm #%d: %s (%s%s)', $newId, $tenSp, $maNhom, $maSp), 'tblnhomsp', $pdo);
        Response::ok(['id' => $newId, 'message' => 'Đã thêm nhóm sản phẩm.'], null, 201);
    }

    public function updateGroup(Request $request): void
    {
        $id = (int) ($request->params['groupId'] ?? 0);
        $nhomSp = trim((string) $request->input('nhom_sp', ''));
        $tenSp = trim((string) $request->input('ten_sp', ''));
        $maNhom = trim((string) $request->input('ma_nhom', ''));
        $maSp = trim((string) $request->input('ma_sp', ''));
        if ($id <= 0 || $nhomSp === '' || $tenSp === '' || $maNhom === '' || $maSp === '') {
            Response::error('VALIDATION_ERROR', 'Dữ liệu nhóm sản phẩm không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare(
            'UPDATE tblnhomsp SET nhom_sp = :n, ten_sp = :t, ma_nhom = :mn, ma_sp = :ms, ghi_chu = :g WHERE id = :id'
        )->execute([
            ':n' => $nhomSp,
            ':t' => $tenSp,
            ':mn' => $maNhom,
            ':ms' => $maSp,
            ':g' => trim((string) $request->input('ghi_chu', '')),
            ':id' => $id,
        ]);
        AuditLogService::record($request, sprintf('Cập nhật nhóm sản phẩm #%d', $id), 'tblnhomsp', $pdo);
        Response::ok(['message' => 'Đã cập nhật nhóm sản phẩm.']);
    }

    public function destroyGroup(Request $request): void
    {
        $id = (int) ($request->params['groupId'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID nhóm sản phẩm không hợp lệ.', 422);
        }
        $pdo = Database::pdo();
        $pdo->prepare('DELETE FROM tblnhomsp WHERE id = :id')->execute([':id' => $id]);
        AuditLogService::record($request, sprintf('Xóa nhóm sản phẩm #%d', $id), 'tblnhomsp', $pdo);
        Response::ok(['message' => 'Đã xóa nhóm sản phẩm.']);
    }

    private function normalizeQcvnInput(mixed $val): string
    {
        if (is_array($val)) {
            $clean = array_values(array_filter(array_map(static fn ($x): string => trim((string) $x), $val)));
            return implode(', ', $clean);
        }
        return trim((string) $val);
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
