<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use PDO;

/**
 * API Quản lý Thông báo người dùng (Badge số đỏ + Snack mép phải + Popover danh sách).
 */
final class NotificationController
{
    public function index(Request $request): void
    {
        $userId = (int) ($request->user['id'] ?? 0);
        if ($userId <= 0) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }

        $limit = max(5, min(100, (int) $request->input('limit', 30)));
        $afterId = max(0, (int) $request->input('after_id', 0));

        $pdo = Database::pdo();
        try {
            $cntStmt = $pdo->prepare(
                'SELECT category, COUNT(*) AS cnt
                 FROM cnhq_notifications
                 WHERE user_id = :uid AND is_read = 0
                 GROUP BY category'
            );
            $cntStmt->execute([':uid' => $userId]);
            $byCat = ['dossier' => 0, 'approval' => 0, 'transfer' => 0, 'system' => 0];
            $unreadTotal = 0;
            foreach ($cntStmt->fetchAll() as $row) {
                $cat = (string) ($row['category'] ?? 'dossier');
                $c = (int) ($row['cnt'] ?? 0);
                $byCat[$cat] = ($byCat[$cat] ?? 0) + $c;
                $unreadTotal += $c;
            }

            $listStmt = $pdo->prepare(
                'SELECT id, dossier_id, so_ho_so, category, event_type, title, message, link_url, is_read, actor_id, actor_name, created_at, read_at
                 FROM cnhq_notifications
                 WHERE user_id = :uid
                 ORDER BY id DESC
                 LIMIT :lim'
            );
            $listStmt->bindValue(':uid', $userId, PDO::PARAM_INT);
            $listStmt->bindValue(':lim', $limit, PDO::PARAM_INT);
            $listStmt->execute();
            $items = $listStmt->fetchAll();

            $newItems = [];
            if ($afterId > 0) {
                $newStmt = $pdo->prepare(
                    'SELECT id, dossier_id, so_ho_so, category, event_type, title, message, link_url, is_read, actor_id, actor_name, created_at
                     FROM cnhq_notifications
                     WHERE user_id = :uid AND id > :after_id AND is_read = 0
                     ORDER BY id ASC
                     LIMIT 10'
                );
                $newStmt->execute([':uid' => $userId, ':after_id' => $afterId]);
                $newItems = $newStmt->fetchAll();
            }

            $normalize = static function (array $r): array {
                $r['id'] = (int) $r['id'];
                $r['dossier_id'] = $r['dossier_id'] !== null ? (int) $r['dossier_id'] : null;
                $r['is_read'] = (int) $r['is_read'] === 1;
                return $r;
            };

            $items = array_map($normalize, $items);
            $newItems = array_map($normalize, $newItems);
            $latestId = !empty($items) ? (int) $items[0]['id'] : $afterId;

            Response::ok([
                'unread_count' => $unreadTotal,
                'unread_by_category' => $byCat,
                'latest_id' => $latestId,
                'items' => $items,
                'new_items' => $newItems,
            ]);
        } catch (\Throwable) {
            Response::ok([
                'unread_count' => 0,
                'unread_by_category' => ['dossier' => 0, 'approval' => 0, 'transfer' => 0, 'system' => 0],
                'latest_id' => 0,
                'items' => [],
                'new_items' => [],
            ]);
        }
    }

    public function markRead(Request $request): void
    {
        $userId = (int) ($request->user['id'] ?? 0);
        $notifId = (int) ($request->params['id'] ?? 0);
        if ($userId <= 0 || $notifId <= 0) {
            Response::error('INVALID_ID', 'ID thông báo không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        try {
            $pdo->prepare(
                'UPDATE cnhq_notifications
                 SET is_read = 1, read_at = COALESCE(read_at, NOW())
                 WHERE id = :id AND user_id = :uid'
            )->execute([':id' => $notifId, ':uid' => $userId]);
        } catch (\Throwable) {
        }

        Response::ok(['marked' => true]);
    }

    public function markAllRead(Request $request): void
    {
        $userId = (int) ($request->user['id'] ?? 0);
        if ($userId <= 0) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }

        $pdo = Database::pdo();
        try {
            $pdo->prepare(
                'UPDATE cnhq_notifications
                 SET is_read = 1, read_at = COALESCE(read_at, NOW())
                 WHERE user_id = :uid AND is_read = 0'
            )->execute([':uid' => $userId]);
        } catch (\Throwable) {
        }

        Response::ok(['marked_all' => true]);
    }
}
