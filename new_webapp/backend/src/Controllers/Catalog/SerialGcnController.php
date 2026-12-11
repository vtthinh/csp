<?php
declare(strict_types=1);

namespace App\Controllers\Catalog;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;
use PDO;

/**
 * Quản lý Kho Serial phôi GCN (cnhq_serial_blanks) & Gán phôi nguyên tử cho cnhq_certificates.
 * - Gán phôi nguyên tử bằng Transaction + UPDATE ... WHERE da_su_dung = 0 (chống Race Condition).
 * - Loại bỏ nút xóa toàn bộ kho phôi chưa dùng (chỉ cho xóa từng dòng hoặc danh sách ID được chọn).
 */
final class SerialGcnController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $status = trim((string) $request->input('status', 'unused')); // unused | used | all
        $q = trim((string) $request->input('q', ''));
        $page = max(1, (int) $request->input('page', 1));
        $perPage = max(10, min(100, (int) $request->input('per_page', 30)));
        $offset = ($page - 1) * $perPage;

        $where = ['1 = 1'];
        $params = [];

        if ($status === 'unused') {
            $where[] = 's.da_su_dung = 0';
        } elseif ($status === 'used') {
            $where[] = 's.da_su_dung = 1';
        }
        if ($q !== '') {
            $where[] = '(s.so_serial_phoi_gcn LIKE :q1 OR c.so_gcn LIKE :q2)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
        }

        $whereSql = implode(' AND ', $where);

        $countStmt = $pdo->prepare(
            "SELECT COUNT(*) FROM cnhq_serial_blanks s
             LEFT JOIN cnhq_certificates c ON c.so_serial_phoi_gcn = s.so_serial_phoi_gcn
             WHERE {$whereSql}"
        );
        $countStmt->execute($params);
        $total = (int) $countStmt->fetchColumn();

        $stmt = $pdo->prepare(
            "SELECT s.id, s.so_serial_phoi_gcn, s.da_su_dung, s.created, s.updated,
                    c.so_gcn AS assigned_so_gcn, c.ngay_cap_gcn AS assigned_ngay_cap
             FROM cnhq_serial_blanks s
             LEFT JOIN cnhq_certificates c ON c.so_serial_phoi_gcn = s.so_serial_phoi_gcn
             WHERE {$whereSql}
             ORDER BY s.da_su_dung ASC, s.so_serial_phoi_gcn ASC
             LIMIT :lim OFFSET :off"
        );
        foreach ($params as $k => $v) {
            $stmt->bindValue($k, $v);
        }
        $stmt->bindValue(':lim', $perPage, PDO::PARAM_INT);
        $stmt->bindValue(':off', $offset, PDO::PARAM_INT);
        $stmt->execute();
        $items = $stmt->fetchAll();

        foreach ($items as &$it) {
            $it['id'] = (int) $it['id'];
            $it['da_su_dung'] = (bool) $it['da_su_dung'];
        }
        unset($it);

        // Số bắt đầu gợi ý tiếp theo
        $maxNum = (int) $pdo->query(
            'SELECT COALESCE(MAX(CAST(RIGHT(so_serial_phoi_gcn, 7) AS UNSIGNED)), 0) FROM cnhq_serial_blanks'
        )->fetchColumn();

        // Danh sách GCN chính thức chưa được gán phôi (từ bảng chuẩn hóa cnhq_certificates)
        $unassignedGcns = $pdo->query(
            "SELECT c.id AS certificate_id, c.so_gcn, c.ngay_cap_gcn, d.so_ho_so, p.ky_hieu
             FROM cnhq_certificates c
             INNER JOIN cnhq_products p ON p.id = c.product_id
             INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
             WHERE c.is_temp_gcn = 0
               AND c.ngay_cap_gcn IS NOT NULL
               AND (c.so_serial_phoi_gcn IS NULL OR c.so_serial_phoi_gcn = '')
             ORDER BY c.ngay_cap_gcn DESC, c.so_gcn ASC
             LIMIT 300"
        )->fetchAll();

        Response::ok([
            'items' => $items,
            'next_start_number' => $maxNum + 1,
            'unassigned_gcns' => $unassignedGcns,
        ], [
            'page' => $page,
            'per_page' => $perPage,
            'total' => $total,
        ]);
    }

    public function generate(Request $request): void
    {
        $prefix = strtoupper(trim((string) $request->input('prefix', '')));
        $start = (int) $request->input('start_number', 0);
        $qty = (int) $request->input('quantity', 0);

        if ($start <= 0 || $qty <= 0 || $qty > 5000) {
            Response::error('VALIDATION_ERROR', 'Số bắt đầu phải > 0 và số lượng phải từ 1 đến 5.000 phôi mỗi lần tạo.', 422);
        }
        if (strlen($prefix) > 20) {
            Response::error('VALIDATION_ERROR', 'Tiền tố tối đa 20 ký tự.', 422);
        }

        $createdCount = Database::transaction(static function (PDO $db) use ($request, $prefix, $start, $qty): int {
            $ins = $db->prepare('INSERT IGNORE INTO cnhq_serial_blanks (so_serial_phoi_gcn, da_su_dung) VALUES (:code, 0)');
            $count = 0;
            for ($i = 0; $i < $qty; $i++) {
                $code = $prefix . str_pad((string) ($start + $i), 7, '0', STR_PAD_LEFT);
                $ins->execute([':code' => $code]);
                $count += $ins->rowCount();
            }

            $first = $prefix . str_pad((string) $start, 7, '0', STR_PAD_LEFT);
            $last = $prefix . str_pad((string) ($start + $qty - 1), 7, '0', STR_PAD_LEFT);
            AuditLogService::record($request, sprintf('Tạo mới %d/%d serial phôi GCN (%s -> %s)', $count, $qty, $first, $last), 'cnhq_serial_blanks', $db);
            return $count;
        });

        Response::ok([
            'created' => $createdCount,
            'message' => sprintf('Đã tạo thành công %d serial phôi GCN mới (bỏ qua %d số đã tồn tại).', $createdCount, $qty - $createdCount),
        ], null, 201);
    }

    public function assign(Request $request): void
    {
        $serialId = (int) $request->input('serial_id', 0);
        $certificateId = (int) $request->input('certificate_id', 0);

        if ($serialId <= 0 || $certificateId <= 0) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn cả Serial phôi chưa dùng và Số GCN cần gán.', 422);
        }

        $assigned = Database::transaction(static function (PDO $db) use ($request, $serialId, $certificateId): array {
            // 1. Khóa dòng serial chưa sử dụng (chống Race Condition 2 người gán cùng 1 phôi)
            $selSerial = $db->prepare('SELECT id, so_serial_phoi_gcn, da_su_dung FROM cnhq_serial_blanks WHERE id = :id FOR UPDATE');
            $selSerial->execute([':id' => $serialId]);
            $serial = $selSerial->fetch();

            if (!$serial) {
                Response::error('NOT_FOUND', 'Không tìm thấy serial phôi GCN.', 404);
            }
            if ((int) $serial['da_su_dung'] !== 0) {
                Response::error('SERIAL_ALREADY_USED', 'Serial phôi này vừa được sử dụng bởi người khác. Vui lòng chọn phôi khác.', 409);
            }

            // 2. Khóa dòng GCN kiểm tra chưa gán phôi
            $selCert = $db->prepare('SELECT id, so_gcn, is_temp_gcn, so_serial_phoi_gcn FROM cnhq_certificates WHERE id = :id FOR UPDATE');
            $selCert->execute([':id' => $certificateId]);
            $cert = $selCert->fetch();

            if (!$cert || (int) $cert['is_temp_gcn'] === 1) {
                Response::error('INVALID_CERTIFICATE', 'Không tìm thấy GCN chính thức hợp lệ để gán phôi.', 422);
            }
            if (trim((string) ($cert['so_serial_phoi_gcn'] ?? '')) !== '') {
                Response::error('CERTIFICATE_ALREADY_ASSIGNED', 'GCN này đã được gán phôi trước đó.', 409);
            }

            // 3. Cập nhật nguyên tử cả 2 bảng
            $updSerial = $db->prepare('UPDATE cnhq_serial_blanks SET da_su_dung = 1 WHERE id = :id AND da_su_dung = 0');
            $updSerial->execute([':id' => $serialId]);
            if ($updSerial->rowCount() !== 1) {
                Response::error('SERIAL_CONFLICT', 'Không thể khóa serial phôi (đã có thao tác đồng thời).', 409);
            }

            $serialCode = (string) $serial['so_serial_phoi_gcn'];
            $updCert = $db->prepare(
                'UPDATE cnhq_certificates
                 SET serial_phoi_id = :sid, so_serial_phoi_gcn = :code
                 WHERE id = :cid AND (so_serial_phoi_gcn IS NULL OR so_serial_phoi_gcn = "")'
            );
            $updCert->execute([':sid' => $serialId, ':code' => $serialCode, ':cid' => $certificateId]);
            if ($updCert->rowCount() !== 1) {
                Response::error('CERTIFICATE_CONFLICT', 'GCN vừa được gán phôi bởi người khác.', 409);
            }

            AuditLogService::record(
                $request,
                sprintf('Gán serial phôi %s cho GCN %s', $serialCode, (string) $cert['so_gcn']),
                'cnhq_serial_blanks',
                $db
            );

            return [
                'serial_code' => $serialCode,
                'so_gcn' => (string) $cert['so_gcn'],
            ];
        });

        Response::ok([
            'assigned' => $assigned,
            'message' => sprintf('Đã gán phôi %s cho GCN %s thành công.', $assigned['serial_code'], $assigned['so_gcn']),
        ]);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID serial phôi không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('DELETE FROM cnhq_serial_blanks WHERE id = :id AND da_su_dung = 0');
        $stmt->execute([':id' => $id]);
        if ($stmt->rowCount() === 0) {
            Response::error('CANNOT_DELETE_USED', 'Chỉ có thể xóa serial phôi chưa sử dụng.', 422);
        }

        AuditLogService::record($request, sprintf('Xóa serial phôi chưa sử dụng #%d', $id), 'cnhq_serial_blanks', $pdo);
        Response::ok(['message' => 'Đã xóa serial phôi chưa sử dụng.']);
    }

    public function destroySelected(Request $request): void
    {
        $ids = array_values(array_unique(array_filter(array_map('intval', (array) $request->input('ids', [])), static fn (int $x): bool => $x > 0)));
        if (empty($ids) || count($ids) > 500) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn từ 1 đến 500 serial phôi chưa sử dụng để xóa.', 422);
        }

        $pdo = Database::pdo();
        $placeholders = implode(',', array_fill(0, count($ids), '?'));
        $stmt = $pdo->prepare("DELETE FROM cnhq_serial_blanks WHERE da_su_dung = 0 AND id IN ({$placeholders})");
        $stmt->execute($ids);
        $deleted = $stmt->rowCount();

        AuditLogService::record($request, sprintf('Xóa %d serial phôi chưa sử dụng theo lô chọn', $deleted), 'cnhq_serial_blanks', $pdo);
        Response::ok(['deleted' => $deleted, 'message' => "Đã xóa {$deleted} serial phôi chưa sử dụng."]);
    }
}
