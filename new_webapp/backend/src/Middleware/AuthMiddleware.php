<?php
declare(strict_types=1);

namespace App\Middleware;

use App\Core\Config;
use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\RbacService;

/**
 * Lớp bảo vệ 1: Xác thực Session Cookie (HttpOnly; SameSite=Lax) & kiểm tra tblcanbo.trangthai = 'Enable'.
 */
final class AuthMiddleware
{
    public static function bootSession(): void
    {
        if (session_status() === PHP_SESSION_ACTIVE) {
            return;
        }

        $name = (string) Config::get('session.name', 'CNHQ_SESSID');
        $lifetime = (int) Config::get('session.lifetime', 28800);
        $path = (string) Config::get('session.path', '/');
        $domain = (string) Config::get('session.domain', '');
        $secure = (bool) Config::get('session.secure', false);
        $httponly = (bool) Config::get('session.httponly', true);
        $samesite = (string) Config::get('session.samesite', 'Lax');

        session_name($name);
        ini_set('session.use_strict_mode', '1');
        ini_set('session.use_only_cookies', '1');
        ini_set('session.gc_maxlifetime', (string) $lifetime);

        session_set_cookie_params([
            'lifetime' => $lifetime,
            'path' => $path,
            'domain' => $domain,
            'secure' => $secure,
            'httponly' => $httponly,
            'samesite' => $samesite,
        ]);

        session_start();
    }

    public static function ensureCsrfToken(): string
    {
        self::bootSession();
        if (empty($_SESSION['csrf_token']) || !is_string($_SESSION['csrf_token'])) {
            $_SESSION['csrf_token'] = bin2hex(random_bytes(32));
        }
        return $_SESSION['csrf_token'];
    }

    public static function handle(): callable
    {
        return static function (Request $request): void {
            self::bootSession();

            $canboId = isset($_SESSION['canbo_id']) ? (int) $_SESSION['canbo_id'] : 0;
            if ($canboId <= 0) {
                Response::error('UNAUTHENTICATED', 'Phiên đăng nhập đã hết hạn hoặc chưa đăng nhập.', 401);
            }

            $pdo = Database::pdo();
            $stmt = $pdo->prepare(
                'SELECT id, ma_i, abc, hoten, gioitinh, phongban, chucdanh, email, level, trangthai, quyenpd, quyenxl, quyengv, quyentdtt, quyenlc
                 FROM tblcanbo
                 WHERE id = :id
                 LIMIT 1'
            );
            $stmt->execute([':id' => $canboId]);
            $canbo = $stmt->fetch();

            if (!$canbo || strcasecmp((string) $canbo['trangthai'], 'Enable') !== 0) {
                self::destroySession();
                Response::error('ACCOUNT_DISABLED', 'Tài khoản không tồn tại hoặc đã bị vô hiệu hóa.', 401);
            }

            $rbac = (new RbacService($pdo))->getUserAccessContext((int) $canbo['id'], $canbo);

            try {
                $authStmt = $pdo->prepare('SELECT must_change_password, active_session_token, last_activity_at, totp_enabled FROM sys_user_auth WHERE canbo_id = :id LIMIT 1');
                $authStmt->execute([':id' => $canboId]);
                $authMeta = $authStmt->fetch() ?: [];
            } catch (\Throwable) {
                $authStmt = $pdo->prepare('SELECT must_change_password, active_session_token, last_activity_at FROM sys_user_auth WHERE canbo_id = :id LIMIT 1');
                $authStmt->execute([':id' => $canboId]);
                $authMeta = $authStmt->fetch() ?: [];
            }

            // 1. Kiểm tra duy nhất 1 phiên đăng nhập / tài khoản
            $dbToken = trim((string) ($authMeta['active_session_token'] ?? ''));
            $sessToken = trim((string) ($_SESSION['session_token'] ?? ''));
            if ($dbToken !== '' && ($sessToken === '' || !hash_equals($dbToken, $sessToken))) {
                self::destroySession();
                Response::error(
                    'SESSION_REVOKED_BY_OTHER_LOGIN',
                    'Tài khoản của bạn đã đăng nhập ở thiết bị khác. Phiên làm việc hiện tại đã bị đăng xuất.',
                    401
                );
            }

            // 2. Kiểm tra hết hạn không thao tác quá 10 phút (+ 60s gia hạn cho hộp thoại đếm ngược 30 giây)
            $lastAct = (string) ($authMeta['last_activity_at'] ?? '');
            if ($lastAct !== '' && (time() - strtotime($lastAct)) > 660) {
                $pdo->prepare('UPDATE sys_user_auth SET active_session_token = NULL, last_activity_at = NULL WHERE canbo_id = :id')
                    ->execute([':id' => $canboId]);
                self::destroySession();
                Response::error(
                    'SESSION_IDLE_TIMEOUT',
                    'Phiên đăng nhập đã hết hạn do không có thao tác trong hơn 10 phút.',
                    401
                );
            }

            // 3. Cập nhật mốc hoạt động gần nhất (bỏ qua nếu là polling ngầm ?silent_check=1)
            $isSilentPoll = (string) ($request->query['silent_check'] ?? '') === '1';
            if (!$isSilentPoll) {
                try {
                    $pdo->prepare('UPDATE sys_user_auth SET last_activity_at = NOW() WHERE canbo_id = :id')
                        ->execute([':id' => $canboId]);
                } catch (\Throwable) {
                }
            }

            $quyenpd = ((int) ($canbo['quyenpd'] ?? 0) === 1) || !empty($rbac['delegated_quyenpd']);
            $chucDanhStr = (string) ($canbo['chucdanh'] ?? '');
            $isDirector = mb_stripos($chucDanhStr, 'giám đốc') !== false
                || in_array('LANH_DAO_TT', $rbac['roles'], true);
            $canApproveStopResume = $quyenpd
                || $isDirector
                || in_array('SUPER_ADMIN', $rbac['roles'], true)
                || in_array('batch.approve_pdnb', $rbac['permissions'], true);

            $request->user = [
                'id' => (int) $canbo['id'],
                'email' => (string) ($canbo['email'] ?? ''),
                'hoten' => (string) ($canbo['hoten'] ?? ''),
                'gioitinh' => (string) ($canbo['gioitinh'] ?? ''),
                'phongban' => (string) ($canbo['phongban'] ?? ''),
                'chucdanh' => $chucDanhStr,
                'ma_i' => strtoupper(trim((string) ($canbo['ma_i'] ?? 'A'))),
                'mien' => self::resolveMien((string) ($canbo['phongban'] ?? ''), (string) ($canbo['ma_i'] ?? 'A')),
                'abc' => (string) ($canbo['abc'] ?? ''),
                'level' => (int) $canbo['level'],
                'quyenpd' => $quyenpd,
                'quyenxl' => (int) ($canbo['quyenxl'] ?? 0) === 1,
                'can_approve_stop_resume' => $canApproveStopResume,
                'can_delegate' => !empty($rbac['grantable_delegation_packages']),
                'grantable_delegation_packages' => $rbac['grantable_delegation_packages'],
                'active_delegations_received' => $rbac['active_delegations_received'],
                'must_change_password' => (bool) ($authMeta['must_change_password'] ?? false),
                'totp_enabled' => (int) ($authMeta['totp_enabled'] ?? 0) === 1,
                'require_2fa_by_role' => !empty($rbac['require_2fa_by_role']),
                'must_setup_2fa' => !empty($rbac['require_2fa_by_role']) && ((int) ($authMeta['totp_enabled'] ?? 0) !== 1),
                'roles' => $rbac['roles'],
                'permissions' => $rbac['permissions'],
                'data_scope' => $rbac['data_scope'],
                'allowed_regions' => $rbac['allowed_regions'],
                'base_data_scope' => $rbac['base_data_scope'],
                'base_allowed_regions' => $rbac['base_allowed_regions'],
            ];
        };
    }

    public static function destroySession(): void
    {
        self::bootSession();
        $_SESSION = [];
        if (ini_get('session.use_cookies')) {
            $params = session_get_cookie_params();
            setcookie(
                session_name(),
                '',
                [
                    'expires' => time() - 42000,
                    'path' => $params['path'],
                    'domain' => $params['domain'],
                    'secure' => (bool) $params['secure'],
                    'httponly' => (bool) $params['httponly'],
                    'samesite' => $params['samesite'] ?: 'Lax',
                ]
            );
        }
        session_destroy();
    }

    public static function resolveMien(string $phongban, string $maI): string
    {
        $pb = mb_strtolower(trim($phongban), 'UTF-8');
        if ($pb === 'chi nhánh miền nam' || strtoupper(trim($maI)) === 'B') {
            return 'MN';
        }
        if ($pb === 'chi nhánh miền trung' || strtoupper(trim($maI)) === 'C') {
            return 'MT';
        }
        return 'MB';
    }
}
