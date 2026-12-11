<?php
declare(strict_types=1);

/**
 * Tiện ích CLI đồng bộ lại toàn bộ quyền khởi tạo từ 16 cờ trong tblcanbo sang hệ bảng sys_*.
 * Cách chạy: php new_webapp/backend/cli/sync_rbac_from_tblcanbo.php
 */

use App\Core\Autoloader;
use App\Core\Config;
use App\Core\Database;
use App\Services\RbacService;

require_once __DIR__ . '/../src/Core/Autoloader.php';
Autoloader::register(__DIR__ . '/../src');

Config::load(require __DIR__ . '/../config/app.php');

if (PHP_SAPI !== 'cli') {
    http_response_code(403);
    echo 'Script này chỉ chạy qua CLI.';
    exit(1);
}

$pdo = Database::pdo();
$rbac = new RbacService($pdo);

$ids = $pdo->query('SELECT id FROM tblcanbo ORDER BY id ASC')->fetchAll(PDO::FETCH_COLUMN);
$count = 0;

foreach ($ids as $id) {
    $rbac->syncSingleUserFromLegacyFlags((int) $id);
    $count++;
}

echo "Đã đồng bộ RBAC từ tblcanbo cho {$count} tài khoản cán bộ.\n";
