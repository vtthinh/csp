<?php
declare(strict_types=1);

namespace App\Controllers\Admin;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;
use App\Services\RbacService;
use PDO;

/**
 * Quản trị Ma trận Vai trò & Quyền chi tiết (sys_roles, sys_permissions, sys_role_permissions, sys_user_permission_overrides).
 * Khắc phục hoàn toàn lỗ hổng leo thang đặc quyền của frmPhanQuyenGv cũ (chỉ SUPER_ADMIN có system.rbac.manage).
 */
final class RbacController
{
    public function overview(Request $request): void
    {
        $pdo = Database::pdo();

        $has2faSchema = true;
        try {
            $roles = $pdo->query('SELECT id, code, name, description, default_data_scope, is_system, require_2fa FROM sys_roles ORDER BY id ASC')->fetchAll();
        } catch (\Throwable) {
            $has2faSchema = false;
            $roles = $pdo->query('SELECT id, code, name, description, default_data_scope, is_system FROM sys_roles ORDER BY id ASC')->fetchAll();
        }
        $permissions = $pdo->query('SELECT id, code, module, name, description FROM sys_permissions ORDER BY module ASC, id ASC')->fetchAll();

        $rpRows = $pdo->query('SELECT role_id, permission_id FROM sys_role_permissions')->fetchAll();
        $rolePermMap = [];
        foreach ($rpRows as $row) {
            $rolePermMap[(int) $row['role_id']][] = (int) $row['permission_id'];
        }

        $roleUserStats = [];
        try {
            $statSql = $has2faSchema
                ? "SELECT ur.role_id,
                          COUNT(DISTINCT c.id) AS total_users,
                          SUM(CASE WHEN COALESCE(ua.totp_enabled, 0) = 1 THEN 1 ELSE 0 END) AS totp_enabled_users
                   FROM sys_user_roles ur
                   INNER JOIN tblcanbo c ON c.id = ur.canbo_id AND c.trangthai = 'Enable'
                   LEFT JOIN sys_user_auth ua ON ua.canbo_id = c.id
                   GROUP BY ur.role_id"
                : "SELECT ur.role_id, COUNT(DISTINCT c.id) AS total_users, 0 AS totp_enabled_users
                   FROM sys_user_roles ur
                   INNER JOIN tblcanbo c ON c.id = ur.canbo_id AND c.trangthai = 'Enable'
                   GROUP BY ur.role_id";
            foreach ($pdo->query($statSql)->fetchAll() as $st) {
                $roleUserStats[(int) $st['role_id']] = [
                    'total_users' => (int) ($st['total_users'] ?? 0),
                    'totp_enabled_users' => (int) ($st['totp_enabled_users'] ?? 0),
                ];
            }
        } catch (\Throwable) {
        }

        foreach ($roles as &$r) {
            $r['id'] = (int) $r['id'];
            $r['is_system'] = (bool) $r['is_system'];
            $r['require_2fa'] = $has2faSchema && ((int) ($r['require_2fa'] ?? 0) === 1);
            $r['total_users'] = $roleUserStats[$r['id']]['total_users'] ?? 0;
            $r['totp_enabled_users'] = $roleUserStats[$r['id']]['totp_enabled_users'] ?? 0;
            $r['permission_ids'] = $rolePermMap[$r['id']] ?? [];
        }
        unset($r);

        foreach ($permissions as &$p) {
            $p['id'] = (int) $p['id'];
        }
        unset($p);

        Response::ok([
            'roles' => $roles,
            'permissions' => $permissions,
            'totp_schema_ready' => $has2faSchema,
        ]);
    }

    public function updateRolePermissions(Request $request): void
    {
        $roleId = (int) ($request->params['roleId'] ?? 0);
        if ($roleId <= 0) {
            Response::error('INVALID_ID', 'ID vai trò không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $roleStmt = $pdo->prepare('SELECT id, code, name FROM sys_roles WHERE id = :id LIMIT 1');
        $roleStmt->execute([':id' => $roleId]);
        $role = $roleStmt->fetch();
        if (!$role) {
            Response::error('NOT_FOUND', 'Không tìm thấy vai trò.', 404);
        }

        if ((string) $role['code'] === 'SUPER_ADMIN') {
            Response::error('PROTECTED_ROLE', 'Vai trò SUPER_ADMIN luôn sở hữu toàn bộ quyền hệ thống và không thể gỡ bớt.', 422);
        }

        $permissionIds = array_values(array_unique(array_map('intval', (array) $request->input('permission_ids', []))));
        $defaultScope = trim((string) $request->input('default_data_scope', ''));
        $rawReq2fa = $request->input('require_2fa');
        $has2faCol = false;
        if ($rawReq2fa !== null) {
            try {
                $colStmt = $pdo->query("SHOW COLUMNS FROM sys_roles LIKE 'require_2fa'");
                $has2faCol = $colStmt !== false && $colStmt->fetch() !== false;
            } catch (\Throwable) {
                $has2faCol = false;
            }
        }
        $require2faFlag = $rawReq2fa !== null ? (filter_var($rawReq2fa, FILTER_VALIDATE_BOOLEAN) ? 1 : 0) : null;

        Database::transaction(static function (PDO $db) use ($request, $roleId, $role, $permissionIds, $defaultScope, $has2faCol, $require2faFlag): void {
            if (in_array($defaultScope, ['ALL', 'MULTI_REGION', 'REGION', 'OWN'], true)) {
                $db->prepare('UPDATE sys_roles SET default_data_scope = :scope WHERE id = :id')
                    ->execute([':scope' => $defaultScope, ':id' => $roleId]);
            }
            if ($has2faCol && $require2faFlag !== null) {
                $db->prepare('UPDATE sys_roles SET require_2fa = :req WHERE id = :id')
                    ->execute([':req' => $require2faFlag, ':id' => $roleId]);
            }

            $db->prepare('DELETE FROM sys_role_permissions WHERE role_id = :rid')->execute([':rid' => $roleId]);
            if (!empty($permissionIds)) {
                $ins = $db->prepare('INSERT IGNORE INTO sys_role_permissions (role_id, permission_id) VALUES (:rid, :pid)');
                foreach ($permissionIds as $pid) {
                    if ($pid > 0) {
                        $ins->execute([':rid' => $roleId, ':pid' => $pid]);
                    }
                }
            }

            AuditLogService::record(
                $request,
                sprintf('Cập nhật %d quyền cho vai trò %s (%s)', count($permissionIds), (string) $role['code'], (string) $role['name']),
                'sys_role_permissions',
                $db
            );
        });

        Response::ok(['message' => 'Đã cập nhật quyền cho vai trò thành công.']);
    }

    public function toggleRole2fa(Request $request): void
    {
        $roleId = (int) ($request->params['roleId'] ?? 0);
        if ($roleId <= 0) {
            Response::error('INVALID_ID', 'ID vai trò không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $colStmt = $pdo->query("SHOW COLUMNS FROM sys_roles LIKE 'require_2fa'");
        if ($colStmt === false || $colStmt->fetch() === false) {
            Response::error('MIGRATION_REQUIRED', 'Chưa chạy file 08_totp_2fa.sql. Vui lòng chạy install_schema.php trước.', 500);
        }

        $roleStmt = $pdo->prepare('SELECT id, code, name FROM sys_roles WHERE id = :id LIMIT 1');
        $roleStmt->execute([':id' => $roleId]);
        $role = $roleStmt->fetch();
        if (!$role) {
            Response::error('NOT_FOUND', 'Không tìm thấy vai trò.', 404);
        }

        $require2fa = filter_var($request->input('require_2fa', false), FILTER_VALIDATE_BOOLEAN);
        $disableExisting = filter_var($request->input('disable_existing', false), FILTER_VALIDATE_BOOLEAN);
        $affectedDisabled = 0;

        Database::transaction(static function (PDO $db) use ($request, $roleId, $role, $require2fa, $disableExisting, &$affectedDisabled): void {
            $db->prepare('UPDATE sys_roles SET require_2fa = :req WHERE id = :id')
                ->execute([':req' => $require2fa ? 1 : 0, ':id' => $roleId]);

            if (!$require2fa && $disableExisting) {
                $clrStmt = $db->prepare(
                    'UPDATE sys_user_auth ua
                     INNER JOIN sys_user_roles ur ON ur.canbo_id = ua.canbo_id AND ur.role_id = :rid
                     SET ua.totp_secret = NULL,
                         ua.totp_enabled = 0,
                         ua.totp_enabled_at = NULL,
                         ua.totp_last_step = NULL,
                         ua.totp_backup_codes = NULL
                     WHERE ua.totp_enabled = 1
                       AND NOT EXISTS (
                           SELECT 1
                           FROM sys_user_roles ur2
                           INNER JOIN sys_roles r2 ON r2.id = ur2.role_id
                           WHERE ur2.canbo_id = ua.canbo_id
                             AND r2.id <> :rid2
                             AND r2.require_2fa = 1
                       )'
                );
                $clrStmt->execute([':rid' => $roleId, ':rid2' => $roleId]);
                $affectedDisabled = $clrStmt->rowCount();
            }

            $msg = $require2fa
                ? sprintf('Bật bắt buộc 2FA (Google Authenticator) cho nhóm vai trò %s (%s)', (string) $role['code'], (string) $role['name'])
                : sprintf(
                    'Tắt bắt buộc 2FA cho nhóm vai trò %s (%s)%s',
                    (string) $role['code'],
                    (string) $role['name'],
                    $disableExisting ? sprintf(' — đã gỡ 2FA của %d tài khoản thuộc nhóm', $affectedDisabled) : ''
                );
            AuditLogService::record($request, $msg, 'sys_roles', $db);
        });

        Response::ok([
            'require_2fa' => $require2fa,
            'disabled_users_count' => $affectedDisabled,
            'message' => $require2fa
                ? sprintf('Đã BẬT bắt buộc xác thực 2 bước (2FA) cho nhóm %s.', (string) $role['name'])
                : ($disableExisting
                    ? sprintf('Đã TẮT bắt buộc 2FA cho nhóm %s và gỡ 2FA của %d cán bộ.', (string) $role['name'], $affectedDisabled)
                    : sprintf('Đã TẮT bắt buộc 2FA cho nhóm %s (cán bộ đã cài trước đó vẫn giữ trạng thái 2FA cá nhân).', (string) $role['name'])),
        ]);
    }

    public function updateUserOverrides(Request $request): void
    {
        $canboId = (int) ($request->params['canboId'] ?? 0);
        if ($canboId <= 0) {
            Response::error('INVALID_ID', 'ID cán bộ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $uStmt = $pdo->prepare('SELECT id, hoten, email FROM tblcanbo WHERE id = :id LIMIT 1');
        $uStmt->execute([':id' => $canboId]);
        $user = $uStmt->fetch();
        if (!$user) {
            Response::error('NOT_FOUND', 'Không tìm thấy cán bộ.', 404);
        }

        /** @var array<int, array{permission_id: int, effect: string, note?: string}> $overrides */
        $overrides = (array) $request->input('overrides', []);
        $actorId = (int) ($request->user['id'] ?? 0);

        Database::transaction(static function (PDO $db) use ($request, $canboId, $user, $overrides, $actorId): void {
            $db->prepare('DELETE FROM sys_user_permission_overrides WHERE canbo_id = :cid')->execute([':cid' => $canboId]);

            $ins = $db->prepare(
                'INSERT INTO sys_user_permission_overrides (canbo_id, permission_id, effect, note, updated_by)
                 VALUES (:cid, :pid, :eff, :note, :by)'
            );
            $count = 0;
            foreach ($overrides as $item) {
                $pid = (int) ($item['permission_id'] ?? 0);
                $eff = strtoupper(trim((string) ($item['effect'] ?? 'ALLOW')));
                if ($pid <= 0 || !in_array($eff, ['ALLOW', 'DENY'], true)) {
                    continue;
                }
                $ins->execute([
                    ':cid' => $canboId,
                    ':pid' => $pid,
                    ':eff' => $eff,
                    ':note' => substr(trim((string) ($item['note'] ?? 'Thiết lập bởi Admin')), 0, 255),
                    ':by' => $actorId,
                ]);
                $count++;
            }

            AuditLogService::record(
                $request,
                sprintf('Cập nhật %d quyền đặc thù (override) cho cán bộ %s (#%d)', $count, (string) $user['email'], $canboId),
                'sys_user_permission_overrides',
                $db
            );
        });

        Response::ok(['message' => 'Đã cập nhật quyền đặc thù cho cán bộ.']);
    }

    public function syncFromLegacy(Request $request): void
    {
        $pdo = Database::pdo();
        $rbac = new RbacService($pdo);
        $ids = $pdo->query('SELECT id FROM tblcanbo ORDER BY id ASC')->fetchAll(PDO::FETCH_COLUMN);
        foreach ($ids as $id) {
            $rbac->syncSingleUserFromLegacyFlags((int) $id);
        }

        AuditLogService::record($request, sprintf('Đồng bộ phân quyền từ 16 cờ tblcanbo cho %d cán bộ', count($ids)), 'sys_user_roles', $pdo);

        Response::ok([
            'synced_users' => count($ids),
            'message' => sprintf('Đã đồng bộ phân quyền khởi tạo cho %d tài khoản.', count($ids)),
        ]);
    }
}
