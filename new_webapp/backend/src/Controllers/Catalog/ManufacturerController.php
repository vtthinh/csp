<?php
declare(strict_types=1);

namespace App\Controllers\Catalog;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;

/**
 * Danh mục Hãng sản xuất (tblhsx1) — kích hoạt đúng quyền catalog.manufacturer.* (quyenhsx).
 */
final class ManufacturerController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $q = trim((string) $request->input('q', ''));
        $duyet = trim((string) $request->input('duyet', ''));

        $where = ['1 = 1'];
        $params = [];
        if ($q !== '') {
            $where[] = '(hang_san_xuat_vn LIKE :q1 OR hang_san_xuat_en LIKE :q2)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
        }
        if ($duyet !== '' && in_array($duyet, ['Đã duyệt', 'Chưa duyệt'], true)) {
            $where[] = 'duyet = :d';
            $params[':d'] = $duyet;
        }

        $stmt = $pdo->prepare(
            'SELECT id, hang_san_xuat_vn, hang_san_xuat_en, duyet
             FROM tblhsx1 WHERE ' . implode(' AND ', $where) . '
             ORDER BY (duyet = \'Chưa duyệt\') DESC, hang_san_xuat_vn ASC'
        );
        $stmt->execute($params);
        Response::ok(['items' => $stmt->fetchAll()]);
    }

    public function store(Request $request): void
    {
        $vn = trim((string) $request->input('hang_san_xuat_vn', ''));
        if ($vn === '') {
            Response::error('VALIDATION_ERROR', 'Tên hãng sản xuất (Tiếng Việt) là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $canApprove = $this->userCan($request, 'catalog.manufacturer.approve');
        $duyet = $canApprove ? 'Đã duyệt' : 'Chưa duyệt';

        $stmt = $pdo->prepare('INSERT INTO tblhsx1 (hang_san_xuat_vn, hang_san_xuat_en, duyet) VALUES (:vn, :en, :d)');
        $stmt->execute([
            ':vn' => $vn,
            ':en' => trim((string) $request->input('hang_san_xuat_en', '')),
            ':d' => $duyet,
        ]);
        $newId = (int) $pdo->lastInsertId();

        AuditLogService::record($request, sprintf('Thêm hãng sản xuất #%d: %s (%s)', $newId, $vn, $duyet), 'tblhsx1', $pdo);
        Response::ok(['id' => $newId, 'duyet' => $duyet, 'message' => 'Đã thêm hãng sản xuất.'], null, 201);
    }

    public function update(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $vn = trim((string) $request->input('hang_san_xuat_vn', ''));
        if ($id <= 0 || $vn === '') {
            Response::error('VALIDATION_ERROR', 'ID và tên hãng sản xuất là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('UPDATE tblhsx1 SET hang_san_xuat_vn = :vn, hang_san_xuat_en = :en WHERE id = :id')
            ->execute([':vn' => $vn, ':en' => trim((string) $request->input('hang_san_xuat_en', '')), ':id' => $id]);

        AuditLogService::record($request, sprintf('Cập nhật hãng sản xuất #%d: %s', $id, $vn), 'tblhsx1', $pdo);
        Response::ok(['message' => 'Đã cập nhật hãng sản xuất.']);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hãng sản xuất không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('DELETE FROM tblhsx1 WHERE id = :id')->execute([':id' => $id]);
        AuditLogService::record($request, sprintf('Xóa hãng sản xuất #%d', $id), 'tblhsx1', $pdo);
        Response::ok(['message' => 'Đã xóa hãng sản xuất.']);
    }

    public function approve(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $status = trim((string) $request->input('duyet', 'Đã duyệt'));
        if ($id <= 0 || !in_array($status, ['Đã duyệt', 'Chưa duyệt'], true)) {
            Response::error('VALIDATION_ERROR', 'Trạng thái duyệt không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('UPDATE tblhsx1 SET duyet = :d WHERE id = :id')->execute([':d' => $status, ':id' => $id]);
        AuditLogService::record($request, sprintf('Duyệt hãng sản xuất #%d -> %s', $id, $status), 'tblhsx1', $pdo);
        Response::ok(['duyet' => $status, 'message' => "Đã cập nhật trạng thái: {$status}."]);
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
