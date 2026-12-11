<?php
declare(strict_types=1);

/**
 * Công cụ CLI đối soát dữ liệu & kiểm tra sẵn sàng trước ngày cắt chuyển (Cutover).
 * Cách chạy:
 *   php new_webapp/backend/cli/reconcile_report.php
 */

use App\Core\Autoloader;
use App\Core\Config;
use App\Core\Database;

require_once __DIR__ . '/../src/Core/Autoloader.php';
Autoloader::register(__DIR__ . '/../src');

$config = require __DIR__ . '/../config/app.php';
Config::load($config);
date_default_timezone_set((string) Config::get('app.timezone', 'Asia/Ho_Chi_Minh'));

if (PHP_SAPI !== 'cli') {
    fwrite(STDERR, "Script này chỉ chạy qua CLI.\n");
    exit(1);
}

echo "=================================================================\n";
echo " KIỂM TRA SẴN SÀNG & ĐỐI SOÁT DỮ LIỆU CUTOVER (CNHQ WEB APP)\n";
echo "=================================================================\n";

// 1. Kiểm tra PHP & Extensions
$exts = ['pdo_mysql', 'zip', 'mbstring', 'json'];
$allExtOk = true;
echo "1. Môi trường PHP: " . PHP_VERSION . "\n";
foreach ($exts as $ext) {
    $ok = extension_loaded($ext);
    if (!$ok) {
        $allExtOk = false;
    }
    echo sprintf("   - Extension %-12s: %s\n", $ext, $ok ? 'OK' : 'THIẾU!');
}

$pdo = Database::pdo();
$dbName = (string) Config::get('db.name', '');
echo "2. Kết nối CSDL: {$dbName} @ " . Config::get('db.host') . ':' . Config::get('db.port') . " -> OK\n";

// 2. Đối soát số liệu
$srcDossiers = (int) $pdo->query("SELECT COUNT(DISTINCT COALESCE(NULLIF(TRIM(so_ho_so), ''), CONCAT('MISSING_SO_HO_SO_', id))) FROM tblcnhq")->fetchColumn();
$dstDossiers = (int) $pdo->query('SELECT COUNT(*) FROM cnhq_dossiers')->fetchColumn();

$srcProducts = (int) $pdo->query('SELECT COUNT(*) FROM tblcnhq')->fetchColumn();
$dstProducts = (int) $pdo->query('SELECT COUNT(*) FROM cnhq_products')->fetchColumn();

$srcGcn = (int) $pdo->query("SELECT COUNT(*) FROM tblcnhq WHERE so_gcn IS NOT NULL AND so_gcn <> '' AND LEFT(so_gcn, 1) IN ('A','B','C','Q')")->fetchColumn();
$dstGcn = (int) $pdo->query('SELECT COUNT(*) FROM cnhq_certificates WHERE is_temp_gcn = 0')->fetchColumn();

$srcFee = round((float) $pdo->query('SELECT COALESCE(SUM(CASE WHEN Tick = 1 THEN COALESCE(thanhtien, 0) ELSE 0 END), 0) FROM tblbaophi')->fetchColumn(), 2);
$dstFee = round((float) $pdo->query('SELECT COALESCE(SUM(CASE WHEN is_active = 1 THEN COALESCE(thanhtien, 0) ELSE 0 END), 0) FROM cnhq_fee_notice_items')->fetchColumn(), 2);

echo "-----------------------------------------------------------------\n";
echo "3. Đối soát dữ liệu tblcnhq/tblbaophi <-> cnhq_*:\n";
echo sprintf("   - Hồ sơ (dossiers)    : Nguồn = %-8d | Đích = %-8d | %s\n", $srcDossiers, $dstDossiers, $srcDossiers === $dstDossiers ? 'KHỚP 100%' : 'CHÊNH LỆCH');
echo sprintf("   - Sản phẩm (products) : Nguồn = %-8d | Đích = %-8d | %s\n", $srcProducts, $dstProducts, $srcProducts === $dstProducts ? 'KHỚP 100%' : 'CHÊNH LỆCH');
echo sprintf("   - GCN chính thức      : Nguồn = %-8d | Đích = %-8d | %s\n", $srcGcn, $dstGcn, $srcGcn === $dstGcn ? 'KHỚP 100%' : 'CHÊNH LỆCH');
echo sprintf("   - Tổng tiền TBP (Tick): Nguồn = %-15s | Đích = %-15s | %s\n", number_format($srcFee, 0, ',', '.'), number_format($dstFee, 0, ',', '.'), abs($srcFee - $dstFee) < 0.01 ? 'KHỚP 100%' : 'CHÊNH LỆCH');

// 3. Kiểm tra anomaly
$anomTotal = (int) $pdo->query('SELECT COUNT(*) FROM cnhq_migration_anomalies')->fetchColumn();
echo "-----------------------------------------------------------------\n";
echo "4. Tổng anomaly đã ghi nhận trong cnhq_migration_anomalies: {$anomTotal}\n";
foreach ($pdo->query('SELECT anomaly_type, COUNT(*) AS cnt FROM cnhq_migration_anomalies GROUP BY anomaly_type ORDER BY cnt DESC') as $r) {
    echo sprintf("   - %-24s: %d\n", $r['anomaly_type'], (int) $r['cnt']);
}

// 4. Kiểm tra counters
echo "-----------------------------------------------------------------\n";
echo "5. Trạng thái bộ đếm cnhq_counters:\n";
foreach ($pdo->query('SELECT counter_key, nam, current_value FROM cnhq_counters ORDER BY counter_key, nam') as $c) {
    echo sprintf("   - %-18s | Năm: %-4d | Hiện tại: %d\n", $c['counter_key'], (int) $c['nam'], (int) $c['current_value']);
}

$ready = $allExtOk && $srcDossiers === $dstDossiers && $srcProducts === $dstProducts && $srcGcn === $dstGcn && abs($srcFee - $dstFee) < 0.01;
echo "=================================================================\n";
echo ' KẾT LUẬN CUTOVER: ' . ($ready ? 'SẴN SÀNG 100%!' : 'CẦN CHẠY LẠI migrate_tblcnhq.php HOẶC KIỂM TRA MỤC CHÊNH LỆCH!') . "\n";
echo "=================================================================\n";
exit($ready ? 0 : 2);
