<?php
declare(strict_types=1);

namespace App\Middleware;

use App\Core\Request;
use App\Core\Response;

/**
 * Lớp bảo vệ 2: Kiểm tra mã quyền RBAC (trả 403 Forbidden nếu không đủ quyền).
 */
final class PermissionMiddleware
{
    /**
     * @param string|array<int, string> $requiredPermissions
     */
    public static function require(string|array $requiredPermissions, bool $requireAll = false): callable
    {
        $required = is_array($requiredPermissions) ? $requiredPermissions : [$requiredPermissions];

        return static function (Request $request) use ($required, $requireAll): void {
            $user = $request->user;
            if ($user === null) {
                Response::error('UNAUTHENTICATED', 'Chưa xác thực người dùng.', 401);
            }

            /** @var array<int, string> $roles */
            $roles = $user['roles'] ?? [];
            if (in_array('SUPER_ADMIN', $roles, true)) {
                return;
            }

            /** @var array<int, string> $userPerms */
            $userPerms = $user['permissions'] ?? [];
            $permMap = array_flip($userPerms);

            if ($requireAll) {
                foreach ($required as $perm) {
                    if (!isset($permMap[$perm])) {
                        Response::error('FORBIDDEN', 'Bạn không có quyền thực hiện chức năng này.', 403, [
                            'required_permission' => $perm,
                        ]);
                    }
                }
                return;
            }

            foreach ($required as $perm) {
                if (isset($permMap[$perm])) {
                    return;
                }
            }

            Response::error('FORBIDDEN', 'Bạn không có quyền thực hiện chức năng này.', 403, [
                'required_any_of' => $required,
            ]);
        };
    }
}
