<?php
declare(strict_types=1);

namespace App\Controllers\Admin;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;
use App\Services\MailerService;
use App\Services\NasApiService;
use App\Services\RequiredFieldValidator;
use PDO;

/**
 * Cấu hình hệ thống số hóa (cnhq_settings + tblcauhinh).
 */
final class SettingsController
{
    public function index(Request $request): void
    {
        $pdo = Database::pdo();

        $rows = $pdo->query('SELECT setting_key, setting_value, value_type, group_name, description, updated_at FROM cnhq_settings ORDER BY group_name, setting_key')->fetchAll();
        $settings = [];
        foreach ($rows as $row) {
            $val = $row['setting_value'];
            if ($row['value_type'] === 'json' && is_string($val)) {
                $decoded = json_decode($val, true);
                if (json_last_error() === JSON_ERROR_NONE) {
                    $val = $decoded;
                }
            } elseif ($row['value_type'] === 'int') {
                $val = (int) $val;
            } elseif ($row['value_type'] === 'decimal') {
                $val = (float) $val;
            } elseif ($row['value_type'] === 'bool') {
                $val = filter_var($val, FILTER_VALIDATE_BOOLEAN);
            }
            $settings[(string) $row['setting_key']] = [
                'value' => $val,
                'value_type' => (string) $row['value_type'],
                'group_name' => (string) $row['group_name'],
                'description' => (string) ($row['description'] ?? ''),
                'updated_at' => $row['updated_at'],
            ];
        }

        // Quyền thao tác ý kiến từ tblcauhinh
        $commentConfig = [
            'id' => 1,
            'them_y_kien' => true,
            'sua_y_kien' => false,
            'xoa_y_kien' => false,
        ];
        $chRow = $pdo->query('SELECT id, them_y_kien, sua_y_kien, xoa_y_kien FROM tblcauhinh ORDER BY id ASC LIMIT 1')->fetch();
        if (is_array($chRow)) {
            $commentConfig = [
                'id' => (int) $chRow['id'],
                'them_y_kien' => (bool) $chRow['them_y_kien'],
                'sua_y_kien' => (bool) $chRow['sua_y_kien'],
                'xoa_y_kien' => (bool) $chRow['xoa_y_kien'],
            ];
        }

        // Danh sách lãnh đạo để chọn người ký (tương tự frmCauHinh)
        $leaders = $pdo->query(
            "SELECT id, hoten, chucdanh, phongban FROM tblcanbo
             WHERE trangthai = 'Enable' AND (phongban LIKE '%Trung tâm%' OR chucdanh LIKE '%Giám đốc%' OR chucdanh LIKE '%Trưởng%')
             ORDER BY hoten ASC"
        )->fetchAll();

        Response::ok([
            'settings' => $settings,
            'comment_config' => $commentConfig,
            'leaders' => $leaders,
            'required_field_catalog' => RequiredFieldValidator::getCatalog(),
        ]);
    }

    public function update(Request $request): void
    {
        /** @var array<string, mixed> $incomingSettings */
        $incomingSettings = (array) $request->input('settings', []);
        $commentConfig = $request->input('comment_config');
        $actorId = (int) ($request->user['id'] ?? 0);

        Database::transaction(static function (PDO $db) use ($request, $incomingSettings, $commentConfig, $actorId): void {
            if (!empty($incomingSettings)) {
                $selType = $db->prepare('SELECT value_type FROM cnhq_settings WHERE setting_key = :k LIMIT 1');
                $upd = $db->prepare(
                    'INSERT INTO cnhq_settings (setting_key, setting_value, value_type, updated_by)
                     VALUES (:k, :v, :t, :by)
                     ON DUPLICATE KEY UPDATE setting_value = VALUES(setting_value), updated_by = VALUES(updated_by)'
                );

                foreach ($incomingSettings as $key => $rawValue) {
                    $cleanKey = trim((string) $key);
                    if ($cleanKey === '' || strlen($cleanKey) > 100) {
                        continue;
                    }
                    if ($cleanKey === 'required_fields_tdnb' && is_array($rawValue)) {
                        $validKeys = RequiredFieldValidator::getValidKeyLabels();
                        $rawValue = array_values(array_unique(array_filter(
                            array_map(static fn ($x): string => trim((string) $x), $rawValue),
                            static fn (string $k): bool => $k !== '' && isset($validKeys[$k])
                        )));
                    }
                    $selType->execute([':k' => $cleanKey]);
                    $type = (string) ($selType->fetchColumn() ?: (is_array($rawValue) ? 'json' : 'string'));

                    if ($type === 'json' || is_array($rawValue)) {
                        $serialized = json_encode($rawValue, JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES) ?: '{}';
                        $type = 'json';
                    } elseif ($type === 'bool') {
                        $serialized = $rawValue ? '1' : '0';
                    } else {
                        $serialized = (string) $rawValue;
                    }

                    $upd->execute([
                        ':k' => $cleanKey,
                        ':v' => $serialized,
                        ':t' => $type,
                        ':by' => $actorId,
                    ]);
                }
            }

            if (is_array($commentConfig)) {
                $them = !empty($commentConfig['them_y_kien']) ? 1 : 0;
                $sua = !empty($commentConfig['sua_y_kien']) ? 1 : 0;
                $xoa = !empty($commentConfig['xoa_y_kien']) ? 1 : 0;

                $existingId = $db->query('SELECT id FROM tblcauhinh ORDER BY id ASC LIMIT 1')->fetchColumn();
                if ($existingId) {
                    $db->prepare('UPDATE tblcauhinh SET them_y_kien = :t, sua_y_kien = :s, xoa_y_kien = :x WHERE id = :id')
                        ->execute([':t' => $them, ':s' => $sua, ':x' => $xoa, ':id' => (int) $existingId]);
                } else {
                    $db->prepare('INSERT INTO tblcauhinh (them_y_kien, sua_y_kien, xoa_y_kien) VALUES (:t, :s, :x)')
                        ->execute([':t' => $them, ':s' => $sua, ':x' => $xoa]);
                }
            }

            AuditLogService::record($request, 'Cập nhật cấu hình hệ thống (cnhq_settings & tblcauhinh)', 'cnhq_settings', $db);
        });

        Response::ok(['message' => 'Đã lưu cấu hình hệ thống thành công.']);
    }

    public function testNasConnection(Request $request): void
    {
        $url = trim((string) $request->input('nas_api_url', ''));
        $folder = trim((string) $request->input('nas_base_folder', '/KIEMDINH/HoSoOnline'));
        $pdo = Database::pdo();
        $nas = $url !== '' ? new NasApiService($url) : NasApiService::fromSettings($pdo);
        $res = $nas->listFolder($folder !== '' ? $folder : '/');
        if (!$res['ok']) {
            Response::error('NAS_CONNECTION_FAILED', (string) ($res['message'] ?? 'Không kết nối được NAS.'), 422);
        }
        Response::ok([
            'items_count' => count($res['items']),
            'message' => sprintf('Kết nối NAS thành công (%d mục trong thư mục "%s").', count($res['items']), $folder),
        ]);
    }

    public function testEmail(Request $request): void
    {
        $to = trim((string) $request->input('to_email', ''));
        if ($to === '' || !filter_var($to, FILTER_VALIDATE_EMAIL)) {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập email người nhận hợp lệ để gửi thử.', 422);
        }
        $pdo = Database::pdo();
        $res = MailerService::sendFromSettings(
            $pdo,
            $to,
            '[TQC - CNHQ] Kiểm tra cấu hình gửi Email hệ thống',
            '<p>Đây là email kiểm tra từ hệ thống Chứng nhận Hợp quy (TQC). Cấu hình SMTP/Email đã hoạt động bình thường.</p>'
        );
        if (!$res['sent']) {
            Response::error('EMAIL_SEND_FAILED', (string) ($res['error'] ?? 'Không gửi được email thử.'), 422);
        }
        Response::ok(['message' => "Đã gửi email kiểm tra thành công tới {$to}."]);
    }
}
