<?php
declare(strict_types=1);

/**
 * Tiện ích CLI làm sạch toàn bộ dữ liệu nghiệp vụ trong các bảng cnhq_* mới
 * (sau khi test đồng bộ dữ liệu cũ) để bắt đầu làm việc hoàn toàn với dữ liệu mới.
 *
 * AN TOÀN TUYỆT ĐỐI:
 * - KHÔNG động chạm bất kỳ bảng tbl* cũ nào của ứng dụng VB.NET.
 * - KHÔNG xóa cấu hình (cnhq_settings) và phân quyền (sys_*).
 * - Kho phôi GCN (cnhq_serial_blanks) được giữ nguyên và đặt lại da_su_dung = 0.
 *
 * Cách chạy:
 *   php new_webapp/backend/cli/reset_cnhq_data.php --confirm
 */

use App\Core\Autoloader;
use App\Core\Config;
use App\Core\Database;

if (PHP_SAPI !== 'cli') {
    http_response_code(403);
    echo 'Script này chỉ chạy qua CLI.';
    exit(1);
}

$confirmed = in_array('--confirm', $argv ?? [], true);
if (!$confirmed) {
    echo "CẢNH BÁO: Lệnh này sẽ XÓA SẠCH toàn bộ dữ liệu hồ sơ/sản phẩm/GCN/TBP/bộ đếm trong các bảng cnhq_* mới\n";
    echo "(KHÔNG ảnh hưởng các bảng tbl* cũ, cnhq_settings và sys_*).\n\n";
    echo "Để xác nhận thực hiện, hãy chạy lại với cờ --confirm:\n";
    echo "  php new_webapp/backend/cli/reset_cnhq_data.php --confirm\n";
    exit(0);
}

require_once __DIR__ . '/../src/Core/Autoloader.php';
Autoloader::register(__DIR__ . '/../src');
Config::load(require __DIR__ . '/../config/app.php');

$tablesToTruncate = [
    'cnhq_notifications',
    'cnhq_audit_logs',
    'cnhq_comments',
    'cnhq_sampling_items',
    'cnhq_status_history',
    'cnhq_migration_anomalies',
    'cnhq_fee_notice_items',
    'cnhq_fee_notices',
    'cnhq_certificates',
    'cnhq_product_test_reports',
    'cnhq_product_pt7_docs',
    'cnhq_product_pt7_lots',
    'cnhq_product_factories',
    'cnhq_product_qcvns',
    'cnhq_products',
    'cnhq_approval_batches',
    'cnhq_evaluations',
    'cnhq_dossiers',
    'cnhq_counters',
];

try {
    $pdo = Database::pdo();
    echo 'Đã kết nối DB: ' . Config::get('db.database') . ' @ ' . Config::get('db.host') . ':' . Config::get('db.port') . "\n";

    $pdo->exec('SET FOREIGN_KEY_CHECKS = 0');
    foreach ($tablesToTruncate as $tbl) {
        try {
            $pdo->exec("TRUNCATE TABLE `{$tbl}`");
            echo "  [OK] Đã làm sạch bảng {$tbl}\n";
        } catch (PDOException $pe) {
            if ((int) ($pe->errorInfo[1] ?? 0) === 1146 || str_contains($pe->getMessage(), '1146')) {
                echo "  [SKIP] Bảng {$tbl} chưa tồn tại\n";
                continue;
            }
            throw $pe;
        }
    }

    // Giải phóng lại kho phôi GCN (nếu có) để tái sử dụng khi test mới
    try {
        $pdo->exec('UPDATE `cnhq_serial_blanks` SET `da_su_dung` = 0, `so_gcn` = NULL, `ngay_su_dung` = NULL');
        echo "  [OK] Đã đặt lại trạng thái chưa sử dụng cho kho phôi cnhq_serial_blanks\n";
    } catch (PDOException) {
    }

    $pdo->exec('SET FOREIGN_KEY_CHECKS = 1');

    echo "\nHoàn tất! Toàn bộ bảng dữ liệu cnhq_* mới và bộ đếm cnhq_counters đã sạch 100%.\n";
    echo "Cấu hình (cnhq_settings), phân quyền (sys_*) và toàn bộ bảng tbl* cũ được giữ nguyên.\n";
} catch (Throwable $e) {
    try {
        if (isset($pdo)) {
            $pdo->exec('SET FOREIGN_KEY_CHECKS = 1');
        }
    } catch (Throwable) {
    }
    fwrite(STDERR, "\n[LỖI] " . $e->getMessage() . "\n");
    exit(1);
}
