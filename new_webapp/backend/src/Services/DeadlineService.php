<?php
declare(strict_types=1);

namespace App\Services;

use DateTimeImmutable;
use PDO;

/**
 * Dịch vụ tính toán Hạn xử lý (Deadline) theo ngày làm việc (bỏ Thứ 7, Chủ nhật & tblletet)
 * và tính Ngày hết hạn Giấy chứng nhận theo quyết định đã chốt (AUD-DATA-03):
 * - PT3: +5 năm - 1 ngày
 * - PT7: NULL (theo lô hàng, không fallback)
 * - PT1 & PT5: Đã ngừng sử dụng (trả NULL nếu gặp dữ liệu cũ)
 */
final class DeadlineService
{
    /**
     * Tính ngày Deadline bằng cách cộng số ngày làm việc (bỏ T7, CN và ngày nghỉ trong tblletet).
     *
     * @param array<int, string> $methods Danh sách phương thức trong hồ sơ (VD: ['3'], ['7'])
     */
    public static function calculateDeadline(PDO $pdo, string $startDateYmd, array $methods = ['3'], ?int $overrideWorkingDays = null): string
    {
        $workingDays = $overrideWorkingDays ?? self::resolveWorkingDays($pdo, $methods);
        $workingDays = max(1, min(90, $workingDays));

        $start = DateTimeImmutable::createFromFormat('!Y-m-d', $startDateYmd) ?: new DateTimeImmutable('today');

        // Nạp danh sách ngày lễ trong vòng 180 ngày tới từ tblletet
        $endWindow = $start->modify('+180 days')->format('Y-m-d');
        $stmt = $pdo->prepare('SELECT ngayletet FROM tblletet WHERE ngayletet >= :s AND ngayletet <= :e');
        $stmt->execute([':s' => $start->format('Y-m-d'), ':e' => $endWindow]);
        $holidays = [];
        foreach ($stmt->fetchAll(PDO::FETCH_COLUMN) as $d) {
            $holidays[(string) $d] = true;
        }

        $cursor = $start;
        $added = 0;
        while ($added < $workingDays) {
            $cursor = $cursor->modify('+1 day');
            $dow = (int) $cursor->format('N'); // 6=Saturday, 7=Sunday
            $ymd = $cursor->format('Y-m-d');
            if ($dow >= 6 || isset($holidays[$ymd])) {
                continue;
            }
            $added++;
        }

        return $cursor->format('Y-m-d');
    }

    /**
     * Đọc cấu hình số ngày xử lý theo phương thức từ cnhq_settings.deadline_days_by_method.
     * Nếu hồ sơ có nhiều phương thức, lấy số ngày lớn nhất.
     *
     * @param array<int, string> $methods
     */
    public static function resolveWorkingDays(PDO $pdo, array $methods): int
    {
        $map = ['1' => 7, '3' => 5, '5' => 15, '7' => 15];
        try {
            $stmt = $pdo->prepare("SELECT setting_value FROM cnhq_settings WHERE setting_key IN ('deadline_workdays', 'deadline_days_by_method') ORDER BY FIELD(setting_key, 'deadline_workdays', 'deadline_days_by_method') LIMIT 1");
            $stmt->execute();
            $raw = $stmt->fetchColumn();
            if (is_string($raw) && $raw !== '') {
                $decoded = json_decode($raw, true);
                if (is_array($decoded)) {
                    foreach ($decoded as $k => $v) {
                        if (is_numeric($v)) {
                            $map[(string) $k] = max(1, (int) $v);
                        }
                    }
                }
            }
        } catch (\Throwable) {
            // Dùng giá trị mặc định
        }

        $days = 7;
        foreach ($methods as $m) {
            $key = trim((string) $m);
            if (isset($map[$key])) {
                $days = max($days, $map[$key]);
            }
        }
        return $days;
    }

    /**
     * Tính ngày hết hạn GCN chuẩn theo quyết định chốt AUD-DATA-03:
     * - PT3: ngay_cap_gcn + 5 năm - 1 ngày
     * - PT7: NULL (chứng nhận theo lô hàng, không fallback)
     * - PT1 / PT5: NULL (đã ngừng sử dụng)
     */
    public static function calculateCertificateExpiry(string $pt, string $ngayCapYmd): ?string
    {
        $method = trim($pt);
        if ($method !== '3') {
            return null;
        }
        $dt = DateTimeImmutable::createFromFormat('!Y-m-d', $ngayCapYmd);
        if (!$dt instanceof DateTimeImmutable) {
            return null;
        }
        return $dt->modify('+5 years')->modify('-1 day')->format('Y-m-d');
    }
}
