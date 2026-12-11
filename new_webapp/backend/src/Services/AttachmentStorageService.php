<?php
declare(strict_types=1);

namespace App\Services;

use PDO;
use RuntimeException;
use ZipArchive;

/**
 * Lưu trữ & kiểm tra nghiêm ngặt tệp đính kèm hồ sơ online:
 * - CHỈ chấp nhận đúng 5 định dạng: jpg, png, pdf, docx, xlsx (kiểm tra cả đuôi file + chữ ký nhị phân/ZIP).
 * - Từ chối tuyệt đối xls, doc, docm, xlsm và mọi định dạng khác.
 * - Tổng dung lượng tối đa mặc định 150 MB / 1 hồ sơ.
 * - Hỗ trợ lưu tại Hosting hoặc NAS (apinas.php) theo cấu hình của Admin.
 */
final class AttachmentStorageService
{
    /** @var array<int, string> */
    public const ALLOWED_EXTENSIONS = ['jpg', 'png', 'pdf', 'docx', 'xlsx'];

    /** @var array<int, string> */
    private const BLOCKED_EXTENSIONS = ['xls', 'doc', 'docm', 'xlsm'];

    private const DEFAULT_MAX_TOTAL_BYTES = 150 * 1024 * 1024; // 150 MB

    /**
     * Đọc cấu hình lưu trữ hiện tại từ cnhq_settings.
     *
     * @return array{mode: string, nas_api_url: string, nas_base_folder: string, max_total_bytes: int}
     */
    public static function loadConfig(PDO $pdo): array
    {
        $cfg = [
            'mode' => 'hosting',
            'nas_api_url' => 'https://vtthinh.io.vn/itqc/modules/apinas.php',
            'nas_base_folder' => '/KIEMDINH/HoSoOnline',
            'max_total_bytes' => self::DEFAULT_MAX_TOTAL_BYTES,
        ];

        try {
            $stmt = $pdo->query(
                "SELECT setting_key, setting_value
                 FROM cnhq_settings
                 WHERE setting_key IN ('online_storage_mode', 'online_nas_api_url', 'online_nas_base_folder', 'online_max_total_mb')"
            );
            foreach ($stmt->fetchAll() as $r) {
                $k = (string) $r['setting_key'];
                $v = trim((string) ($r['setting_value'] ?? ''));
                if ($k === 'online_storage_mode' && in_array(strtolower($v), ['hosting', 'nas'], true)) {
                    $cfg['mode'] = strtolower($v);
                } elseif ($k === 'online_nas_api_url' && $v !== '') {
                    $cfg['nas_api_url'] = $v;
                } elseif ($k === 'online_nas_base_folder' && $v !== '') {
                    $cfg['nas_base_folder'] = '/' . trim($v, '/');
                } elseif ($k === 'online_max_total_mb' && is_numeric($v) && (int) $v > 0) {
                    $cfg['max_total_bytes'] = (int) $v * 1024 * 1024;
                }
            }
        } catch (\Throwable) {
        }

        return $cfg;
    }

    public static function getDossierTotalBytes(PDO $pdo, int $dossierId): int
    {
        $stmt = $pdo->prepare('SELECT COALESCE(SUM(file_size), 0) FROM cnhq_dossier_attachments WHERE dossier_id = :did');
        $stmt->execute([':did' => $dossierId]);
        return (int) $stmt->fetchColumn();
    }

    /**
     * Kiểm tra định dạng nghiêm ngặt: chỉ cho phép jpg, png, pdf, docx, xlsx.
     *
     * @return array{ext: string, mime: string}
     */
    public static function validateUploadedFile(string $tmpPath, string $originalName, int $fileSize): array
    {
        if ($fileSize <= 0 || !is_file($tmpPath)) {
            throw new RuntimeException("File '{$originalName}' bị rỗng hoặc không đọc được.");
        }

        $ext = strtolower(pathinfo($originalName, PATHINFO_EXTENSION));
        if (in_array($ext, self::BLOCKED_EXTENSIONS, true) || !in_array($ext, self::ALLOWED_EXTENSIONS, true)) {
            throw new RuntimeException(
                "File '{$originalName}' không đúng định dạng cho phép. Hệ thống chỉ nhận: .jpg, .png, .pdf, .docx, .xlsx (không nhận .xls, .doc, .docm, .xlsm hoặc định dạng khác)."
            );
        }

        $fh = @fopen($tmpPath, 'rb');
        $head = $fh !== false ? (string) fread($fh, 16) : '';
        if ($fh !== false) {
            fclose($fh);
        }

        $detectedMime = 'application/octet-stream';
        if (function_exists('finfo_open')) {
            $fi = @finfo_open(FILEINFO_MIME_TYPE);
            if ($fi !== false) {
                $m = @finfo_file($fi, $tmpPath);
                if (is_string($m) && $m !== '') {
                    $detectedMime = $m;
                }
                @finfo_close($fi);
            }
        }

        if ($ext === 'jpg') {
            if (!str_starts_with($head, "\xFF\xD8\xFF")) {
                throw new RuntimeException("File '{$originalName}' không phải ảnh JPG hợp lệ.");
            }
            return ['ext' => 'jpg', 'mime' => 'image/jpeg'];
        }

        if ($ext === 'png') {
            if (!str_starts_with($head, "\x89PNG\r\n\x1a\n")) {
                throw new RuntimeException("File '{$originalName}' không phải ảnh PNG hợp lệ.");
            }
            return ['ext' => 'png', 'mime' => 'image/png'];
        }

        if ($ext === 'pdf') {
            if (!str_starts_with(ltrim($head), '%PDF-')) {
                throw new RuntimeException("File '{$originalName}' không phải tài liệu PDF hợp lệ.");
            }
            return ['ext' => 'pdf', 'mime' => 'application/pdf'];
        }

        // DOCX / XLSX phải là OOXML ZIP chuẩn, không chứa macro VBA (.docm/.xlsm đổi đuôi)
        if (!str_starts_with($head, "PK\x03\x04")) {
            throw new RuntimeException("File '{$originalName}' không phải định dạng Office (.docx/.xlsx) hợp lệ.");
        }

        $zip = new ZipArchive();
        if ($zip->open($tmpPath) !== true) {
            throw new RuntimeException("Không thể kiểm tra cấu trúc file '{$originalName}'.");
        }

        try {
            if ($ext === 'docx') {
                if ($zip->locateName('word/document.xml') === false) {
                    throw new RuntimeException("File '{$originalName}' không phải tài liệu Word (.docx) hợp lệ.");
                }
                if ($zip->locateName('word/vbaProject.bin') !== false) {
                    throw new RuntimeException("File '{$originalName}' chứa macro VBA (.docm) nên không được chấp nhận.");
                }
                return ['ext' => 'docx', 'mime' => 'application/vnd.openxmlformats-officedocument.wordprocessingml.document'];
            }

            if ($zip->locateName('xl/workbook.xml') === false) {
                throw new RuntimeException("File '{$originalName}' không phải bảng tính Excel (.xlsx) hợp lệ.");
            }
            if ($zip->locateName('xl/vbaProject.bin') !== false) {
                throw new RuntimeException("File '{$originalName}' chứa macro VBA (.xlsm) nên không được chấp nhận.");
            }
            return ['ext' => 'xlsx', 'mime' => 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'];
        } finally {
            $zip->close();
        }
    }

    /**
     * Lưu một tệp đính kèm vào Hosting hoặc NAS và ghi bản ghi vào cnhq_dossier_attachments.
     *
     * @return array<string, mixed>
     */
    public static function storeUploadedFile(
        PDO $pdo,
        int $dossierId,
        string $tmpPath,
        string $originalName,
        int $fileSize,
        string $uploadedByType,
        int $uploadedById,
        string $docCategory = 'HoSoKemTheo'
    ): array {
        $checked = self::validateUploadedFile($tmpPath, $originalName, $fileSize);
        $cfg = self::loadConfig($pdo);

        $currentTotal = self::getDossierTotalBytes($pdo, $dossierId);
        if (($currentTotal + $fileSize) > $cfg['max_total_bytes']) {
            $maxMb = (int) round($cfg['max_total_bytes'] / (1024 * 1024));
            $remainMb = max(0, round(($cfg['max_total_bytes'] - $currentTotal) / (1024 * 1024), 2));
            throw new RuntimeException(
                sprintf('Tổng dung lượng tệp đính kèm vượt quá giới hạn %d MB/hồ sơ (còn trống %.2f MB).', $maxMb, $remainMb)
            );
        }

        $safeBase = self::sanitizeFilename(pathinfo($originalName, PATHINFO_FILENAME));
        $uniqueName = date('His') . '_' . substr(bin2hex(random_bytes(4)), 0, 6) . '_' . $safeBase . '.' . $checked['ext'];
        $meta = self::resolveDossierFolderMeta($pdo, $dossierId);
        $year = $meta['year'];
        $folderName = $meta['folder'];

        $driver = $cfg['mode'];
        if ($driver === 'nas') {
            $nas = new NasApiService($cfg['nas_api_url']);
            $destFolder = rtrim($cfg['nas_base_folder'], '/') . "/{$year}/{$folderName}";
            $upRes = $nas->uploadFile($tmpPath, $uniqueName, $destFolder);
            if (!$upRes['ok']) {
                throw new RuntimeException('Không lưu được file lên NAS: ' . ($upRes['message'] ?? 'Lỗi không xác định'));
            }
            $storagePath = $upRes['nas_path'];
        } else {
            $relPath = "{$year}/{$folderName}/{$uniqueName}";
            $absDir = self::hostingBaseDir() . "/{$year}/{$folderName}";
            if (!is_dir($absDir) && !@mkdir($absDir, 0775, true) && !is_dir($absDir)) {
                throw new RuntimeException('Không thể tạo thư mục lưu trữ trên Hosting.');
            }
            $absTarget = self::hostingBaseDir() . '/' . $relPath;
            $moved = is_uploaded_file($tmpPath) ? @move_uploaded_file($tmpPath, $absTarget) : @copy($tmpPath, $absTarget);
            if (!$moved || !is_file($absTarget)) {
                throw new RuntimeException('Không thể ghi tệp đính kèm lên Hosting.');
            }
            $storagePath = $relPath;
        }

        $ins = $pdo->prepare(
            'INSERT INTO cnhq_dossier_attachments (
                dossier_id, uploaded_by_type, uploaded_by_id, original_name,
                file_ext, mime_type, file_size, storage_driver, storage_path, doc_category
             ) VALUES (:did, :utype, :uid, :oname, :ext, :mime, :sz, :drv, :spath, :cat)'
        );
        $ins->execute([
            ':did' => $dossierId,
            ':utype' => $uploadedByType === 'STAFF' ? 'STAFF' : 'PORTAL',
            ':uid' => $uploadedById > 0 ? $uploadedById : null,
            ':oname' => mb_substr($originalName, 0, 250, 'UTF-8'),
            ':ext' => $checked['ext'],
            ':mime' => $checked['mime'],
            ':sz' => $fileSize,
            ':drv' => $driver,
            ':spath' => $storagePath,
            ':cat' => $docCategory,
        ]);

        $attId = (int) $pdo->lastInsertId();
        $rowStmt = $pdo->prepare('SELECT * FROM cnhq_dossier_attachments WHERE id = :id LIMIT 1');
        $rowStmt->execute([':id' => $attId]);
        return $rowStmt->fetch() ?: [];
    }

    /** @param array<string, mixed> $attRow */
    public static function readAttachmentBytes(PDO $pdo, array $attRow): string
    {
        $driver = (string) ($attRow['storage_driver'] ?? 'hosting');
        $path = (string) ($attRow['storage_path'] ?? '');
        if ($path === '') {
            throw new RuntimeException('Đường dẫn tệp không hợp lệ.');
        }

        if ($driver === 'nas') {
            $nas = NasApiService::fromSettings($pdo);
            return $nas->downloadBytes($path);
        }

        $cleanRel = str_replace('..', '', ltrim($path, '/'));
        $absPath = self::hostingBaseDir() . '/' . $cleanRel;
        if (!is_file($absPath)) {
            throw new RuntimeException('Không tìm thấy tệp đính kèm trên Hosting.');
        }
        $bytes = @file_get_contents($absPath);
        if (!is_string($bytes)) {
            throw new RuntimeException('Không đọc được tệp đính kèm trên Hosting.');
        }
        return $bytes;
    }

    /** @param array<string, mixed> $attRow */
    public static function deleteAttachment(PDO $pdo, array $attRow): void
    {
        $driver = (string) ($attRow['storage_driver'] ?? 'hosting');
        $path = (string) ($attRow['storage_path'] ?? '');

        if ($path !== '') {
            if ($driver === 'nas') {
                $nas = NasApiService::fromSettings($pdo);
                $nas->deletePath($path);
            } else {
                $cleanRel = str_replace('..', '', ltrim($path, '/'));
                $absPath = self::hostingBaseDir() . '/' . $cleanRel;
                if (is_file($absPath)) {
                    @unlink($absPath);
                }
            }
        }

        $pdo->prepare('DELETE FROM cnhq_dossier_attachments WHERE id = :id')
            ->execute([':id' => (int) ($attRow['id'] ?? 0)]);
    }

    /**
     * Chuyển tệp đính kèm từ thư mục tạm (ONL-... hoặc HS_...) sang thư mục theo Số hồ sơ chính thức (VD: 0002_2026_MB).
     */
    public static function relocateDossierAttachments(PDO $pdo, int $dossierId, string $officialSoHoSo): void
    {
        $stmt = $pdo->prepare('SELECT * FROM cnhq_dossier_attachments WHERE dossier_id = :did ORDER BY id ASC');
        $stmt->execute([':did' => $dossierId]);
        $rows = $stmt->fetchAll();
        if (empty($rows)) {
            return;
        }

        $cfg = self::loadConfig($pdo);
        $targetFolder = self::folderNameFromSoHoSo($officialSoHoSo, $dossierId);
        $defaultYear = preg_match('/\/(\d{4})\//', $officialSoHoSo, $ym) === 1 ? $ym[1] : date('Y');

        $nas = null;
        $oldNasDirs = [];
        $updStmt = $pdo->prepare('UPDATE cnhq_dossier_attachments SET storage_path = :p WHERE id = :id');

        foreach ($rows as $att) {
            $driver = (string) ($att['storage_driver'] ?? 'hosting');
            $oldPath = (string) ($att['storage_path'] ?? '');
            if ($oldPath === '') {
                continue;
            }
            $fileName = basename($oldPath);
            if ($fileName === '') {
                continue;
            }

            $year = preg_match('#(?:^|/)(\d{4})/#', $oldPath, $m) === 1 ? $m[1] : $defaultYear;

            if ($driver === 'nas') {
                try {
                    if ($nas === null) {
                        $nas = new NasApiService($cfg['nas_api_url']);
                    }
                    $oldDir = rtrim(dirname($oldPath), '/');
                    $destFolder = rtrim($cfg['nas_base_folder'], '/') . "/{$year}/{$targetFolder}";
                    if ($oldDir === $destFolder) {
                        continue;
                    }

                    $bytes = $nas->downloadBytes($oldPath);
                    $tmpFile = tempnam(sys_get_temp_dir(), 'nas_mv_');
                    if ($tmpFile === false) {
                        continue;
                    }
                    try {
                        file_put_contents($tmpFile, $bytes);
                        $up = $nas->uploadFile($tmpFile, $fileName, $destFolder);
                        if (!empty($up['ok']) && !empty($up['nas_path'])) {
                            $updStmt->execute([':p' => $up['nas_path'], ':id' => (int) $att['id']]);
                            $nas->deletePath($oldPath);
                            $oldNasDirs[$oldDir] = true;
                        }
                    } finally {
                        @unlink($tmpFile);
                    }
                } catch (\Throwable) {
                    // Giữ nguyên storage_path cũ nếu NAS tạm lỗi, không làm mất tệp
                }
            } else {
                $cleanRel = str_replace('..', '', ltrim($oldPath, '/'));
                $targetRel = "{$year}/{$targetFolder}/{$fileName}";
                if ($cleanRel === $targetRel) {
                    continue;
                }
                $srcAbs = self::hostingBaseDir() . '/' . $cleanRel;
                if (!is_file($srcAbs)) {
                    continue;
                }
                $dstDir = self::hostingBaseDir() . "/{$year}/{$targetFolder}";
                if (!is_dir($dstDir)) {
                    @mkdir($dstDir, 0775, true);
                }
                $dstAbs = self::hostingBaseDir() . '/' . $targetRel;
                if (@rename($srcAbs, $dstAbs) || (@copy($srcAbs, $dstAbs) && @unlink($srcAbs))) {
                    $updStmt->execute([':p' => $targetRel, ':id' => (int) $att['id']]);
                    $oldAbsDir = dirname($srcAbs);
                    if (is_dir($oldAbsDir)) {
                        @rmdir($oldAbsDir);
                    }
                }
            }
        }

        if ($nas !== null) {
            foreach (array_keys($oldNasDirs) as $oldDir) {
                if ($oldDir === '' || $oldDir === rtrim($cfg['nas_base_folder'], '/')) {
                    continue;
                }
                try {
                    $listed = $nas->listFolder($oldDir);
                    if (!empty($listed['ok']) && empty($listed['items'])) {
                        $nas->deletePath($oldDir);
                    }
                } catch (\Throwable) {
                }
            }
        }
    }

    public static function folderNameFromSoHoSo(string $soHoSo, int $dossierId): string
    {
        $clean = preg_replace('/[^A-Za-z0-9_-]+/', '_', trim($soHoSo)) ?? '';
        $clean = trim($clean, '_-');
        return $clean !== '' ? $clean : 'HS_' . $dossierId;
    }

    /** @return array{year: string, folder: string} */
    private static function resolveDossierFolderMeta(PDO $pdo, int $dossierId): array
    {
        $stmt = $pdo->prepare('SELECT so_ho_so, ngay_dang_ky FROM cnhq_dossiers WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $dossierId]);
        $row = $stmt->fetch() ?: [];

        $soHoSo = (string) ($row['so_ho_so'] ?? '');
        $ngayDk = (string) ($row['ngay_dang_ky'] ?? '');
        $year = date('Y');
        if (preg_match('/^(\d{4})-/', $ngayDk, $m) === 1) {
            $year = $m[1];
        } elseif (preg_match('/\/(\d{4})\//', $soHoSo, $m) === 1) {
            $year = $m[1];
        }

        return [
            'year' => $year,
            'folder' => self::folderNameFromSoHoSo($soHoSo, $dossierId),
        ];
    }

    private static function hostingBaseDir(): string
    {
        $dir = dirname(__DIR__, 2) . '/storage/online_attachments';
        if (!is_dir($dir)) {
            @mkdir($dir, 0775, true);
        }
        $htaccess = $dir . '/.htaccess';
        if (!is_file($htaccess)) {
            @file_put_contents($htaccess, "Order deny,allow\nDeny from all\n");
        }
        return $dir;
    }

    private static function sanitizeFilename(string $name): string
    {
        $clean = preg_replace('/[^\p{L}\p{N}._-]+/u', '_', trim($name)) ?? 'file';
        $clean = trim($clean, '_.-');
        return mb_substr($clean !== '' ? $clean : 'file', 0, 80, 'UTF-8');
    }
}
