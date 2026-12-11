<?php
declare(strict_types=1);

namespace App\Services;

use App\Core\Database;
use PDO;

/**
 * Dịch vụ cấp số nguyên tử (SELECT ... FOR UPDATE) chống Race Condition 100%.
 * Áp dụng cho: Số hồ sơ, Số GCN, Số Thông báo phí, Mã quản lý CODE doanh nghiệp.
 */
final class CounterService
{
    private PDO $pdo;

    public function __construct(?PDO $pdo = null)
    {
        $this->pdo = $pdo ?? Database::pdo();
    }

    /**
     * Tăng và trả về giá trị tiếp theo của bộ đếm trong Transaction có khóa hàng FOR UPDATE.
     */
    public function nextValue(string $counterKey, int $year = 0): int
    {
        return Database::transaction(static function (PDO $pdo) use ($counterKey, $year): int {
            $ins = $pdo->prepare(
                'INSERT IGNORE INTO cnhq_counters (counter_key, nam, current_value) VALUES (:k, :y, 0)'
            );
            $ins->execute([':k' => $counterKey, ':y' => $year]);

            $sel = $pdo->prepare(
                'SELECT current_value FROM cnhq_counters WHERE counter_key = :k AND nam = :y FOR UPDATE'
            );
            $sel->execute([':k' => $counterKey, ':y' => $year]);
            $current = (int) $sel->fetchColumn();
            $next = $current + 1;

            $upd = $pdo->prepare(
                'UPDATE cnhq_counters SET current_value = :v WHERE counter_key = :k AND nam = :y'
            );
            $upd->execute([':v' => $next, ':k' => $counterKey, ':y' => $year]);

            return $next;
        });
    }

    /**
     * Đặt giá trị bộ đếm (chỉ tăng lên, không bao giờ lùi thấp hơn giá trị hiện tại).
     */
    public function syncMinValue(string $counterKey, int $year, int $minValue): void
    {
        $stmt = $this->pdo->prepare(
            'INSERT INTO cnhq_counters (counter_key, nam, current_value)
             VALUES (:k, :y, :v)
             ON DUPLICATE KEY UPDATE current_value = GREATEST(current_value, VALUES(current_value))'
        );
        $stmt->execute([':k' => $counterKey, ':y' => $year, ':v' => max(0, $minValue)]);
    }

    /**
     * Cấp Số hồ sơ nguyên tử dùng chung toàn Trung tâm theo năm (counter_key = 'SO_HO_SO:ALL'),
     * vẫn giữ hậu tố miền (/MB, /MT, /MN) tương thích sp_LuuTiepNhanCNHQ.
     */
    public function nextDossierNumber(string $maMien, int $year): string
    {
        $mien = strtoupper(trim($maMien));
        $seq = $this->nextValue('SO_HO_SO:ALL', $year);
        $padded = $seq < 10000 ? str_pad((string) $seq, 4, '0', STR_PAD_LEFT) : (string) $seq;

        return sprintf('%s/%d/%s', $padded, $year, $mien);
    }

    /**
     * Cấp Số GCN nguyên tử dùng chung toàn Trung tâm theo năm (counter_key = 'SO_GCN:ALL' cho A/B/C;
     * riêng tài khoản TEST 'Q' dùng 'SO_GCN:Q' để không làm nhảy số thật).
     * Vẫn giữ tiền tố ma_i (A/B/C/Q) trong chuỗi so_gcn.
     *
     * @return array{ma_nnnn: int, so_gcn: string}
     */
    public function nextGcnNumber(string $maI, string $dateDdMmYy, string $maS, string $maPpp, string $maTl, int $year): array
    {
        $region = strtoupper(trim($maI));
        $counterKey = $region === 'Q' ? 'SO_GCN:Q' : 'SO_GCN:ALL';
        $seq = $this->nextValue($counterKey, $year);
        $nnnn = $seq < 10000 ? str_pad((string) $seq, 4, '0', STR_PAD_LEFT) : (string) $seq;

        return [
            'ma_nnnn' => $seq,
            'so_gcn' => sprintf('%s%s%s%s%s%s', $region, $nnnn, $dateDdMmYy, $maS, $maPpp, $maTl),
        ];
    }

    /**
     * Cấp Số Thông báo nộp tiền chính thức dùng chung toàn Trung tâm theo năm (counter_key = 'SO_TBP:ALL';
     * riêng tài khoản TEST dùng 'SO_TBP:TT').
     * Vẫn giữ hậu tố miền: 0001/2027/BP-MB, 0002/2027/BP-MN...
     */
    public function nextTbpNumber(string $maMien, int $year, bool $isTest = false): string
    {
        $suffix = $isTest ? 'TT' : strtoupper(trim($maMien));
        $counterKey = $isTest ? 'SO_TBP:TT' : 'SO_TBP:ALL';
        $seq = $this->nextValue($counterKey, $year);
        $padded = $seq < 10000 ? str_pad((string) $seq, 4, '0', STR_PAD_LEFT) : (string) $seq;

        return sprintf('%s/%d/BP-%s', $padded, $year, $suffix);
    }

    /**
     * Cấp mã quản lý CODE doanh nghiệp (trong nước: A/B/C; nước ngoài: INT).
     */
    public function nextEnterpriseCode(string $areaPrefix): string
    {
        $prefix = strtoupper(trim($areaPrefix));
        $group = str_starts_with($prefix, 'I') ? 'INT' : 'VN';
        $seq = $this->nextValue('MA_QUAN_LY:' . $group, 0);

        return $prefix . str_pad((string) $seq, 5, '0', STR_PAD_LEFT);
    }
}
