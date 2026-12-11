<?php
declare(strict_types=1);

namespace App\Core;

final class Response
{
    /**
     * @param mixed $data
     * @param array<string, mixed>|null $meta
     */
    public static function ok(mixed $data = null, ?array $meta = null, int $status = 200): never
    {
        $payload = [
            'success' => true,
            'data' => $data,
        ];
        if ($meta !== null) {
            $payload['meta'] = $meta;
        }
        self::sendJson($payload, $status);
    }

    /**
     * @param array<string, mixed>|null $details
     */
    public static function error(string $code, string $message, int $status = 400, ?array $details = null): never
    {
        $error = [
            'code' => $code,
            'message' => $message,
        ];
        if ($details !== null) {
            $error['details'] = $details;
        }
        self::sendJson([
            'success' => false,
            'error' => $error,
        ], $status);
    }

    /** @param array<string, mixed> $payload */
    private static function sendJson(array $payload, int $status): never
    {
        http_response_code($status);
        header('Content-Type: application/json; charset=utf-8');
        header('X-Content-Type-Options: nosniff');
        header('X-Frame-Options: SAMEORIGIN');
        $json = json_encode(
            $payload,
            JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES | JSON_INVALID_UTF8_SUBSTITUTE
        );
        echo $json !== false ? $json : '{"success":false,"error":{"code":"JSON_ENCODE_ERROR","message":"Lỗi mã hóa dữ liệu JSON."}}';
        exit;
    }
}
