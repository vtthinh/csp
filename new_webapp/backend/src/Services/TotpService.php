<?php
declare(strict_types=1);

namespace App\Services;

use PDO;

/**
 * Dịch vụ xác thực 2FA chuẩn Google Authenticator (TOTP - RFC 6238) thuần PHP 8.1+.
 * - Không cần Composer CLI: tự cài đặt Base32 + HMAC-SHA1 + Backup Codes + đồng bộ giờ chuẩn Internet.
 * - Dùng trực tiếp QrCodeService::generateWithLogo() để tạo ảnh QR nội bộ (không gửi secret ra ngoài).
 */
final class TotpService
{
    private const BASE32_ALPHABET = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567';
    private const STEP_SECONDS = 30;
    private const CLOCK_SYNC_TTL_SECONDS = 21600; // Cache đồng bộ giờ chuẩn 6 tiếng

    public static function generateSecret(int $byteLength = 20): string
    {
        return self::base32Encode(random_bytes(max(16, $byteLength)));
    }

    public static function buildOtpAuthUri(string $accountEmail, string $secret, string $issuer = 'TQC-CNHQ'): string
    {
        $label = rawurlencode($issuer . ':' . trim($accountEmail));
        return sprintf(
            'otpauth://totp/%s?secret=%s&issuer=%s&algorithm=SHA1&digits=6&period=30',
            $label,
            rawurlencode($secret),
            rawurlencode($issuer)
        );
    }

    public static function renderQrDataUrl(string $otpAuthUri): ?string
    {
        $jpeg = QrCodeService::generateWithLogo($otpAuthUri, 300);
        if ($jpeg === null || $jpeg === '') {
            return null;
        }
        return 'data:image/jpeg;base64,' . base64_encode($jpeg);
    }

    /**
     * Đồng bộ độ lệch đồng hồ server so với giờ chuẩn Internet (HTTP Date header, timeout 1.5s).
     * Kết quả được cache vào cnhq_settings trong 6 giờ để không làm chậm đăng nhập hay lỗi khi offline.
     *
     * @return array{offset: int, synced_at: string, internet_reachable: bool}
     */
    public static function syncClockOffsetIfNeeded(PDO $pdo, bool $force = false): array
    {
        $cachedOffset = 0;
        $cachedSyncedAt = '';

        try {
            $stmt = $pdo->query("SELECT setting_key, setting_value FROM cnhq_settings WHERE setting_key IN ('totp_clock_offset_sec', 'totp_clock_synced_at')");
            foreach ($stmt->fetchAll() as $row) {
                if ((string) $row['setting_key'] === 'totp_clock_offset_sec') {
                    $cachedOffset = (int) $row['setting_value'];
                } elseif ((string) $row['setting_key'] === 'totp_clock_synced_at') {
                    $cachedSyncedAt = trim((string) $row['setting_value']);
                }
            }
        } catch (\Throwable) {
        }

        if (!$force && $cachedSyncedAt !== '') {
            $ts = strtotime($cachedSyncedAt);
            if ($ts !== false && (time() - $ts) < self::CLOCK_SYNC_TTL_SECONDS) {
                return ['offset' => $cachedOffset, 'synced_at' => $cachedSyncedAt, 'internet_reachable' => true];
            }
        }

        $remoteTime = self::fetchInternetUtcTimestamp();
        if ($remoteTime === null) {
            return ['offset' => $cachedOffset, 'synced_at' => $cachedSyncedAt, 'internet_reachable' => false];
        }

        $offset = $remoteTime - time();
        if (abs($offset) > 86400) {
            $offset = 0;
        }
        $nowStr = date('Y-m-d H:i:s');

        try {
            $upd = $pdo->prepare(
                "INSERT INTO cnhq_settings (setting_key, setting_value, value_type, group_name)
                 VALUES (:k, :v, :t, 'security')
                 ON DUPLICATE KEY UPDATE setting_value = VALUES(setting_value)"
            );
            $upd->execute([':k' => 'totp_clock_offset_sec', ':v' => (string) $offset, ':t' => 'int']);
            $upd->execute([':k' => 'totp_clock_synced_at', ':v' => $nowStr, ':t' => 'string']);
        } catch (\Throwable) {
        }

        return ['offset' => $offset, 'synced_at' => $nowStr, 'internet_reachable' => true];
    }

    /**
     * Xác thực mã TOTP 6 chữ số (dung sai ±1 khung 30 giây, chống dùng lại mã cũ).
     *
     * @return array{valid: bool, step: ?int}
     */
    public static function verifyCode(
        string $secret,
        string $code,
        ?int $lastUsedStep = null,
        int $clockOffset = 0,
        int $window = 1
    ): array {
        $cleanCode = preg_replace('/[\s\-]/', '', trim($code)) ?? '';
        if (preg_match('/^\d{6}$/', $cleanCode) !== 1 || trim($secret) === '') {
            return ['valid' => false, 'step' => null];
        }

        $currentStep = intdiv(time() + $clockOffset, self::STEP_SECONDS);
        for ($i = -$window; $i <= $window; $i++) {
            $step = $currentStep + $i;
            if ($lastUsedStep !== null && $step <= $lastUsedStep) {
                continue;
            }
            $expected = self::hotp($secret, $step);
            if ($expected !== '' && hash_equals($expected, $cleanCode)) {
                return ['valid' => true, 'step' => $step];
            }
        }

        return ['valid' => false, 'step' => null];
    }

    /**
     * Tạo bộ mã dự phòng dùng 1 lần (khi mất điện thoại).
     *
     * @return array{plain: array<int, string>, hashes: array<int, string>}
     */
    public static function generateBackupCodes(int $count = 6): array
    {
        $plain = [];
        $hashes = [];
        $chars = '23456789ABCDEFGHJKLMNPQRSTUVWXYZ';
        $max = strlen($chars) - 1;

        for ($i = 0; $i < $count; $i++) {
            $code = '';
            for ($j = 0; $j < 8; $j++) {
                $code .= $chars[random_int(0, $max)];
            }
            $formatted = substr($code, 0, 4) . '-' . substr($code, 4, 4);
            $plain[] = $formatted;
            $hashes[] = password_hash($code, PASSWORD_BCRYPT);
        }

        return ['plain' => $plain, 'hashes' => $hashes];
    }

    /**
     * Kiểm tra và tiêu thụ 1 mã dự phòng.
     *
     * @return array{valid: bool, updated_json: ?string}
     */
    public static function verifyAndConsumeBackupCode(string $inputCode, ?string $storedJson): array
    {
        $clean = strtoupper(preg_replace('/[^A-Za-z0-9]/', '', trim($inputCode)) ?? '');
        if ($clean === '' || strlen($clean) !== 8 || !is_string($storedJson) || $storedJson === '') {
            return ['valid' => false, 'updated_json' => $storedJson];
        }

        $hashes = json_decode($storedJson, true);
        if (!is_array($hashes)) {
            return ['valid' => false, 'updated_json' => $storedJson];
        }

        foreach ($hashes as $idx => $hash) {
            if (is_string($hash) && password_verify($clean, $hash)) {
                unset($hashes[$idx]);
                $remaining = array_values($hashes);
                return [
                    'valid' => true,
                    'updated_json' => json_encode($remaining, JSON_UNESCAPED_UNICODE),
                ];
            }
        }

        return ['valid' => false, 'updated_json' => $storedJson];
    }

    public static function countBackupCodes(?string $storedJson): int
    {
        if (!is_string($storedJson) || trim($storedJson) === '') {
            return 0;
        }
        $decoded = json_decode($storedJson, true);
        return is_array($decoded) ? count($decoded) : 0;
    }

    private static function hotp(string $base32Secret, int $counter): string
    {
        $key = self::base32Decode($base32Secret);
        if ($key === '') {
            return '';
        }

        $high = ($counter >> 32) & 0xFFFFFFFF;
        $low = $counter & 0xFFFFFFFF;
        $binaryCounter = pack('N2', $high, $low);
        $hash = hash_hmac('sha1', $binaryCounter, $key, true);

        $offset = ord($hash[19]) & 0x0F;
        $truncated = (
            ((ord($hash[$offset]) & 0x7F) << 24) |
            ((ord($hash[$offset + 1]) & 0xFF) << 16) |
            ((ord($hash[$offset + 2]) & 0xFF) << 8) |
            (ord($hash[$offset + 3]) & 0xFF)
        ) % 1000000;

        return str_pad((string) $truncated, 6, '0', STR_PAD_LEFT);
    }

    private static function base32Encode(string $data): string
    {
        $binary = '';
        foreach (str_split($data) as $ch) {
            $binary .= str_pad(decbin(ord($ch)), 8, '0', STR_PAD_LEFT);
        }
        $out = '';
        foreach (str_split($binary, 5) as $chunk) {
            $chunk = str_pad($chunk, 5, '0', STR_PAD_RIGHT);
            $out .= self::BASE32_ALPHABET[bindec($chunk)];
        }
        return $out;
    }

    private static function base32Decode(string $base32): string
    {
        $clean = strtoupper(preg_replace('/[^A-Z2-7]/', '', $base32) ?? '');
        if ($clean === '') {
            return '';
        }

        $binary = '';
        foreach (str_split($clean) as $ch) {
            $pos = strpos(self::BASE32_ALPHABET, $ch);
            if ($pos === false) {
                continue;
            }
            $binary .= str_pad(decbin($pos), 5, '0', STR_PAD_LEFT);
        }

        $out = '';
        foreach (str_split($binary, 8) as $byte) {
            if (strlen($byte) === 8) {
                $out .= chr((int) bindec($byte));
            }
        }
        return $out;
    }

    private static function fetchInternetUtcTimestamp(): ?int
    {
        if (!function_exists('curl_init')) {
            return null;
        }
        foreach (['https://www.google.com/generate_204', 'https://cloudflare.com/cdn-cgi/trace'] as $url) {
            $ch = curl_init($url);
            if ($ch === false) {
                continue;
            }
            $dateTs = null;
            curl_setopt_array($ch, [
                CURLOPT_NOBODY => true,
                CURLOPT_RETURNTRANSFER => true,
                CURLOPT_CONNECTTIMEOUT_MS => 1200,
                CURLOPT_TIMEOUT_MS => 1500,
                CURLOPT_HEADERFUNCTION => static function ($curl, string $headerLine) use (&$dateTs): int {
                    if (stripos($headerLine, 'Date:') === 0) {
                        $raw = trim(substr($headerLine, 5));
                        $parsed = strtotime($raw);
                        if ($parsed !== false) {
                            $dateTs = $parsed;
                        }
                    }
                    return strlen($headerLine);
                },
            ]);
            curl_exec($ch);
            unset($ch);
            if ($dateTs !== null) {
                return $dateTs;
            }
        }
        return null;
    }
}
