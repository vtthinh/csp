<?php
declare(strict_types=1);

namespace App\Services;

use App\Core\Config;
use App\Core\Database;
use App\Core\Request;
use PDO;

/**
 * Ghi nhật ký tác động hệ thống an toàn (PDO Prepared Statements) vào cnhq_audit_logs.
 */
final class AuditLogService
{
    public static function record(Request $request, string $action, string $table = 'Hệ thống', ?PDO $pdo = null): void
    {
        try {
            $db = $pdo ?? Database::pdo();
            $email = (string) ($request->user['email'] ?? 'system');
            $stmt = $db->prepare(
                'INSERT INTO cnhq_audit_logs (emaillogin, action, bang, version, biosserial)
                 VALUES (:email, :action, :bang, :ver, :ip)'
            );
            $stmt->execute([
                ':email' => substr($email, 0, 111),
                ':action' => $action,
                ':bang' => substr($table, 0, 111),
                ':ver' => (string) Config::get('app.version', '4.0.0-web'),
                ':ip' => substr('WEB:' . $request->ip(), 0, 111),
            ]);
        } catch (\Throwable) {
            // Không làm đổ transaction chính nếu ghi log phụ thất bại
        }
    }
}
