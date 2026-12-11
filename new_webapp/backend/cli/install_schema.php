<?php
declare(strict_types=1);

/**
 * Tiện ích CLI chạy trực tiếp 01_cnhq_schema.sql và 02_seed_rbac.sql qua PHP PDO
 * (dùng khi máy Mac / Shared Hosting không cài sẵn lệnh `mysql` CLI).
 *
 * Cách chạy:
 *   php new_webapp/backend/cli/install_schema.php
 */

use App\Core\Autoloader;
use App\Core\Config;
use App\Core\Database;

if (PHP_SAPI !== 'cli') {
    http_response_code(403);
    echo 'Script này chỉ chạy qua CLI.';
    exit(1);
}

require_once __DIR__ . '/../src/Core/Autoloader.php';
Autoloader::register(__DIR__ . '/../src');
Config::load(require __DIR__ . '/../config/app.php');

$files = [
    __DIR__ . '/../database/01_cnhq_schema.sql',
    __DIR__ . '/../database/02_seed_rbac.sql',
    __DIR__ . '/../database/03_isolate_transactional_tables.sql',
    __DIR__ . '/../database/04_enterprise_quymo_pt3.sql',
    __DIR__ . '/../database/05_single_session_auth.sql',
    __DIR__ . '/../database/06_notifications_and_stop_flow.sql',
    __DIR__ . '/../database/07_required_fields_and_delegations.sql',
    __DIR__ . '/../database/08_totp_2fa.sql',
    __DIR__ . '/../database/09_online_intake_portal.sql',
    __DIR__ . '/../database/10_feedback_and_error_reports.sql',
    __DIR__ . '/../database/11_combo_and_paid_amount.sql',
];

try {
    $pdo = Database::pdo();
    echo "Đã kết nối DB: " . Config::get('db.database') . " @ " . Config::get('db.host') . ":" . Config::get('db.port') . "\n";

    foreach ($files as $file) {
        if (!is_file($file)) {
            throw new RuntimeException("Không tìm thấy file SQL: {$file}");
        }
        echo "Đang chạy: " . basename($file) . " ... ";
        $sql = (string) file_get_contents($file);

        // Chuẩn hóa xuống dòng và tách từng câu lệnh SQL an toàn UTF-8
        $lines = explode("\n", str_replace(["\r\n", "\r"], "\n", $sql));
        $buffer = '';
        $count = 0;

        foreach ($lines as $line) {
            $trimmed = trim($line);
            if ($trimmed === '' || str_starts_with($trimmed, '--')) {
                continue;
            }
            $buffer .= $line . "\n";
            if (str_ends_with($trimmed, ';')) {
                $stmtSql = trim($buffer);
                $buffer = '';
                if ($stmtSql !== '') {
                    try {
                        $pdo->exec($stmtSql);
                        $count++;
                    } catch (PDOException $pe) {
                        // Bỏ qua lỗi 1060 (Duplicate column) / 1061 (Duplicate key) khi chạy lại ALTER TABLE
                        $errCode = (int) ($pe->errorInfo[1] ?? 0);
                        if (in_array($errCode, [1060, 1061], true) || str_contains($pe->getMessage(), '1060') || str_contains($pe->getMessage(), '1061')) {
                            continue;
                        }
                        throw $pe;
                    }
                }
            }
        }
        if (trim($buffer) !== '') {
            $pdo->exec(trim($buffer));
            $count++;
        }

        echo "OK ({$count} câu lệnh)\n";
    }

    echo "Hoàn tất khởi tạo cấu trúc bảng cnhq_* / sys_* và dữ liệu RBAC!\n";
} catch (Throwable $e) {
    fwrite(STDERR, "\n[LỖI] " . $e->getMessage() . "\n");
    exit(1);
}
