<?php
declare(strict_types=1);

namespace App\Controllers\Catalog;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;

/**
 * Danh mục Quy chuẩn kỹ thuật (tblqcvn) — gắn đúng quyền catalog.qcvn.* (quyenqc).
 */
final class QcvnController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $q = trim((string) $request->input('q', ''));

        if ($q !== '') {
            $stmt = $pdo->prepare(
                'SELECT id, qcvn, dongia, dongia2, ghichu, ghichu36
                 FROM tblqcvn
                 WHERE qcvn LIKE :q1 OR ghichu LIKE :q2 OR ghichu36 LIKE :q3
                 ORDER BY qcvn ASC'
            );
            $like = '%' . $q . '%';
            $stmt->execute([':q1' => $like, ':q2' => $like, ':q3' => $like]);
            $rows = $stmt->fetchAll();
        } else {
            $rows = $pdo->query('SELECT id, qcvn, dongia, dongia2, ghichu, ghichu36 FROM tblqcvn ORDER BY qcvn ASC')->fetchAll();
        }

        Response::ok(['items' => $rows]);
    }

    public function store(Request $request): void
    {
        $qcvn = trim((string) $request->input('qcvn', ''));
        $dongia = $request->input('dongia', 0);
        $dongia2 = $request->input('dongia2');

        if ($qcvn === '' || !is_numeric($dongia) || (float) $dongia < 0) {
            Response::error('VALIDATION_ERROR', 'Mã QCVN và Đơn giá hợp lệ là bắt buộc.', 422);
        }

        $pdo = Database::pdo();
        $chk = $pdo->prepare('SELECT id FROM tblqcvn WHERE LOWER(TRIM(qcvn)) = LOWER(:q) LIMIT 1');
        $chk->execute([':q' => $qcvn]);
        if ($chk->fetchColumn()) {
            Response::error('DUPLICATE_QCVN', 'Quy chuẩn kỹ thuật này đã tồn tại.', 409);
        }

        $stmt = $pdo->prepare(
            'INSERT INTO tblqcvn (qcvn, dongia, dongia2, ghichu, ghichu36) VALUES (:q, :d1, :d2, :g1, :g2)'
        );
        $stmt->execute([
            ':q' => $qcvn,
            ':d1' => round((float) $dongia, 2),
            ':d2' => ($dongia2 !== null && $dongia2 !== '' && is_numeric($dongia2)) ? round((float) $dongia2, 2) : null,
            ':g1' => trim((string) $request->input('ghichu', '')),
            ':g2' => trim((string) $request->input('ghichu36', '')),
        ]);
        $newId = (int) $pdo->lastInsertId();

        AuditLogService::record($request, sprintf('Thêm QCVN #%d: %s', $newId, $qcvn), 'tblqcvn', $pdo);
        Response::ok(['id' => $newId, 'message' => 'Đã thêm quy chuẩn kỹ thuật.'], null, 201);
    }

    public function update(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $qcvn = trim((string) $request->input('qcvn', ''));
        $dongia = $request->input('dongia', 0);
        $dongia2 = $request->input('dongia2');

        if ($id <= 0 || $qcvn === '' || !is_numeric($dongia) || (float) $dongia < 0) {
            Response::error('VALIDATION_ERROR', 'Dữ liệu QCVN hoặc đơn giá không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $chk = $pdo->prepare('SELECT id FROM tblqcvn WHERE LOWER(TRIM(qcvn)) = LOWER(:q) AND id <> :id LIMIT 1');
        $chk->execute([':q' => $qcvn, ':id' => $id]);
        if ($chk->fetchColumn()) {
            Response::error('DUPLICATE_QCVN', 'Mã QCVN bị trùng với bản ghi khác.', 409);
        }

        $pdo->prepare(
            'UPDATE tblqcvn SET qcvn = :q, dongia = :d1, dongia2 = :d2, ghichu = :g1, ghichu36 = :g2 WHERE id = :id'
        )->execute([
            ':q' => $qcvn,
            ':d1' => round((float) $dongia, 2),
            ':d2' => ($dongia2 !== null && $dongia2 !== '' && is_numeric($dongia2)) ? round((float) $dongia2, 2) : null,
            ':g1' => trim((string) $request->input('ghichu', '')),
            ':g2' => trim((string) $request->input('ghichu36', '')),
            ':id' => $id,
        ]);

        AuditLogService::record($request, sprintf('Cập nhật QCVN #%d: %s', $id, $qcvn), 'tblqcvn', $pdo);
        Response::ok(['message' => 'Đã cập nhật quy chuẩn kỹ thuật.']);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID QCVN không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $pdo->prepare('DELETE FROM tblqcvn WHERE id = :id')->execute([':id' => $id]);
        AuditLogService::record($request, sprintf('Xóa QCVN #%d', $id), 'tblqcvn', $pdo);
        Response::ok(['message' => 'Đã xóa quy chuẩn kỹ thuật.']);
    }
}
