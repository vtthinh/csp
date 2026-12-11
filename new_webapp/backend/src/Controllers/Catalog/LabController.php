<?php
declare(strict_types=1);

namespace App\Controllers\Catalog;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;

/**
 * Danh mục Đơn vị đo kiểm (tbldvdk) — kích hoạt đúng quyền catalog.lab.* (quyendvdk)
 * và hỗ trợ đầy đủ tất cả các cột (qdcd, thoihan, nguoi_lien_he, dien_thoai, email, dia_chi, duyet).
 */
final class LabController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $q = trim((string) $request->input('q', ''));
        $duyet = trim((string) $request->input('duyet', ''));

        $where = ['1 = 1'];
        $params = [];
        if ($q !== '') {
            $where[] = '(ten_don_vi_do_kiem_vn LIKE :q1 OR ten_don_vi_do_kiem_en LIKE :q2 OR qdcd LIKE :q3 OR email LIKE :q4)';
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

        $stmt = $pdo->prepare(
            'SELECT id, ten_don_vi_do_kiem_vn, ten_don_vi_do_kiem_en, dia_chi,
                    qdcd, thoihan, nguoi_lien_he, dien_thoai, email, duyet
             FROM tbldvdk WHERE ' . implode(' AND ', $where) . '
             ORDER BY (duyet = \'Chưa duyệt\') DESC, ten_don_vi_do_kiem_vn ASC'
        );
        $stmt->execute($params);
        Response::ok(['items' => $stmt->fetchAll()]);
    }

    public function store(Request $request): void
    {
        $vn = trim((string) $request->input('ten_don_vi_do_kiem_vn', ''));
        if ($vn === '') {
            Response::error('VALIDATION_ERROR', 'Tên đơn vị đo kiểm (Tiếng Việt) là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $canApprove = $this->userCan($request, 'catalog.lab.approve');
        $duyet = $canApprove ? 'Đã duyệt' : 'Chưa duyệt';

        $stmt = $pdo->prepare(
            'INSERT INTO tbldvdk (
                ten_don_vi_do_kiem_vn, ten_don_vi_do_kiem_en, dia_chi,
                qdcd, thoihan, nguoi_lien_he, dien_thoai, email, duyet
             ) VALUES (:vn, :en, :dc, :qdcd, :th, :nlh, :dt, :email, :d)'
        );
        $stmt->execute([
            ':vn' => $vn,
            ':en' => trim((string) $request->input('ten_don_vi_do_kiem_en', '')),
            ':dc' => trim((string) $request->input('dia_chi', '')),
            ':qdcd' => trim((string) $request->input('qdcd', '')),
            ':th' => trim((string) $request->input('thoihan', '')),
            ':nlh' => trim((string) $request->input('nguoi_lien_he', '')),
            ':dt' => trim((string) $request->input('dien_thoai', '')),
            ':email' => trim((string) $request->input('email', '')),
            ':d' => $duyet,
        ]);
        $newId = (int) $pdo->lastInsertId();

        AuditLogService::record($request, sprintf('Thêm đơn vị đo kiểm #%d: %s (%s)', $newId, $vn, $duyet), 'tbldvdk', $pdo);
        Response::ok(['id' => $newId, 'duyet' => $duyet, 'message' => 'Đã thêm đơn vị đo kiểm.'], null, 201);
    }

    public function update(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $vn = trim((string) $request->input('ten_don_vi_do_kiem_vn', ''));
        if ($id <= 0 || $vn === '') {
            Response::error('VALIDATION_ERROR', 'ID và tên đơn vị đo kiểm là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare(
            'UPDATE tbldvdk SET
                ten_don_vi_do_kiem_vn = :vn,
                ten_don_vi_do_kiem_en = :en,
                dia_chi = :dc,
                qdcd = :qdcd,
                thoihan = :th,
                nguoi_lien_he = :nlh,
                dien_thoai = :dt,
                email = :email
             WHERE id = :id'
        )->execute([
            ':vn' => $vn,
            ':en' => trim((string) $request->input('ten_don_vi_do_kiem_en', '')),
            ':dc' => trim((string) $request->input('dia_chi', '')),
            ':qdcd' => trim((string) $request->input('qdcd', '')),
            ':th' => trim((string) $request->input('thoihan', '')),
            ':nlh' => trim((string) $request->input('nguoi_lien_he', '')),
            ':dt' => trim((string) $request->input('dien_thoai', '')),
            ':email' => trim((string) $request->input('email', '')),
            ':id' => $id,
        ]);

        AuditLogService::record($request, sprintf('Cập nhật đơn vị đo kiểm #%d: %s', $id, $vn), 'tbldvdk', $pdo);
        Response::ok(['message' => 'Đã cập nhật đơn vị đo kiểm.']);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID đơn vị đo kiểm không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('DELETE FROM tbldvdk WHERE id = :id')->execute([':id' => $id]);
        AuditLogService::record($request, sprintf('Xóa đơn vị đo kiểm #%d', $id), 'tbldvdk', $pdo);
        Response::ok(['message' => 'Đã xóa đơn vị đo kiểm.']);
    }

    public function approve(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $status = trim((string) $request->input('duyet', 'Đã duyệt'));
        if ($id <= 0 || !in_array($status, ['Đã duyệt', 'Chưa duyệt'], true)) {
            Response::error('VALIDATION_ERROR', 'Trạng thái duyệt không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('UPDATE tbldvdk SET duyet = :d WHERE id = :id')->execute([':d' => $status, ':id' => $id]);
        AuditLogService::record($request, sprintf('Duyệt đơn vị đo kiểm #%d -> %s', $id, $status), 'tbldvdk', $pdo);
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
