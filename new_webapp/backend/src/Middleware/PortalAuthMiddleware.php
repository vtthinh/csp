<?php
declare(strict_types=1);

namespace App\Middleware;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;

/**
 * Xác thực phiên đăng nhập Cổng Khách hàng (tbldn1) tách biệt với phiên Cán bộ nội bộ.
 */
final class PortalAuthMiddleware
{
    public static function handle(): callable
    {
        return static function (Request $request): void {
            AuthMiddleware::bootSession();

            $dn1Id = (int) ($_SESSION['portal_dn1_id'] ?? 0);
            if ($dn1Id <= 0) {
                Response::error('PORTAL_UNAUTHENTICATED', 'Phiên đăng nhập Cổng Doanh nghiệp đã hết hạn hoặc chưa đăng nhập.', 401);
            }

            $pdo = Database::pdo();
            try {
                $stmt = $pdo->prepare(
                    'SELECT id, don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn,
                            dia_chi_dang_ky_kinh_doanh, dia_chi_en, email_nhan_hoa_don,
                            quoc_gia, quymo, duyet, maquanly,
                            portal_username, portal_email, portal_must_change_password, portal_status
                     FROM tbldn1
                     WHERE id = :id
                     LIMIT 1'
                );
                $stmt->execute([':id' => $dn1Id]);
                $dn = $stmt->fetch();
            } catch (\Throwable) {
                Response::error('MIGRATION_REQUIRED', 'CSDL chưa cập nhật cấu trúc Cổng Khách hàng (09_online_intake_portal.sql).', 500);
            }

            if (!$dn || strcasecmp((string) ($dn['portal_status'] ?? 'Enable'), 'Enable') !== 0) {
                unset($_SESSION['portal_dn1_id'], $_SESSION['portal_csrf_token']);
                Response::error('PORTAL_ACCOUNT_DISABLED', 'Tài khoản doanh nghiệp không tồn tại hoặc đã bị tạm khóa.', 401);
            }

            if ((string) ($dn['duyet'] ?? '') !== 'Đã duyệt') {
                unset($_SESSION['portal_dn1_id'], $_SESSION['portal_csrf_token']);
                Response::error('PORTAL_ENTERPRISE_UNAPPROVED', 'Doanh nghiệp chưa được phê duyệt trên hệ thống.', 403);
            }

            $request->portalEnterprise = [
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
            ];
        };
    }

    public static function csrf(): callable
    {
        return static function (Request $request): void {
            if (in_array($request->method, ['GET', 'HEAD', 'OPTIONS'], true)) {
                return;
            }
            AuthMiddleware::bootSession();
            $sessionToken = (string) ($_SESSION['portal_csrf_token'] ?? '');
            $headerToken = (string) ($request->header('x-portal-csrf-token') ?? $request->header('x-csrf-token') ?? '');
            if ($sessionToken === '' || $headerToken === '' || !hash_equals($sessionToken, $headerToken)) {
                Response::error('CSRF_TOKEN_INVALID', 'Phiên bảo mật Cổng Doanh nghiệp không hợp lệ hoặc đã hết hạn.', 403);
            }
        };
    }

    public static function ensureCsrfToken(): string
    {
        AuthMiddleware::bootSession();
        if (empty($_SESSION['portal_csrf_token']) || !is_string($_SESSION['portal_csrf_token'])) {
            $_SESSION['portal_csrf_token'] = bin2hex(random_bytes(32));
        }
        return $_SESSION['portal_csrf_token'];
    }
}
