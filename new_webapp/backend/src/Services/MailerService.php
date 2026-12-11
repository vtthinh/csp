<?php
declare(strict_types=1);

namespace App\Services;

use PDO;

/**
 * Gửi email thông báo thuần PHP 8.1+ (không dùng Composer):
 * - Hỗ trợ SMTP AUTH LOGIN / PLAIN (STARTTLS cổng 587, SSL cổng 465, hoặc không mã hóa).
 * - Hỗ trợ fallback hàm mail() của PHP nếu cấu hình mail_transport = php_mail.
 */
final class MailerService
{
    /**
     * @return array{sent: bool, error: ?string}
     */
    public static function sendFromSettings(PDO $pdo, string $toEmail, string $subject, string $htmlBody): array
    {
        $to = trim($toEmail);
        if ($to === '' || !filter_var($to, FILTER_VALIDATE_EMAIL)) {
            return ['sent' => false, 'error' => 'Địa chỉ email người nhận không hợp lệ hoặc bị trống.'];
        }

        $cfg = self::loadMailSettings($pdo);
        $fromEmail = $cfg['mail_from_address'] !== '' ? $cfg['mail_from_address'] : $cfg['smtp_username'];
        if ($fromEmail === '' || !filter_var($fromEmail, FILTER_VALIDATE_EMAIL)) {
            $fromEmail = 'no-reply@' . ($_SERVER['HTTP_HOST'] ?? 'localhost');
        }
        $fromName = $cfg['mail_from_name'] !== '' ? $cfg['mail_from_name'] : 'Trung tâm TQC - Hệ thống CNHQ';

        if ($cfg['mail_transport'] === 'php_mail') {
            return self::sendWithPhpMail($to, $fromEmail, $fromName, $subject, $htmlBody);
        }

        if ($cfg['smtp_host'] === '') {
            return ['sent' => false, 'error' => 'Hệ thống chưa cấu hình máy chủ SMTP trong Cấu hình hệ thống.'];
        }

        try {
            self::sendSmtp($cfg, $to, $fromEmail, $fromName, $subject, $htmlBody);
            return ['sent' => true, 'error' => null];
        } catch (\Throwable $e) {
            return ['sent' => false, 'error' => $e->getMessage()];
        }
    }

    /**
     * @return array{
     *   mail_transport: string,
     *   smtp_host: string,
     *   smtp_port: int,
     *   smtp_encryption: string,
     *   smtp_username: string,
     *   smtp_password: string,
     *   mail_from_address: string,
     *   mail_from_name: string
     * }
     */
    public static function loadMailSettings(PDO $pdo): array
    {
        $cfg = [
            'mail_transport' => 'smtp',
            'smtp_host' => '',
            'smtp_port' => 587,
            'smtp_encryption' => 'tls',
            'smtp_username' => '',
            'smtp_password' => '',
            'mail_from_address' => '',
            'mail_from_name' => 'Trung tâm TQC - Hệ thống CNHQ',
        ];

        try {
            $rows = $pdo->query(
                "SELECT setting_key, setting_value
                 FROM cnhq_settings
                 WHERE setting_key IN ('mail_transport','smtp_host','smtp_port','smtp_encryption','smtp_username','smtp_password','mail_from_address','mail_from_name')"
            )->fetchAll();
            foreach ($rows as $r) {
                $k = (string) $r['setting_key'];
                $v = trim((string) ($r['setting_value'] ?? ''));
                if ($k === 'smtp_port') {
                    $cfg[$k] = max(1, (int) $v);
                } elseif (array_key_exists($k, $cfg)) {
                    $cfg[$k] = $v;
                }
            }
        } catch (\Throwable) {
        }

        return $cfg;
    }

    /** @return array{sent: bool, error: ?string} */
    private static function sendWithPhpMail(string $to, string $fromEmail, string $fromName, string $subject, string $htmlBody): array
    {
        $encodedSubject = '=?UTF-8?B?' . base64_encode($subject) . '?=';
        $encodedFrom = '=?UTF-8?B?' . base64_encode($fromName) . "?= <{$fromEmail}>";
        $headers = [
            'MIME-Version: 1.0',
            'Content-type: text/html; charset=UTF-8',
            'From: ' . $encodedFrom,
            'Content-Transfer-Encoding: base64',
        ];

        $ok = @mail($to, $encodedSubject, chunk_split(base64_encode($htmlBody)), implode("\r\n", $headers));
        return $ok
            ? ['sent' => true, 'error' => null]
            : ['sent' => false, 'error' => 'Hàm mail() của PHP trên hosting không gửi được email.'];
    }

    /** @param array<string, mixed> $cfg */
    private static function sendSmtp(array $cfg, string $to, string $fromEmail, string $fromName, string $subject, string $htmlBody): void
    {
        $host = (string) $cfg['smtp_host'];
        $port = (int) $cfg['smtp_port'];
        $enc = strtolower((string) $cfg['smtp_encryption']);
        $remote = ($enc === 'ssl' ? 'ssl://' : 'tcp://') . $host . ':' . $port;

        $ctx = stream_context_create([
            'ssl' => [
                'verify_peer' => false,
                'verify_peer_name' => false,
                'allow_self_signed' => true,
            ],
        ]);

        $fp = @stream_socket_client($remote, $errno, $errstr, 15, STREAM_CLIENT_CONNECT, $ctx);
        if (!is_resource($fp)) {
            throw new \RuntimeException("Không kết nối được SMTP {$host}:{$port} ({$errstr}).");
        }
        stream_set_timeout($fp, 15);

        try {
            self::expect($fp, 220);
            $ehloHost = $_SERVER['HTTP_HOST'] ?? 'localhost';
            self::command($fp, "EHLO {$ehloHost}", 250);

            if ($enc === 'tls') {
                self::command($fp, 'STARTTLS', 220);
                if (!@stream_socket_enable_crypto($fp, true, STREAM_CRYPTO_METHOD_TLS_CLIENT)) {
                    throw new \RuntimeException('Không bật được kết nối bảo mật STARTTLS.');
                }
                self::command($fp, "EHLO {$ehloHost}", 250);
            }

            $user = (string) $cfg['smtp_username'];
            $pass = (string) $cfg['smtp_password'];
            if ($user !== '') {
                self::command($fp, 'AUTH LOGIN', 334);
                self::command($fp, base64_encode($user), 334);
                self::command($fp, base64_encode($pass), 235);
            }

            self::command($fp, "MAIL FROM:<{$fromEmail}>", 250);
            self::command($fp, "RCPT TO:<{$to}>", [250, 251]);
            self::command($fp, 'DATA', 354);

            $encodedSubject = '=?UTF-8?B?' . base64_encode($subject) . '?=';
            $encodedFrom = '=?UTF-8?B?' . base64_encode($fromName) . "?= <{$fromEmail}>";
            $msgId = '<' . bin2hex(random_bytes(8)) . '@' . preg_replace('/[^a-zA-Z0-9.-]/', '', $ehloHost) . '>';

            $rawMsg = "Date: " . date('r') . "\r\n"
                . "Message-ID: {$msgId}\r\n"
                . "From: {$encodedFrom}\r\n"
                . "To: <{$to}>\r\n"
                . "Subject: {$encodedSubject}\r\n"
                . "MIME-Version: 1.0\r\n"
                . "Content-Type: text/html; charset=UTF-8\r\n"
                . "Content-Transfer-Encoding: base64\r\n\r\n"
                . chunk_split(base64_encode($htmlBody))
                . "\r\n.";

            self::command($fp, $rawMsg, 250);
            @fwrite($fp, "QUIT\r\n");
        } finally {
            @fclose($fp);
        }
    }

    /** @param resource $fp @param int|array<int, int> $expected */
    private static function command($fp, string $cmd, int|array $expected): void
    {
        fwrite($fp, $cmd . "\r\n");
        self::expect($fp, $expected);
    }

    /** @param resource $fp @param int|array<int, int> $expected */
    private static function expect($fp, int|array $expected): void
    {
        $codes = is_array($expected) ? $expected : [$expected];
        $full = '';
        while (($line = fgets($fp, 1024)) !== false) {
            $full .= $line;
            if (strlen($line) < 4 || $line[3] === ' ') {
                break;
            }
        }
        $code = (int) substr(trim($full), 0, 3);
        if (!in_array($code, $codes, true)) {
            throw new \RuntimeException('SMTP trả về lỗi: ' . trim($full));
        }
    }
}
