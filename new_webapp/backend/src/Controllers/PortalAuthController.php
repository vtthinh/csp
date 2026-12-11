<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Middleware\AuthMiddleware;
use App\Middleware\PortalAuthMiddleware;
use App\Services\AttachmentStorageService;
use App\Services\AuditLogService;
use PDO;

/**
 * Xác thực Cổng Doanh nghiệp nộp hồ sơ Online (tbldn1.portal_username / portal_password).
 */
final class PortalAuthController
{
    public function login(Request $request): void
    {
        $username = trim((string) $request->input('username', ''));
        $password = (string) $request->input('password', '');
        if ($username === '' || $password === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập đầy đủ Tên đăng nhập và Mật khẩu.', 422);
        }

        $pdo = Database::pdo();
        try {
            $stmt = $pdo->prepare(
                'SELECT id, don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn,
                        dia_chi_dang_ky_kinh_doanh, dia_chi_en, email_nhan_hoa_don,
                        quoc_gia, quymo, duyet, maquanly,
                        portal_username, portal_password, portal_email,
                        portal_must_change_password, portal_status,
                        portal_failed_attempts, portal_locked_until
                 FROM tbldn1
                 WHERE LOWER(TRIM(portal_username)) = LOWER(:u)
                 LIMIT 1'
            );
            $stmt->execute([':u' => $username]);
            $dn = $stmt->fetch();
        } catch (\Throwable) {
            Response::error('MIGRATION_REQUIRED', 'Hệ thống chưa nâng cấp CSDL cho Cổng Khách hàng (09_online_intake_portal.sql).', 500);
        }

        if (!$dn) {
            Response::error('INVALID_CREDENTIALS', 'Tên đăng nhập hoặc mật khẩu không chính xác.', 401);
        }

        if (strcasecmp((string) ($dn['portal_status'] ?? 'Enable'), 'Enable') !== 0) {
            Response::error('PORTAL_ACCOUNT_DISABLED', 'Tài khoản Portal của doanh nghiệp đang bị tạm khóa. Vui lòng liên hệ Trung tâm TQC.', 403);
        }

        if ((string) ($dn['duyet'] ?? '') !== 'Đã duyệt') {
            Response::error('PORTAL_ENTERPRISE_UNAPPROVED', 'Doanh nghiệp chưa ở trạng thái Đã duyệt nên chưa thể đăng nhập nộp hồ sơ.', 403);
        }

        $lockedUntil = (string) ($dn['portal_locked_until'] ?? '');
        $remainSec = $lockedUntil !== '' ? (strtotime($lockedUntil) - time()) : 0;
        if ($remainSec > 0) {
            $remainText = $remainSec >= 60
                ? sprintf('%d phút %d giây', intdiv($remainSec, 60), $remainSec % 60)
                : sprintf('%d giây', $remainSec);
            Response::error('ACCOUNT_LOCKED', "Tài khoản tạm khóa do nhập sai nhiều lần. Vui lòng thử lại sau {$remainText}.", 429);
        }

        $storedHash = (string) ($dn['portal_password'] ?? '');
        if ($storedHash === '' || !password_verify($password, $storedHash)) {
            $nextFailed = (int) ($dn['portal_failed_attempts'] ?? 0) + 1;
            $lockMins = $nextFailed >= 15 ? 60 : ($nextFailed === 10 ? 20 : ($nextFailed === 5 ? 5 : 0));
            if ($lockMins > 0) {
                $pdo->prepare('UPDATE tbldn1 SET portal_failed_attempts = :f, portal_locked_until = DATE_ADD(NOW(), INTERVAL :m MINUTE) WHERE id = :id')
                    ->execute([':f' => $nextFailed, ':m' => $lockMins, ':id' => (int) $dn['id']]);
                Response::error('ACCOUNT_LOCKED', "Tên đăng nhập hoặc mật khẩu không đúng. Đã sai {$nextFailed} lần — tài khoản tạm khóa {$lockMins} phút.", 429);
            }
            $pdo->prepare('UPDATE tbldn1 SET portal_failed_attempts = :f, portal_locked_until = NULL WHERE id = :id')
                ->execute([':f' => $nextFailed, ':id' => (int) $dn['id']]);
            Response::error('INVALID_CREDENTIALS', 'Tên đăng nhập hoặc mật khẩu không chính xác.', 401);
        }

        $pdo->prepare('UPDATE tbldn1 SET portal_failed_attempts = 0, portal_locked_until = NULL, portal_last_login_at = NOW() WHERE id = :id')
            ->execute([':id' => (int) $dn['id']]);

        AuthMiddleware::bootSession();
        session_regenerate_id(true);
        $_SESSION['portal_dn1_id'] = (int) $dn['id'];
        $_SESSION['portal_csrf_token'] = bin2hex(random_bytes(32));

        AuditLogService::record(
            $request,
            sprintf('Khách hàng đăng nhập Portal Online: %s (%s)', (string) $dn['portal_username'], (string) $dn['don_vi_de_nghi_cnhq_vn']),
            'tbldn1',
            $pdo
        );

        $cfg = AttachmentStorageService::loadConfig($pdo);
        Response::ok([
            'enterprise' => [
                'id' => (int) $dn['id'],
                'don_vi_de_nghi_cnhq_vn' => (string) ($dn['don_vi_de_nghi_cnhq_vn'] ?? ''),
                'don_vi_de_nghi_cnhq_en' => (string) ($dn['don_vi_de_nghi_cnhq_en'] ?? ''),
                'ma_so_dn' => (string) ($dn['ma_so_dn'] ?? ''),
                'dia_chi_dang_ky_kinh_doanh' => (string) ($dn['dia_chi_dang_ky_kinh_doanh'] ?? ''),
                'dia_chi_en' => (string) ($dn['dia_chi_en'] ?? ''),
                'email_nhan_hoa_don' => (string) ($dn['email_nhan_hoa_don'] ?? ''),
                'quoc_gia' => (string) ($dn['quoc_gia'] ?? ''),
                'quymo' => (string) ($dn['quymo'] ?? ''),
                'maquanly' => (string) ($dn['maquanly'] ?? ''),
                'portal_username' => (string) ($dn['portal_username'] ?? ''),
                'portal_email' => (string) ($dn['portal_email'] ?? ''),
                'portal_must_change_password' => ((int) ($dn['portal_must_change_password'] ?? 0) === 1),
            ],
            'csrf_token' => $_SESSION['portal_csrf_token'],
            'config' => [
                'allowed_extensions' => AttachmentStorageService::ALLOWED_EXTENSIONS,
                'max_total_bytes' => $cfg['max_total_bytes'],
            ],
        ]);
    }

    public function me(Request $request): void
    {
        $pdo = Database::pdo();
        $cfg = AttachmentStorageService::loadConfig($pdo);
        Response::ok([
            'enterprise' => $request->portalEnterprise,
            'csrf_token' => PortalAuthMiddleware::ensureCsrfToken(),
            'config' => [
                'allowed_extensions' => AttachmentStorageService::ALLOWED_EXTENSIONS,
                'max_total_bytes' => $cfg['max_total_bytes'],
            ],
        ]);
    }

    public function changePassword(Request $request): void
    {
        $dn = $request->portalEnterprise;
        if ($dn === null) {
            Response::error('PORTAL_UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }

        $current = (string) $request->input('current_password', '');
        $next = (string) $request->input('new_password', '');
        $confirm = (string) $request->input('confirm_password', '');

        if ($current === '' || $next === '' || $confirm === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập đầy đủ mật khẩu hiện tại, mật khẩu mới và xác nhận mật khẩu.', 422);
        }
        if ($next !== $confirm) {
            Response::error('VALIDATION_ERROR', 'Xác nhận mật khẩu mới không khớp.', 422);
        }
        if (mb_strlen($next, 'UTF-8') < 6) {
            Response::error('VALIDATION_ERROR', 'Mật khẩu mới phải có ít nhất 6 ký tự.', 422);
        }
        if ($current === $next) {
            Response::error('VALIDATION_ERROR', 'Mật khẩu mới phải khác mật khẩu hiện tại.', 422);
        }

        $pdo = Database::pdo();
        $stmt = $pdo->prepare('SELECT portal_password FROM tbldn1 WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => (int) $dn['id']]);
        $stored = (string) ($stmt->fetchColumn() ?: '');
        if ($stored === '' || !password_verify($current, $stored)) {
            Response::error('INVALID_PASSWORD', 'Mật khẩu hiện tại không đúng.', 422);
        }

        $newHash = password_hash($next, PASSWORD_DEFAULT);
        $pdo->prepare('UPDATE tbldn1 SET portal_password = :p, portal_must_change_password = 0 WHERE id = :id')
            ->execute([':p' => $newHash, ':id' => (int) $dn['id']]);

        AuditLogService::record($request, sprintf('Khách hàng đổi mật khẩu Portal: %s', (string) $dn['portal_username']), 'tbldn1', $pdo);
        Response::ok(['message' => 'Đã đổi mật khẩu thành công. Bạn có thể sử dụng đầy đủ chức năng nộp hồ sơ trực tuyến.']);
    }

    public function logout(Request $request): void
    {
        AuthMiddleware::bootSession();
        unset($_SESSION['portal_dn1_id'], $_SESSION['portal_csrf_token']);
        Response::ok(['message' => 'Đã đăng xuất khỏi Cổng Doanh nghiệp.']);
    }
}
