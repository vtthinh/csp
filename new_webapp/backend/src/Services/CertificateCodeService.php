<?php
declare(strict_types=1);

namespace App\Services;

use PDO;

/**
 * Chuẩn hóa toàn bộ logic tính mã PPP, mã TL, số GCN tạm, tách QCVN và kiểm tra Mã HS.
 * Khắc phục đồng thời 3 bug cũ:
 * - AUD-DATA-04 #3: Validate ma_hs bằng Regex chuẩn ^\d{4}\.\d{2}\.\d{2}$
 * - AUD-DATA-04 #4: Hợp nhất tinhTL() (fix PT3 ra 'A' thay vì 'C', không xóa trắng PT1)
 * - AUD-DATA-04 #8: Tách QCVN bảo vệ dấu phẩy trong "(2G, 3G và 4G)"
 */
final class CertificateCodeService
{
    /**
     * Tách chuỗi QCVN thành mảng chuẩn đã TRIM, bảo vệ dấu phẩy trong ngoặc đơn.
     *
     * @return array<int, string>
     */
    public static function splitQcvn(string $raw): array
    {
        $raw = trim($raw);
        if ($raw === '') {
            return [];
        }

        $protected = preg_replace_callback('/\([^)]*\)/u', static function (array $m): string {
            return str_replace(',', '__COMMA__', $m[0]);
        }, $raw);
        $protected = str_replace('2G, 3G và 4G', '2G__COMMA__ 3G và 4G', (string) $protected);

        $result = [];
        foreach (explode(',', $protected) as $part) {
            $code = trim(str_replace('__COMMA__', ',', $part));
            if ($code !== '') {
                $result[] = $code;
            }
        }
        return $result;
    }

    /**
     * Tính mã nhóm sản phẩm PPP (3 ký tự: ma_nhom + ma_sp + số lượng QCVN).
     *
     * @param array<int, string> $qcvnList
     */
    public static function calculatePpp(PDO $pdo, string $tenSanPhamVn, array $qcvnList): string
    {
        $tenSp = trim($tenSanPhamVn);
        if ($tenSp === '') {
            return '';
        }

        $stmt = $pdo->prepare(
            "SELECT CONCAT(ma_nhom, ma_sp) AS prefix
             FROM tblnhomsp
             WHERE :ten_sp LIKE CONCAT(ten_sp, '%')
             ORDER BY CHAR_LENGTH(ten_sp) DESC
             LIMIT 1"
        );
        $stmt->execute([':ten_sp' => $tenSp]);
        $prefix = trim((string) ($stmt->fetchColumn() ?: ''));
        if ($prefix === '') {
            return '';
        }

        $qcvnCount = count(array_filter(array_map('trim', $qcvnList), static fn (string $x): bool => $x !== ''));
        return $prefix . (string) $qcvnCount;
    }

    /**
     * Tính mã nguồn gốc & phương thức TL (2 ký tự) thống nhất cho mọi phương thức (1, 3, 5, 7).
     */
    public static function calculateTl(
        string $pt,
        string $nguonGoc,
        string $donViDeNghiVn = '',
        string $hangSanXuatVn = '',
        bool $hasFactory = false
    ): string {
        $pt = trim($pt);
        $ng = mb_strtolower(trim($nguonGoc), 'UTF-8');
        $isSxtn = ($ng === 'sxtn' || str_contains($ng, 'trong nước'));

        $dnClean = mb_strtolower(trim($donViDeNghiVn), 'UTF-8');
        $hsxClean = mb_strtolower(trim($hangSanXuatVn), 'UTF-8');
        $isSameHsx = ($dnClean !== '' && $hsxClean !== '' && $dnClean === $hsxClean);

        if ($pt === '7') {
            return $isSxtn ? 'H2' : 'H1';
        }

        // PT1, PT3 -> tiền tố A; PT5 -> tiền tố E
        $letter = match ($pt) {
            '1', '3' => 'A',
            '5' => 'E',
            default => '',
        };

        if ($letter === '') {
            return '';
        }

        if ($isSxtn) {
            return $letter . ($hasFactory ? '6' : '5');
        }

        // Nhập khẩu
        if ($isSameHsx) {
            return $letter . ($hasFactory ? '2' : '1');
        }
        return $letter . ($hasFactory ? '4' : '3');
    }

    /**
     * Sinh số GCN tạm cho sản phẩm mới: T{id:0000}DDMMYY{S}{PPP}{TL}.
     */
    public static function generateTempGcn(int $productId, string $maS, string $ppp, string $tl): string
    {
        $idPart = str_pad((string) $productId, 4, '0', STR_PAD_LEFT);
        $s = strtoupper(trim($maS)) ?: 'A';
        $p = strtoupper(trim($ppp)) ?: 'PPP';
        $t = strtoupper(trim($tl)) ?: 'TL';

        return sprintf('T%sDDMMYY%s%s%s', $idPart, $s, $p, $t);
    }

    /**
     * Kiểm tra định dạng Mã HS chuẩn: XXXX.XX.XX (VD: 8517.62.59).
     */
    public static function validateHsCode(string $maHs): bool
    {
        $clean = trim($maHs);
        if ($clean === '') {
            return true;
        }
        return preg_match('/^\d{4}\.\d{2}\.\d{2}$/', $clean) === 1;
    }

    /**
     * Tổng hợp ghi chú QCVN theo mốc ngày tiếp nhận (TT29 trước 01/07/2026; TT36 từ 01/07/2026).
     *
     * @param array<int, string> $qcvnList
     */
    public static function buildGhiChuQcvn(PDO $pdo, array $qcvnList, ?string $ngayDangKy): string
    {
        $codes = array_values(array_filter(array_map('trim', $qcvnList)));
        if (empty($codes)) {
            return '';
        }

        $useTt36 = ($ngayDangKy !== null && $ngayDangKy >= '2026-07-01');
        $col = $useTt36 ? 'ghichu36' : 'ghichu';

        $placeholders = implode(',', array_fill(0, count($codes), '?'));
        $sql = "SELECT qcvn, TRIM({$col}) AS note
                FROM tblqcvn
                WHERE qcvn IN ({$placeholders}) AND {$col} IS NOT NULL AND TRIM({$col}) <> ''
                ORDER BY CAST(SUBSTRING_INDEX(SUBSTRING(qcvn, 6), ':', 1) AS UNSIGNED), qcvn ASC";

        $stmt = $pdo->prepare($sql);
        $stmt->execute($codes);
        $rows = $stmt->fetchAll();
        if (empty($rows)) {
            return '';
        }

        $lines = [];
        $multi = count($codes) > 1;
        foreach ($rows as $row) {
            $q = (string) $row['qcvn'];
            $n = (string) $row['note'];
            $line = $multi ? "- {$q}: {$n}" : $n;
            $line = str_replace(
                [' (2G và 4G)', ' (3G và 4G)', ' (2G)', ' (4G)', ' (2G, 3G và 4G)', ' (trạm 1-C)', ' (trạm 1-H)', ' (trạm 1-O)', ' (trạm 2-O)'],
                '',
                $line
            );
            $lines[] = $line;
        }

        return implode("\n", $lines);
    }
}
