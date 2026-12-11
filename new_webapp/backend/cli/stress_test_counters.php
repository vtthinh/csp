<?php
declare(strict_types=1);

/**
 * Stress-test kiểm chứng cấp số nguyên tử (CounterService SELECT ... FOR UPDATE).
 * Tự sinh N tiến trình con chạy đồng thời, sau đó kiểm tra:
 *   - 0 trùng số
 *   - 0 lủng số
 *   - Tự động xóa key test 'TEST_STRESS_LOCK' khỏi cnhq_counters sau khi xong.
 *
 * Cách chạy:
 *   php new_webapp/backend/cli/stress_test_counters.php --workers=10 --per-worker=10
 */

use App\Core\Autoloader;
use App\Core\Config;
use App\Core\Database;
use App\Services\CounterService;

require_once __DIR__ . '/../src/Core/Autoloader.php';
Autoloader::register(__DIR__ . '/../src');

$config = require __DIR__ . '/../config/app.php';
Config::load($config);

if (PHP_SAPI !== 'cli') {
    exit(1);
}

$isWorker = in_array('--worker', $argv, true);
$workers = 10;
$perWorker = 10;
foreach ($argv as $arg) {
    if (str_starts_with($arg, '--workers=')) {
        $workers = max(2, min(30, (int) substr($arg, 10)));
    } elseif (str_starts_with($arg, '--per-worker=')) {
        $perWorker = max(1, min(100, (int) substr($arg, 13)));
    }
}

$testKey = 'TEST_STRESS_LOCK';
$testYear = 2099;

if ($isWorker) {
    $counter = new CounterService(Database::pdo());
    $nums = [];
    for ($i = 0; $i < $perWorker; $i++) {
        $nums[] = $counter->nextValue($testKey, $testYear);
    }
    echo implode(',', $nums) . "\n";
    exit(0);
}

$pdo = Database::pdo();
$pdo->prepare('DELETE FROM cnhq_counters WHERE counter_key = :k AND nam = :y')->execute([':k' => $testKey, ':y' => $testYear]);

$expectedTotal = $workers * $perWorker;
echo "Chạy stress-test CounterService: {$workers} tiến trình đồng thời x {$perWorker} lần cấp số = {$expectedTotal} số...\n";
$t0 = microtime(true);

$procs = [];
$pipesList = [];
$scriptPath = escapeshellarg(__FILE__);
$phpBin = escapeshellarg(PHP_BINARY);

for ($w = 0; $w < $workers; $w++) {
    $cmd = "{$phpBin} {$scriptPath} --worker --per-worker={$perWorker}";
    $desc = [1 => ['pipe', 'w'], 2 => ['pipe', 'w']];
    $proc = proc_open($cmd, $desc, $pipes);
    if (is_resource($proc)) {
        $procs[] = $proc;
        $pipesList[] = $pipes;
    }
}

$allNums = [];
foreach ($procs as $idx => $proc) {
    $out = trim((string) stream_get_contents($pipesList[$idx][1]));
    $err = trim((string) stream_get_contents($pipesList[$idx][2]));
    fclose($pipesList[$idx][1]);
    fclose($pipesList[$idx][2]);
    proc_close($proc);

    if ($err !== '') {
        fwrite(STDERR, "[Worker {$idx} ERROR] {$err}\n");
    }
    if ($out !== '') {
        foreach (explode(',', $out) as $n) {
            if (is_numeric($n)) {
                $allNums[] = (int) $n;
            }
        }
    }
}

// Dọn sạch key test
$pdo->prepare('DELETE FROM cnhq_counters WHERE counter_key = :k AND nam = :y')->execute([':k' => $testKey, ':y' => $testYear]);

sort($allNums);
$uniqueCount = count(array_unique($allNums));
$duplicates = count($allNums) - $uniqueCount;
$gaps = 0;
for ($i = 1; $i < count($allNums); $i++) {
    if ($allNums[$i] - $allNums[$i - 1] > 1) {
        $gaps++;
    }
}
$elapsed = round(microtime(true) - $t0, 2);

echo "Hoàn tất trong {$elapsed} giây.\n";
echo sprintf("Tổng số đã cấp: %d / %d | Trùng số: %d | Lủng số: %d\n", count($allNums), $expectedTotal, $duplicates, $gaps);
$passed = (count($allNums) === $expectedTotal && $duplicates === 0 && $gaps === 0);
echo 'KẾT QUẢ: ' . ($passed ? 'PASS 100% (0 TRÙNG, 0 LỦNG)' : 'FAIL') . "\n";
exit($passed ? 0 : 1);
