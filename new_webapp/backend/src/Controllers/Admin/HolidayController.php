<?php
declare(strict_types=1);

namespace App\Controllers\Admin;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;

/**
 * CRUD đầy đủ Ngày nghỉ Lễ / Tết (tblletet) phục vụ tính Deadline.
 */
final class HolidayController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $year = (int) $request->input('year', 0);

        if ($year > 1990 && $year < 2100) {
            $stmt = $pdo->prepare('SELECT id, ngayletet, ghichu, created FROM tblletet WHERE YEAR(ngayletet) = :y ORDER BY ngayletet ASC');
            $stmt->execute([':y' => $year]);
            $rows = $stmt->fetchAll();
        } else {
            $rows = $pdo->query('SELECT id, ngayletet, ghichu, created FROM tblletet ORDER BY ngayletet DESC')->fetchAll();
        }

        $years = $pdo->query('SELECT DISTINCT YEAR(ngayletet) AS y FROM tblletet ORDER BY y DESC')->fetchAll(\PDO::FETCH_COLUMN);

        Response::ok([
            'items' => $rows,
            'years' => array_map('intval', $years),
        ]);
    }

    public function store(Request $request): void
    {
        $date = trim((string) $request->input('ngayletet', ''));
        $note = trim((string) $request->input('ghichu', ''));

        if (!$this->isValidDate($date)) {
            Response::error('VALIDATION_ERROR', 'Ngày nghỉ lễ phải đúng định dạng YYYY-MM-DD.', 422);
        }
        if ($note === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập tên / ghi chú ngày lễ.', 422);
        }

        $pdo = Database::pdo();
        $chk = $pdo->prepare('SELECT id FROM tblletet WHERE ngayletet = :d LIMIT 1');
        $chk->execute([':d' => $date]);
        if ($chk->fetchColumn()) {
            Response::error('DUPLICATE_DATE', 'Ngày nghỉ lễ này đã tồn tại trong danh sách.', 409);
        }

        $stmt = $pdo->prepare('INSERT INTO tblletet (ngayletet, ghichu) VALUES (:d, :g)');
        $stmt->execute([':d' => $date, ':g' => $note]);
        $newId = (int) $pdo->lastInsertId();

        AuditLogService::record($request, sprintf('Thêm ngày nghỉ lễ %s (%s)', $date, $note), 'tblletet', $pdo);

        Response::ok(['id' => $newId, 'message' => 'Đã thêm ngày nghỉ lễ thành công.'], null, 201);
    }

    public function update(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $date = trim((string) $request->input('ngayletet', ''));
        $note = trim((string) $request->input('ghichu', ''));

        if ($id <= 0 || !$this->isValidDate($date) || $note === '') {
            Response::error('VALIDATION_ERROR', 'Dữ liệu ngày lễ và ghi chú không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $chk = $pdo->prepare('SELECT id FROM tblletet WHERE ngayletet = :d AND id <> :id LIMIT 1');
        $chk->execute([':d' => $date, ':id' => $id]);
        if ($chk->fetchColumn()) {
            Response::error('DUPLICATE_DATE', 'Ngày nghỉ lễ này bị trùng với bản ghi khác.', 409);
        }

        $stmt = $pdo->prepare('UPDATE tblletet SET ngayletet = :d, ghichu = :g WHERE id = :id');
        $stmt->execute([':d' => $date, ':g' => $note, ':id' => $id]);

        AuditLogService::record($request, sprintf('Cập nhật ngày nghỉ lễ #%d: %s (%s)', $id, $date, $note), 'tblletet', $pdo);

        Response::ok(['message' => 'Đã cập nhật ngày nghỉ lễ.']);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID ngày lễ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('DELETE FROM tblletet WHERE id = :id');
        $stmt->execute([':id' => $id]);

        AuditLogService::record($request, sprintf('Xóa ngày nghỉ lễ #%d', $id), 'tblletet', $pdo);

        Response::ok(['message' => 'Đã xóa ngày nghỉ lễ.']);
    }

    public function seedYear(Request $request): void
    {
        $year = (int) $request->input('year', (int) date('Y'));
        if ($year < 2020 || $year > 2100) {
            Response::error('VALIDATION_ERROR', 'Năm khởi tạo không hợp lệ.', 422);
        }

        $fixed = [
            ["{$year}-01-01", 'Tết Dương lịch'],
            ["{$year}-04-30", 'Ngày Giải phóng miền Nam'],
            ["{$year}-05-01", 'Ngày Quốc tế Lao động'],
            ["{$year}-09-02", 'Ngày Quốc khánh'],
            ["{$year}-11-24", 'Ngày Văn hóa Việt Nam'],
        ];

        $pdo = Database::pdo();
        $chk = $pdo->prepare('SELECT id FROM tblletet WHERE ngayletet = :d LIMIT 1');
        $ins = $pdo->prepare('INSERT INTO tblletet (ngayletet, ghichu) VALUES (:d, :g)');
        $added = 0;

        foreach ($fixed as [$d, $g]) {
            $chk->execute([':d' => $d]);
            if (!$chk->fetchColumn()) {
                $ins->execute([':d' => $d, ':g' => $g]);
                $added++;
            }
        }

        AuditLogService::record($request, sprintf('Khởi tạo %d ngày lễ cố định cho năm %d', $added, $year), 'tblletet', $pdo);

        Response::ok([
            'added' => $added,
            'message' => sprintf('Đã bổ sung %d ngày lễ cố định cho năm %d.', $added, $year),
        ]);
    }

    private function isValidDate(string $date): bool
    {
        $dt = \DateTimeImmutable::createFromFormat('!Y-m-d', $date);
        return $dt instanceof \DateTimeImmutable && $dt->format('Y-m-d') === $date;
    }
}
