<?php
declare(strict_types=1);

namespace App\Services;

/**
 * Dịch vụ gọi API tạo link QR mã hóa của TQC và sinh ảnh QR Code chuẩn ISO/IEC 18004 thuần PHP 8.1 (0 Composer).
 * - Gọi POST api-dashboard.tqc.gov.vn/api/qr/generate -> lấy data.encryptedQuery -> https://data-cnhq.tqc.gov.vn/?q=...
 * - Sinh ma trận QR Code (Byte Mode, ECC Level H = 30% chịu lỗi để chèn logo giữa vẫn quét siêu nhạy, Version 1..12).
 * - Vẽ các điểm dữ liệu bo tròn (FillEllipse giống modQRCoder.vb) + giữ sắc nét 3 ô định vị góc + chèn logo TQC ở giữa.
 */
final class QrCodeService
{
    /**
     * Thông số chuẩn ISO/IEC 18004 cho ECC Level H (30% error recovery), Version 1..12.
     *
     * @var array<int, array{size: int, data: int, ecPerBlock: int, blocks: array<int, array{count: int, data: int}>, align: array<int, int>}>
     */
    private const VERSIONS_H = [
        1  => ['size' => 21, 'data' => 9,   'ecPerBlock' => 17, 'blocks' => [['count' => 1, 'data' => 9]], 'align' => []],
        2  => ['size' => 25, 'data' => 16,  'ecPerBlock' => 28, 'blocks' => [['count' => 1, 'data' => 16]], 'align' => [6, 18]],
        3  => ['size' => 29, 'data' => 26,  'ecPerBlock' => 22, 'blocks' => [['count' => 2, 'data' => 13]], 'align' => [6, 22]],
        4  => ['size' => 33, 'data' => 36,  'ecPerBlock' => 16, 'blocks' => [['count' => 4, 'data' => 9]], 'align' => [6, 26]],
        5  => ['size' => 37, 'data' => 46,  'ecPerBlock' => 22, 'blocks' => [['count' => 2, 'data' => 11], ['count' => 2, 'data' => 12]], 'align' => [6, 30]],
        6  => ['size' => 41, 'data' => 60,  'ecPerBlock' => 28, 'blocks' => [['count' => 4, 'data' => 15]], 'align' => [6, 34]],
        7  => ['size' => 45, 'data' => 66,  'ecPerBlock' => 26, 'blocks' => [['count' => 4, 'data' => 13], ['count' => 1, 'data' => 14]], 'align' => [6, 22, 38]],
        8  => ['size' => 49, 'data' => 86,  'ecPerBlock' => 26, 'blocks' => [['count' => 4, 'data' => 14], ['count' => 2, 'data' => 15]], 'align' => [6, 24, 42]],
        9  => ['size' => 53, 'data' => 100, 'ecPerBlock' => 24, 'blocks' => [['count' => 4, 'data' => 12], ['count' => 4, 'data' => 13]], 'align' => [6, 26, 46]],
        10 => ['size' => 57, 'data' => 122, 'ecPerBlock' => 28, 'blocks' => [['count' => 6, 'data' => 15], ['count' => 2, 'data' => 16]], 'align' => [6, 28, 50]],
        11 => ['size' => 61, 'data' => 140, 'ecPerBlock' => 24, 'blocks' => [['count' => 3, 'data' => 12], ['count' => 8, 'data' => 13]], 'align' => [6, 30, 54]],
        12 => ['size' => 65, 'data' => 158, 'ecPerBlock' => 28, 'blocks' => [['count' => 7, 'data' => 14], ['count' => 4, 'data' => 15]], 'align' => [6, 32, 58]],
    ];

    /**
     * Format info 15-bit cho ECC Level H (10) và mask 0..7 (đã XOR 0x5412).
     *
     * @var array<int, int>
     */
    private const FORMAT_BITS_H = [
        0 => 0x1689,
        1 => 0x13BE,
        2 => 0x1CE7,
        3 => 0x19D0,
        4 => 0x0762,
        5 => 0x0255,
        6 => 0x0D0C,
        7 => 0x083B,
    ];

    /**
     * Version info 18-bit cho Version 7..12.
     *
     * @var array<int, int>
     */
    private const VERSION_BITS = [
        7  => 0x07C94,
        8  => 0x085BC,
        9  => 0x09A99,
        10 => 0x0A4D3,
        11 => 0x0BBF6,
        12 => 0x0C762,
    ];

    /**
     * Gọi API TQC lấy link QR mã hóa và sinh ảnh JPEG bo tròn có logo TQC ở giữa.
     */
    public static function generateForCertificate(string $soGcn, string $apiEndpoint = ''): ?string
    {
        $soGcn = trim($soGcn);
        if ($soGcn === '' || !extension_loaded('gd')) {
            return null;
        }
        $url = self::fetchQrUrl($soGcn, $apiEndpoint);
        $logoPath = self::resolveLogoPath();
        return self::renderJpeg($url, 420, $logoPath);
    }

    /**
     * Sinh ảnh QR bo tròn có logo TQC ở giữa cho chuỗi bất kỳ (VD: QR Phiếu tiếp nhận).
     */
    public static function generateWithLogo(string $text, int $targetSize = 380): ?string
    {
        $text = trim($text);
        if ($text === '' || !extension_loaded('gd')) {
            return null;
        }
        return self::renderJpeg($text, $targetSize, self::resolveLogoPath());
    }

    public static function fetchQrUrl(string $soGcn, string $apiEndpoint = ''): string
    {
        $endpoint = trim($apiEndpoint) !== '' ? trim($apiEndpoint) : 'https://api-dashboard.tqc.gov.vn/api/qr/generate';
        $payload = json_encode(['certificateNumber' => $soGcn], JSON_UNESCAPED_UNICODE);

        $rawResponse = null;
        if (function_exists('curl_init') && is_string($payload)) {
            $ch = curl_init($endpoint);
            if ($ch !== false) {
                curl_setopt_array($ch, [
                    CURLOPT_POST => true,
                    CURLOPT_POSTFIELDS => $payload,
                    CURLOPT_HTTPHEADER => ['Content-Type: application/json', 'Accept: application/json'],
                    CURLOPT_RETURNTRANSFER => true,
                    CURLOPT_CONNECTTIMEOUT => 3,
                    CURLOPT_TIMEOUT => 5,
                ]);
                $res = curl_exec($ch);
                $httpCode = (int) curl_getinfo($ch, CURLINFO_HTTP_CODE);
                unset($ch);
                if (is_string($res) && $httpCode >= 200 && $httpCode < 300) {
                    $rawResponse = $res;
                }
            }
        }

        if (is_string($rawResponse)) {
            $json = json_decode($rawResponse, true);
            $encrypted = is_array($json) ? trim((string) ($json['data']['encryptedQuery'] ?? '')) : '';
            if ($encrypted !== '') {
                return 'https://data-cnhq.tqc.gov.vn/?q=' . $encrypted;
            }
        }

        return 'https://data-cnhq.tqc.gov.vn/?q=' . rawurlencode($soGcn);
    }

    /**
     * Tìm file logo TQC đặt trong backend/storage/templates/ (tqc.jpg / tqc.png / tqc.jpeg).
     */
    public static function resolveLogoPath(): ?string
    {
        $baseDir = dirname(__DIR__, 2) . '/storage/templates';
        foreach (['tqc.jpg', 'tqc.png', 'tqc.jpeg', 'TQC.jpg', 'TQC.png'] as $name) {
            $p = $baseDir . '/' . $name;
            if (is_file($p)) {
                return $p;
            }
        }
        return null;
    }

    public static function renderJpeg(string $text, int $targetSize = 420, ?string $logoPath = null): ?string
    {
        if (!extension_loaded('gd')) {
            return null;
        }
        $matrix = self::encodeMatrix($text);
        if ($matrix === null) {
            return null;
        }

        $n = count($matrix);
        $quiet = 2;
        $totalModules = $n + ($quiet * 2);
        // Vẽ ở độ phân giải cao (supersampling) để các điểm tròn & logo sắc nét không răng cưa
        $hiScale = 16;
        $hiSize = $totalModules * $hiScale;

        $hi = imagecreatetruecolor($hiSize, $hiSize);
        if ($hi === false) {
            return null;
        }
        imageantialias($hi, true);
        $white = (int) imagecolorallocate($hi, 255, 255, 255);
        $black = (int) imagecolorallocate($hi, 0, 0, 0);
        imagefilledrectangle($hi, 0, 0, $hiSize - 1, $hiSize - 1, $white);

        $isFinderCell = static function (int $r, int $c) use ($n): bool {
            return ($r < 7 && $c < 7)
                || ($r < 7 && $c >= $n - 7)
                || ($r >= $n - 7 && $c < 7);
        };

        $dotDia = (int) round($hiScale * 0.96);
        for ($r = 0; $r < $n; $r++) {
            for ($c = 0; $c < $n; $c++) {
                if (empty($matrix[$r][$c])) {
                    continue;
                }
                $x = ($c + $quiet) * $hiScale;
                $y = ($r + $quiet) * $hiScale;
                if ($isFinderCell($r, $c)) {
                    // Giữ 3 ô định vị góc vuông sắc nét giúp camera nhận diện cực nhanh
                    imagefilledrectangle($hi, $x, $y, $x + $hiScale - 1, $y + $hiScale - 1, $black);
                } else {
                    // Điểm dữ liệu bo tròn giống modQRCoder.vb
                    $cx = $x + intdiv($hiScale, 2);
                    $cy = $y + intdiv($hiScale, 2);
                    imagefilledellipse($hi, $cx, $cy, $dotDia, $dotDia, $black);
                }
            }
        }

        // Chèn logo TQC vào chính giữa (tỷ lệ ~1/5 kích thước giống modQRCoder.vb + viền trắng gọn)
        if ($logoPath !== null && is_file($logoPath)) {
            $logoRaw = @file_get_contents($logoPath);
            $logoImg = is_string($logoRaw) && $logoRaw !== '' ? @imagecreatefromstring($logoRaw) : false;
            if ($logoImg !== false) {
                $lw = imagesx($logoImg);
                $lh = imagesy($logoImg);
                if ($lw > 0 && $lh > 0) {
                    $boxW = (int) round($hiSize * 0.18);
                    $boxH = (int) round($boxW * ($lh / $lw));
                    if ($boxH > (int) round($hiSize * 0.18)) {
                        $boxH = (int) round($hiSize * 0.18);
                        $boxW = (int) round($boxH * ($lw / $lh));
                    }
                    $pad = (int) round($hiScale * 0.35);
                    $bx = intdiv($hiSize - $boxW, 2);
                    $by = intdiv($hiSize - $boxH, 2);
                    imagefilledrectangle($hi, $bx - $pad, $by - $pad, $bx + $boxW + $pad, $by + $boxH + $pad, $white);
                    imagecopyresampled($hi, $logoImg, $bx, $by, 0, 0, $boxW, $boxH, $lw, $lh);
                }
                unset($logoImg);
            }
        }

        // Thu về kích thước mục tiêu sắc nét bằng imagecopyresampled
        $finalSize = max(320, $targetSize);
        $out = imagecreatetruecolor($finalSize, $finalSize);
        if ($out === false) {
            unset($hi);
            return null;
        }
        imagecopyresampled($out, $hi, 0, 0, 0, 0, $finalSize, $finalSize, $hiSize, $hiSize);
        unset($hi);

        ob_start();
        imagejpeg($out, null, 95);
        $binary = (string) ob_get_clean();
        unset($out);

        return $binary !== '' ? $binary : null;
    }

    /**
     * @return array<int, array<int, bool>>|null
     */
    private static function encodeMatrix(string $text): ?array
    {
        $bytes = array_values(unpack('C*', $text) ?: []);
        $len = count($bytes);

        $version = null;
        foreach (self::VERSIONS_H as $v => $spec) {
            $lenBits = $v <= 9 ? 8 : 16;
            $neededBits = 4 + $lenBits + ($len * 8);
            if ($neededBits <= $spec['data'] * 8) {
                $version = $v;
                break;
            }
        }
        if ($version === null) {
            return null;
        }

        $spec = self::VERSIONS_H[$version];
        $bits = [];
        // Mode indicator: Byte mode (0100)
        self::appendBits($bits, 0b0100, 4);
        // Character count indicator
        self::appendBits($bits, $len, $version <= 9 ? 8 : 16);
        foreach ($bytes as $b) {
            self::appendBits($bits, $b, 8);
        }

        $maxDataBits = $spec['data'] * 8;
        $termLen = min(4, $maxDataBits - count($bits));
        self::appendBits($bits, 0, $termLen);
        while (count($bits) % 8 !== 0) {
            $bits[] = 0;
        }

        $dataBytes = [];
        for ($i = 0; $i < count($bits); $i += 8) {
            $val = 0;
            for ($j = 0; $j < 8; $j++) {
                $val = ($val << 1) | $bits[$i + $j];
            }
            $dataBytes[] = $val;
        }
        $padToggle = true;
        while (count($dataBytes) < $spec['data']) {
            $dataBytes[] = $padToggle ? 0xEC : 0x11;
            $padToggle = !$padToggle;
        }

        $dataBlocks = [];
        $ecBlocks = [];
        $offset = 0;
        $genPoly = self::rsGeneratorPoly($spec['ecPerBlock']);
        foreach ($spec['blocks'] as $grp) {
            for ($bIdx = 0; $bIdx < $grp['count']; $bIdx++) {
                $blk = array_slice($dataBytes, $offset, $grp['data']);
                $offset += $grp['data'];
                $dataBlocks[] = $blk;
                $ecBlocks[] = self::rsComputeRemainder($blk, $genPoly, $spec['ecPerBlock']);
            }
        }

        $codewords = [];
        $maxBlkLen = max(array_map('count', $dataBlocks));
        for ($i = 0; $i < $maxBlkLen; $i++) {
            foreach ($dataBlocks as $blk) {
                if (isset($blk[$i])) {
                    $codewords[] = $blk[$i];
                }
            }
        }
        for ($i = 0; $i < $spec['ecPerBlock']; $i++) {
            foreach ($ecBlocks as $ec) {
                if (isset($ec[$i])) {
                    $codewords[] = $ec[$i];
                }
            }
        }

        $size = $spec['size'];
        $matrix = array_fill(0, $size, array_fill(0, $size, false));
        $isFunc = array_fill(0, $size, array_fill(0, $size, false));

        self::drawFinder($matrix, $isFunc, 0, 0, $size);
        self::drawFinder($matrix, $isFunc, 0, $size - 7, $size);
        self::drawFinder($matrix, $isFunc, $size - 7, 0, $size);

        for ($i = 8; $i < $size - 8; $i++) {
            $dark = ($i % 2 === 0);
            $matrix[6][$i] = $dark;
            $isFunc[6][$i] = true;
            $matrix[$i][6] = $dark;
            $isFunc[$i][6] = true;
        }

        $align = $spec['align'];
        $lastAlign = !empty($align) ? $align[count($align) - 1] : -1;
        foreach ($align as $r) {
            foreach ($align as $c) {
                // Chỉ bỏ qua 3 góc trùng Finder Pattern; KHÔNG bỏ qua các alignment nằm trên hàng/cột timing (r=6 hoặc c=6) ở Version >= 7!
                if (
                    ($r === 6 && $c === 6)
                    || ($r === 6 && $c === $lastAlign)
                    || ($r === $lastAlign && $c === 6)
                ) {
                    continue;
                }
                self::drawAlignment($matrix, $isFunc, $r, $c);
            }
        }

        $matrix[$size - 8][8] = true;
        $isFunc[$size - 8][8] = true;

        self::reserveFormatInfo($isFunc, $size);
        if ($version >= 7) {
            self::drawVersionInfo($matrix, $isFunc, $size, self::VERSION_BITS[$version]);
        }

        $allBits = [];
        foreach ($codewords as $cw) {
            for ($b = 7; $b >= 0; $b--) {
                $allBits[] = (($cw >> $b) & 1) === 1;
            }
        }

        $bitIdx = 0;
        $upward = true;
        for ($col = $size - 1; $col >= 1; $col -= 2) {
            if ($col === 6) {
                $col = 5;
            }
            for ($step = 0; $step < $size; $step++) {
                $row = $upward ? ($size - 1 - $step) : $step;
                for ($dx = 0; $dx < 2; $dx++) {
                    $c = $col - $dx;
                    if (!$isFunc[$row][$c]) {
                        $matrix[$row][$c] = $allBits[$bitIdx] ?? false;
                        $bitIdx++;
                    }
                }
            }
            $upward = !$upward;
        }

        $mask = 0;
        for ($r = 0; $r < $size; $r++) {
            for ($c = 0; $c < $size; $c++) {
                if (!$isFunc[$r][$c] && (($r + $c) % 2 === 0)) {
                    $matrix[$r][$c] = !$matrix[$r][$c];
                }
            }
        }
        self::drawFormatInfo($matrix, $size, self::FORMAT_BITS_H[$mask]);

        return $matrix;
    }

    /** @param array<int, int> $bits */
    private static function appendBits(array &$bits, int $val, int $len): void
    {
        for ($i = $len - 1; $i >= 0; $i--) {
            $bits[] = ($val >> $i) & 1;
        }
    }

    /**
     * @param array<int, array<int, bool>> $matrix
     * @param array<int, array<int, bool>> $isFunc
     */
    private static function drawFinder(array &$matrix, array &$isFunc, int $top, int $left, int $size): void
    {
        for ($dr = -1; $dr <= 7; $dr++) {
            for ($dc = -1; $dc <= 7; $dc++) {
                $r = $top + $dr;
                $c = $left + $dc;
                if ($r < 0 || $r >= $size || $c < 0 || $c >= $size) {
                    continue;
                }
                $inBorder = ($dr >= 0 && $dr <= 6 && $dc >= 0 && $dc <= 6);
                $isDark = $inBorder && (
                    $dr === 0 || $dr === 6 || $dc === 0 || $dc === 6
                    || ($dr >= 2 && $dr <= 4 && $dc >= 2 && $dc <= 4)
                );
                $matrix[$r][$c] = $isDark;
                $isFunc[$r][$c] = true;
            }
        }
    }

    /**
     * @param array<int, array<int, bool>> $matrix
     * @param array<int, array<int, bool>> $isFunc
     */
    private static function drawAlignment(array &$matrix, array &$isFunc, int $centerR, int $centerC): void
    {
        for ($dr = -2; $dr <= 2; $dr++) {
            for ($dc = -2; $dc <= 2; $dc++) {
                $dist = max(abs($dr), abs($dc));
                $matrix[$centerR + $dr][$centerC + $dc] = ($dist !== 1);
                $isFunc[$centerR + $dr][$centerC + $dc] = true;
            }
        }
    }

    /** @param array<int, array<int, bool>> $isFunc */
    private static function reserveFormatInfo(array &$isFunc, int $size): void
    {
        for ($i = 0; $i <= 8; $i++) {
            $isFunc[8][$i] = true;
            $isFunc[$i][8] = true;
        }
        for ($i = $size - 8; $i < $size; $i++) {
            $isFunc[8][$i] = true;
            $isFunc[$i][8] = true;
        }
    }

    /** @param array<int, array<int, bool>> $matrix */
    private static function drawFormatInfo(array &$matrix, int $size, int $bits): void
    {
        // Bản sao 1 (quanh finder góc trên trái): bit 14 (MSB) -> bit 0 (LSB)
        for ($i = 0; $i <= 5; $i++) {
            $matrix[8][$i] = (($bits >> (14 - $i)) & 1) === 1;
        }
        $matrix[8][7] = (($bits >> 8) & 1) === 1;
        $matrix[8][8] = (($bits >> 7) & 1) === 1;
        $matrix[7][8] = (($bits >> 6) & 1) === 1;
        for ($i = 9; $i <= 14; $i++) {
            $matrix[14 - $i][8] = (($bits >> (14 - $i)) & 1) === 1;
        }

        // Bản sao 2a (dọc cạnh trái dưới): (size-1, 8) = bit 14 .. (size-7, 8) = bit 8
        // KHÔNG ghi đè dark module cố định tại (size-8, 8)
        for ($i = 0; $i <= 6; $i++) {
            $matrix[$size - 1 - $i][8] = (($bits >> (14 - $i)) & 1) === 1;
        }
        $matrix[$size - 8][8] = true;

        // Bản sao 2b (ngang cạnh trên phải): (8, size-8) = bit 7 .. (8, size-1) = bit 0
        for ($i = 0; $i <= 7; $i++) {
            $matrix[8][$size - 8 + $i] = (($bits >> (7 - $i)) & 1) === 1;
        }
    }

    /**
     * @param array<int, array<int, bool>> $matrix
     * @param array<int, array<int, bool>> $isFunc
     */
    private static function drawVersionInfo(array &$matrix, array &$isFunc, int $size, int $bits): void
    {
        for ($i = 0; $i < 18; $i++) {
            $bit = (($bits >> $i) & 1) === 1;
            $r = intdiv($i, 3);
            $c = $size - 11 + ($i % 3);
            $matrix[$r][$c] = $bit;
            $isFunc[$r][$c] = true;
            $matrix[$c][$r] = $bit;
            $isFunc[$c][$r] = true;
        }
    }

    /** @return array<int, int> */
    private static function rsGeneratorPoly(int $degree): array
    {
        $poly = [1];
        $root = 1;
        for ($i = 0; $i < $degree; $i++) {
            $next = array_fill(0, count($poly) + 1, 0);
            for ($j = 0; $j < count($poly); $j++) {
                $next[$j] ^= $poly[$j];
                $next[$j + 1] ^= self::gfMul($poly[$j], $root);
            }
            $poly = $next;
            $root = self::gfMul($root, 2);
        }
        return $poly;
    }

    /**
     * @param array<int, int> $data
     * @param array<int, int> $genPoly
     * @return array<int, int>
     */
    private static function rsComputeRemainder(array $data, array $genPoly, int $degree): array
    {
        $rem = array_fill(0, $degree, 0);
        foreach ($data as $byte) {
            $factor = $byte ^ array_shift($rem);
            $rem[] = 0;
            for ($i = 0; $i < $degree; $i++) {
                $rem[$i] ^= self::gfMul($genPoly[$i + 1], $factor);
            }
        }
        return $rem;
    }

    private static function gfMul(int $a, int $b): int
    {
        $res = 0;
        for ($i = 0; $i < 8; $i++) {
            if (($b & 1) !== 0) {
                $res ^= $a;
            }
            $hi = ($a & 0x80) !== 0;
            $a = ($a << 1) & 0xFF;
            if ($hi) {
                $a ^= 0x11D & 0xFF;
            }
            $b >>= 1;
        }
        return $res;
    }
}
