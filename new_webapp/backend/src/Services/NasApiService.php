<?php
declare(strict_types=1);

namespace App\Services;

use CURLFile;
use PDO;
use RuntimeException;

/**
 * Kết nối NAS qua Gateway HTTP (tương thích 100% NasApiClient.vb & NasHelper.vb -> apinas.php).
 */
final class NasApiService
{
    private string $baseUrl;

    public function __construct(?string $baseUrl = null)
    {
        $url = trim((string) $baseUrl);
        $this->baseUrl = $url !== '' ? $url : 'https://vtthinh.io.vn/itqc/modules/apinas.php';
    }

    public static function fromSettings(PDO $pdo): self
    {
        $url = '';
        try {
            $stmt = $pdo->prepare("SELECT setting_value FROM cnhq_settings WHERE setting_key = 'online_nas_api_url' LIMIT 1");
            $stmt->execute();
            $url = trim((string) ($stmt->fetchColumn() ?: ''));
        } catch (\Throwable) {
        }
        return new self($url !== '' ? $url : null);
    }

    /**
     * Liệt kê thư mục trên NAS (`action=nas_list_folder`).
     *
     * @return array{ok: bool, items: array<int, array<string, mixed>>, message?: string}
     */
    public function listFolder(string $folderPath): array
    {
        if (!function_exists('curl_init')) {
            return ['ok' => false, 'items' => [], 'message' => 'Máy chủ PHP chưa bật extension cURL để kết nối NAS.'];
        }

        $ch = curl_init($this->baseUrl);
        if ($ch === false) {
            return ['ok' => false, 'items' => [], 'message' => 'Không khởi tạo được cURL.'];
        }

        curl_setopt_array($ch, [
            CURLOPT_POST => true,
            CURLOPT_POSTFIELDS => http_build_query([
                'action' => 'nas_list_folder',
                'folder_path' => $folderPath,
            ]),
            CURLOPT_RETURNTRANSFER => true,
            CURLOPT_FOLLOWLOCATION => true,
            CURLOPT_POSTREDIR => defined('CURL_REDIR_POST_ALL') ? CURL_REDIR_POST_ALL : 7,
            CURLOPT_TIMEOUT => 15,
            CURLOPT_CONNECTTIMEOUT => 8,
            CURLOPT_SSL_VERIFYPEER => false,
            CURLOPT_SSL_VERIFYHOST => 0,
            CURLOPT_USERAGENT => 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/128.0.0.0 Safari/537.36',
        ]);

        $raw = curl_exec($ch);
        $err = curl_error($ch);
        $httpCode = (int) curl_getinfo($ch, CURLINFO_HTTP_CODE);
        unset($ch);

        if (!is_string($raw) || $raw === '') {
            return ['ok' => false, 'items' => [], 'message' => 'Không kết nối được NAS: ' . ($err ?: "HTTP {$httpCode}")];
        }

        $trimmed = ltrim($raw, "\xEF\xBB\xBF \t\r\n");
        if (str_starts_with($trimmed, '<')) {
            return ['ok' => false, 'items' => [], 'message' => 'NAS Gateway phản hồi HTML thay vì JSON (kiểm tra lại URL apinas.php).'];
        }

        $json = json_decode($trimmed, true);
        if (!is_array($json)) {
            return ['ok' => false, 'items' => [], 'message' => 'Phản hồi JSON từ NAS không hợp lệ.'];
        }

        if (($json['status'] ?? '') !== 'success') {
            return ['ok' => false, 'items' => [], 'message' => (string) ($json['message'] ?? 'Lỗi truy vấn thư mục NAS.')];
        }

        return [
            'ok' => true,
            'items' => is_array($json['data'] ?? null) ? $json['data'] : [],
        ];
    }

    /**
     * Upload file từ đường dẫn tạm lên NAS (`action=nas_upload_file`, khớp NasApiClient.vb).
     *
     * @return array{ok: bool, nas_path: string, message?: string}
     */
    public function uploadFile(string $localPath, string $originalName, string $destFolder): array
    {
        if (!function_exists('curl_init')) {
            throw new RuntimeException('Máy chủ PHP chưa bật extension cURL để tải tệp lên NAS.');
        }

        $destFolder = '/' . trim($destFolder, '/');
        if ($destFolder === '/') {
            $destFolder = '/KIEMDINH/HoSoOnline';
        }

        $ch = curl_init($this->baseUrl);
        if ($ch === false) {
            throw new RuntimeException('Không khởi tạo được kết nối cURL tới NAS.');
        }

        $cfile = new CURLFile($localPath, 'application/octet-stream', $originalName);

        curl_setopt_array($ch, [
            CURLOPT_POST => true,
            CURLOPT_POSTFIELDS => [
                'action' => 'nas_upload_file',
                'dest_path' => $destFolder,
                'file' => $cfile,
            ],
            CURLOPT_RETURNTRANSFER => true,
            CURLOPT_FOLLOWLOCATION => true,
            CURLOPT_POSTREDIR => defined('CURL_REDIR_POST_ALL') ? CURL_REDIR_POST_ALL : 7,
            CURLOPT_TIMEOUT => 300,
            CURLOPT_CONNECTTIMEOUT => 15,
            CURLOPT_SSL_VERIFYPEER => false,
            CURLOPT_SSL_VERIFYHOST => 0,
            CURLOPT_USERAGENT => 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/128.0.0.0 Safari/537.36',
        ]);

        $raw = curl_exec($ch);
        $err = curl_error($ch);
        $httpCode = (int) curl_getinfo($ch, CURLINFO_HTTP_CODE);
        unset($ch);

        if (!is_string($raw) || $raw === '') {
            return ['ok' => false, 'nas_path' => '', 'message' => 'Lỗi kết nối khi gửi tệp lên NAS: ' . ($err ?: "HTTP {$httpCode}")];
        }

        $trimmed = ltrim($raw, "\xEF\xBB\xBF \t\r\n");
        $json = json_decode($trimmed, true);
        if (!is_array($json)) {
            return ['ok' => false, 'nas_path' => '', 'message' => 'NAS phản hồi không phải JSON hợp lệ: ' . mb_substr(strip_tags($raw), 0, 200)];
        }

        if (($json['status'] ?? '') === 'success') {
            $returnedPath = trim((string) ($json['path'] ?? ($json['data']['path'] ?? '')));
            $finalPath = $returnedPath !== '' ? $returnedPath : (rtrim($destFolder, '/') . '/' . $originalName);
            return ['ok' => true, 'nas_path' => $finalPath];
        }

        $code = (string) ($json['code'] ?? '');
        $msg = trim((string) ($json['message'] ?? ''));
        return [
            'ok' => false,
            'nas_path' => '',
            'message' => $msg !== '' ? $msg : "NAS từ chối upload (mã {$code}).",
        ];
    }

    /**
     * Tải nội dung nhị phân của file trên NAS (`action=nas_download_file`, khớp NasApiClient.vb).
     */
    public function downloadBytes(string $nasFilePath): string
    {
        if (!function_exists('curl_init')) {
            throw new RuntimeException('Máy chủ PHP chưa bật extension cURL.');
        }

        $ch = curl_init($this->baseUrl);
        if ($ch === false) {
            throw new RuntimeException('Không khởi tạo được kết nối tới NAS.');
        }

        curl_setopt_array($ch, [
            CURLOPT_POST => true,
            CURLOPT_POSTFIELDS => http_build_query([
                'action' => 'nas_download_file',
                'file_path' => $nasFilePath,
            ]),
            CURLOPT_RETURNTRANSFER => true,
            CURLOPT_FOLLOWLOCATION => true,
            CURLOPT_POSTREDIR => defined('CURL_REDIR_POST_ALL') ? CURL_REDIR_POST_ALL : 7,
            CURLOPT_TIMEOUT => 300,
            CURLOPT_CONNECTTIMEOUT => 15,
            CURLOPT_SSL_VERIFYPEER => false,
            CURLOPT_SSL_VERIFYHOST => 0,
            CURLOPT_USERAGENT => 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/128.0.0.0 Safari/537.36',
        ]);

        $bytes = curl_exec($ch);
        $err = curl_error($ch);
        $httpCode = (int) curl_getinfo($ch, CURLINFO_HTTP_CODE);
        unset($ch);

        if (!is_string($bytes) || $httpCode >= 400) {
            throw new RuntimeException('Không tải được file từ NAS: ' . ($err ?: "HTTP {$httpCode}"));
        }

        if (strlen($bytes) < 800 && str_starts_with(ltrim($bytes), '{')) {
            $decoded = json_decode($bytes, true);
            if (is_array($decoded) && (($decoded['status'] ?? '') === 'error' || !empty($decoded['error']))) {
                throw new RuntimeException('NAS báo lỗi đọc file: ' . (string) ($decoded['message'] ?? $decoded['error'] ?? $bytes));
            }
        }

        return $bytes;
    }

    /**
     * Xóa file trên NAS (`action=nas_delete_path`, khớp NasApiClient.vb).
     *
     * @return array{ok: bool, message: string}
     */
    public function deletePath(string $nasFilePath): array
    {
        if (!function_exists('curl_init')) {
            return ['ok' => false, 'message' => 'Chưa bật cURL.'];
        }

        $ch = curl_init($this->baseUrl);
        if ($ch === false) {
            return ['ok' => false, 'message' => 'Không khởi tạo được cURL.'];
        }

        curl_setopt_array($ch, [
            CURLOPT_POST => true,
            CURLOPT_POSTFIELDS => http_build_query([
                'action' => 'nas_delete_path',
                'path' => $nasFilePath,
            ]),
            CURLOPT_RETURNTRANSFER => true,
            CURLOPT_FOLLOWLOCATION => true,
            CURLOPT_POSTREDIR => defined('CURL_REDIR_POST_ALL') ? CURL_REDIR_POST_ALL : 7,
            CURLOPT_TIMEOUT => 30,
            CURLOPT_SSL_VERIFYPEER => false,
            CURLOPT_SSL_VERIFYHOST => 0,
            CURLOPT_USERAGENT => 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/128.0.0.0 Safari/537.36',
        ]);

        $raw = curl_exec($ch);
        unset($ch);

        if (!is_string($raw) || $raw === '') {
            return ['ok' => false, 'message' => 'Không nhận được phản hồi khi xóa file trên NAS.'];
        }
        $json = json_decode(ltrim($raw, "\xEF\xBB\xBF \t\r\n"), true);
        if (is_array($json) && ($json['status'] ?? '') === 'success') {
            return ['ok' => true, 'message' => 'Đã xóa trên NAS.'];
        }
        return ['ok' => false, 'message' => (string) ($json['message'] ?? 'Không xóa được file trên NAS.')];
    }
}
