<?php
declare(strict_types=1);

namespace App\Controllers\Admin;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use PDO;

/**
 * Tra cứu Nhật ký hệ thống (cnhq_audit_logs) và Nhật ký chuyển trạng thái hồ sơ (cnhq_status_history).
 */
final class AuditLogController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $source = trim((string) $request->input('source', 'system')); // system | workflow
        $q = trim((string) $request->input('q', ''));
        $from = trim((string) $request->input('from', ''));
        $to = trim((string) $request->input('to', ''));
        $page = max(1, (int) $request->input('page', 1));
        $perPage = max(10, min(100, (int) $request->input('per_page', 30)));
        $offset = ($page - 1) * $perPage;

        if ($source === 'workflow') {
            $this->queryWorkflowHistory($pdo, $q, $from, $to, $page, $perPage, $offset);
            return;
        }

        $where = ["action <> 'Tắt ứng dụng'"];
        $params = [];

        if ($q !== '') {
            $where[] = '(emaillogin LIKE :q1 OR action LIKE :q2 OR bang LIKE :q3 OR biosserial LIKE :q4)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
            $params[':q3'] = $like;
            $params[':q4'] = $like;
        }
        if ($from !== '') {
            $where[] = 'created >= :from_dt';
            $params[':from_dt'] = $from . ' 00:00:00';
        }
        if ($to !== '') {
            $where[] = 'created <= :to_dt';
            $params[':to_dt'] = $to . ' 23:59:59';
        }

        $whereSql = implode(' AND ', $where);

        $countStmt = $pdo->prepare("SELECT COUNT(*) FROM cnhq_audit_logs WHERE {$whereSql}");
        $countStmt->execute($params);
        $total = (int) $countStmt->fetchColumn();

        $stmt = $pdo->prepare(
            "SELECT id, emaillogin, action, bang, version, biosserial, created, updated
             FROM cnhq_audit_logs
             WHERE {$whereSql}
             ORDER BY id DESC
             LIMIT :lim OFFSET :off"
        );
        foreach ($params as $k => $v) {
            $stmt->bindValue($k, $v);
        }
        $stmt->bindValue(':lim', $perPage, PDO::PARAM_INT);
        $stmt->bindValue(':off', $offset, PDO::PARAM_INT);
        $stmt->execute();

        Response::ok([
            'items' => $stmt->fetchAll(),
            'source' => 'system',
        ], [
            'page' => $page,
            'per_page' => $perPage,
            'total' => $total,
        ]);
    }

    private function queryWorkflowHistory(PDO $pdo, string $q, string $from, string $to, int $page, int $perPage, int $offset): void
    {
        $where = ['1 = 1'];
        $params = [];

        if ($q !== '') {
            $where[] = '(d.so_ho_so LIKE :q1 OR h.action LIKE :q2 OR h.actor_name LIKE :q3 OR h.from_status LIKE :q4 OR h.to_status LIKE :q5 OR h.reason LIKE :q6)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
            $params[':q3'] = $like;
            $params[':q4'] = $like;
            $params[':q5'] = $like;
            $params[':q6'] = $like;
        }
        if ($from !== '') {
            $where[] = 'h.created_at >= :from_dt';
            $params[':from_dt'] = $from . ' 00:00:00';
        }
        if ($to !== '') {
            $where[] = 'h.created_at <= :to_dt';
            $params[':to_dt'] = $to . ' 23:59:59';
        }

        $whereSql = implode(' AND ', $where);

        $countStmt = $pdo->prepare(
            "SELECT COUNT(*) FROM cnhq_status_history h
             LEFT JOIN cnhq_dossiers d ON d.id = h.dossier_id
             WHERE {$whereSql}"
        );
        $countStmt->execute($params);
        $total = (int) $countStmt->fetchColumn();

        $stmt = $pdo->prepare(
            "SELECT h.id, h.dossier_id, d.so_ho_so, h.batch_id, h.product_id,
                    h.from_status, h.to_status, h.action, h.actor_name, h.reason, h.created_at
             FROM cnhq_status_history h
             LEFT JOIN cnhq_dossiers d ON d.id = h.dossier_id
             WHERE {$whereSql}
             ORDER BY h.id DESC
             LIMIT :lim OFFSET :off"
        );
        foreach ($params as $k => $v) {
            $stmt->bindValue($k, $v);
        }
        $stmt->bindValue(':lim', $perPage, PDO::PARAM_INT);
        $stmt->bindValue(':off', $offset, PDO::PARAM_INT);
        $stmt->execute();

        Response::ok([
            'items' => $stmt->fetchAll(),
            'source' => 'workflow',
        ], [
            'page' => $page,
            'per_page' => $perPage,
            'total' => $total,
        ]);
    }
}
