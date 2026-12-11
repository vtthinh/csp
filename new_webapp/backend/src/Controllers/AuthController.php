<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Request;
use App\Core\Response;
use App\Services\AuthService;

final class AuthController
{
    public function login(Request $request): void
    {
        $email = (string) $request->input('email', '');
        $password = (string) $request->input('password', '');

        $service = new AuthService();
        $result = $service->login($email, $password, $request);

        if (!$result['ok']) {
            Response::error(
                (string) ($result['code'] ?? 'AUTH_ERROR'),
                (string) ($result['message'] ?? 'Đăng nhập thất bại.'),
                (int) ($result['status'] ?? 401),
                isset($result['details']) && is_array($result['details']) ? $result['details'] : null
            );
        }

        Response::ok($result['data'] ?? []);
    }

    public function me(Request $request): void
    {
        if ($request->user === null) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }

        $service = new AuthService();
        Response::ok($service->getMePayload($request->user));
    }

    public function logout(Request $request): void
    {
        $service = new AuthService();
        $service->logout($request->user ?? [], $request);
        Response::ok(['message' => 'Đã đăng xuất thành công.']);
    }

    public function get2faStatus(Request $request): void
    {
        if ($request->user === null) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }
        Response::ok((new AuthService())->get2faStatus($request->user));
    }

    public function setup2fa(Request $request): void
    {
        if ($request->user === null) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }
        $forceSync = filter_var($request->input('force_sync', false), FILTER_VALIDATE_BOOLEAN);
        $result = (new AuthService())->setup2fa($request->user, $forceSync);
        if (!$result['ok']) {
            Response::error(
                (string) ($result['code'] ?? '2FA_SETUP_ERROR'),
                (string) ($result['message'] ?? 'Không thể khởi tạo mã QR 2FA.'),
                (int) ($result['status'] ?? 400)
            );
        }
        Response::ok($result['data'] ?? []);
    }

    public function enable2fa(Request $request): void
    {
        if ($request->user === null) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }
        $code = (string) $request->input('code', '');
        $result = (new AuthService())->enable2fa($request->user, $code, $request);
        if (!$result['ok']) {
            Response::error(
                (string) ($result['code'] ?? '2FA_ENABLE_ERROR'),
                (string) ($result['message'] ?? 'Không thể kích hoạt 2FA.'),
                (int) ($result['status'] ?? 400)
            );
        }
        Response::ok($result['data'] ?? []);
    }

    public function disable2fa(Request $request): void
    {
        if ($request->user === null) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }
        $password = (string) $request->input('password', '');
        $result = (new AuthService())->disable2fa($request->user, $password, $request);
        if (!$result['ok']) {
            Response::error(
                (string) ($result['code'] ?? '2FA_DISABLE_ERROR'),
                (string) ($result['message'] ?? 'Không thể tắt 2FA.'),
                (int) ($result['status'] ?? 400)
            );
        }
        Response::ok(['totp_enabled' => false, 'message' => 'Đã tắt xác thực 2 bước (2FA).']);
    }

    public function sync2faClock(Request $request): void
    {
        if ($request->user === null) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }
        Response::ok((new AuthService())->sync2faClock());
    }

    public function keepAlive(Request $request): void
    {
        if ($request->user === null) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }
        Response::ok(['status' => 'alive', 'server_time' => date('Y-m-d H:i:s')]);
    }

    public function changePassword(Request $request): void
    {
        if ($request->user === null) {
            Response::error('UNAUTHENTICATED', 'Chưa đăng nhập.', 401);
        }

        $current = (string) $request->input('current_password', '');
        $next = (string) $request->input('new_password', '');
        $confirm = (string) $request->input('confirm_password', '');

        $service = new AuthService();
        $result = $service->changePassword($request->user, $current, $next, $confirm, $request);

        if (!$result['ok']) {
            Response::error(
                (string) ($result['code'] ?? 'CHANGE_PASSWORD_FAILED'),
                (string) ($result['message'] ?? 'Đổi mật khẩu thất bại.'),
                (int) ($result['status'] ?? 422)
            );
        }

        Response::ok(['message' => 'Đổi mật khẩu thành công.']);
    }
}
