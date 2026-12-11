<?php
declare(strict_types=1);

namespace App\Middleware;

use App\Core\Request;
use App\Core\Response;

/**
 * Chống giả mạo yêu cầu liên trang (CSRF) cho mọi method ghi dữ liệu.
 */
final class CsrfMiddleware
{
    public static function handle(): callable
    {
        return static function (Request $request): void {
            if (in_array($request->method, ['GET', 'HEAD', 'OPTIONS'], true)) {
                return;
            }

            AuthMiddleware::bootSession();
            $sessionToken = $_SESSION['csrf_token'] ?? '';
            $headerToken = (string) ($request->header('x-csrf-token') ?? '');

            if (!is_string($sessionToken) || $sessionToken === '' || $headerToken === '' || !hash_equals($sessionToken, $headerToken)) {
                Response::error('CSRF_TOKEN_INVALID', 'Mã bảo mật CSRF không hợp lệ hoặc phiên đã hết hạn. Vui lòng tải lại trang.', 403);
            }
        };
    }
}
