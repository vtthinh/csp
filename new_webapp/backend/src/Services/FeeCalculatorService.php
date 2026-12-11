<?php
declare(strict_types=1);

namespace App\Services;

use PDO;

/**
 * Dịch vụ tính phí hợp nhất (Single Source of Truth) cho cả Báo giá (bg.docx) & Thông báo nộp tiền (TBP).
 * - Đọc biểu phí chuẩn từ bảng tbltbp, tblqcvn, tblpt7 (khớp logic ModBaoPhi.vb & frmBaogia.vb).
 * - Áp dụng thống nhất mức Phí đánh giá mẫu sản phẩm cho PT3 + SXTN = fee_sxtn_sample_price_v2 (2.100.000 đ)
 *   từ mốc fee_effective_date_v2 (2026-07-30) cho CẢ Báo giá và Thông báo phí.
 * - Đọc toàn bộ cấu hình từ cnhq_settings:
 *   + fee_effective_date_v2 (mốc chuyển dongia -> dongia2 & 2.100.000 đ cho mẫu SXTN)
 *   + fee_sxtn_sample_price_v2 (đơn giá đánh giá mẫu sản phẩm PT3 & SXTN, mặc định 2100000)
 *   + fee_vat_rate (thuế suất VAT %)
 *   + pt7_method_fee_mode ('lot_count' theo ModBaoPhi | 'dk_ktcl_distinct' theo frmTbp)
 *   + bank_account_unified (tài khoản ngân hàng MSB Hà Nội thống nhất 3 miền)
 *   + signing_leader_name / signing_leader_title_gcn / signing_leader_title_tbp
 */
final class FeeCalculatorService
{
    /**
     * Đọc toàn bộ cấu hình tài chính & văn bản từ cnhq_settings.
     *
     * @return array<string, mixed>
     */
    public static function loadBillingSettings(PDO $pdo): array
    {
        $defaults = [
            'fee_effective_date_v2' => '2026-07-30',
            'fee_sxtn_sample_price_v2' => 2100000.0,
            'fee_vat_rate' => 10.0,
            'pt7_method_fee_mode' => 'lot_count',
            'bank_account_unified' => [
                'bank_name' => 'Ngân hàng TMCP Hàng Hải Việt Nam (MSB) - Chi nhánh Hà Nội',
                'account_name' => 'Trung tâm Đo lường Chất lượng Viễn thông',
                'account_number' => '',
            ],
            'signing_leader_name' => '',
            'signing_leader_title_gcn' => 'GIÁM ĐỐC',
            'signing_leader_title_tbp' => 'KT. GIÁM ĐỐC',
            'qr_api_endpoint' => 'https://api-dashboard.tqc.gov.vn/api/qr/generate',
        ];

        try {
            $rows = $pdo->query('SELECT setting_key, setting_value, value_type FROM cnhq_settings')->fetchAll();
            foreach ($rows as $r) {
                $k = (string) $r['setting_key'];
                if (!array_key_exists($k, $defaults)) {
                    continue;
                }
                $raw = (string) ($r['setting_value'] ?? '');
                $type = (string) ($r['value_type'] ?? 'string');
                if ($type === 'json') {
                    $decoded = json_decode($raw, true);
                    if (is_array($decoded)) {
                        $defaults[$k] = array_merge((array) $defaults[$k], $decoded);
                    }
                } elseif ($type === 'decimal' || $type === 'int') {
                    if (is_numeric($raw)) {
                        $defaults[$k] = (float) $raw;
                    }
                } elseif ($raw !== '') {
                    $defaults[$k] = $raw;
                }
            }
        } catch (\Throwable) {
            // Giữ giá trị mặc định nếu bảng chưa sẵn sàng
        }

        return $defaults;
    }

    /**
     * Tính danh sách khoản phí chi tiết & tổng tiền cho một tập sản phẩm của hồ sơ/đợt.
     *
     * @param array<string, mixed> $dossier
     * @param array<int, array<string, mixed>> $products Mỗi SP nên kèm qcvns[], factories[], pt7_lot (nếu có)
     * @return array<string, mixed>
     */
    public static function calculate(PDO $pdo, array $dossier, array $products, ?string $referenceDate = null): array
    {
        $settings = self::loadBillingSettings($pdo);
        $refDate = $referenceDate ?: ((string) ($dossier['ngay_tiep_nhan'] ?? $dossier['ngay_dang_ky'] ?? date('Y-m-d')));
        // Thống nhất áp dụng hoàn toàn biểu phí mới (từ 2027), bỏ nhánh biểu phí cũ
        $useV2 = true;
        $vatRate = (float) $settings['fee_vat_rate'];
        $pt7Mode = (string) $settings['pt7_method_fee_mode'];
        $sxtnSamplePrice = (float) $settings['fee_sxtn_sample_price_v2'];

        // Nếu Combo toàn phần -> 0đ (không phát hành TBP riêng)
        $combo = trim((string) ($dossier['hinhthuc_combo'] ?? 'Không Combo'));
        if ($combo === 'Combo toàn phần') {
            return [
                'items' => [],
                'subtotal' => 0.0,
                'vat_rate' => $vatRate,
                'vat_amount' => 0.0,
                'total_after_vat' => 0.0,
                'total_in_words' => 'Không đồng',
                'pricing_version' => $useV2 ? 'v2_after_' . $effectiveV2 : 'v1_before_' . $effectiveV2,
                'reference_date' => $refDate,
                'pt7_mode' => $pt7Mode,
                'is_full_combo' => true,
                'bank_account' => $settings['bank_account_unified'],
                'signing_leader' => [
                    'name' => $settings['signing_leader_name'],
                    'title_tbp' => $settings['signing_leader_title_tbp'],
                ],
            ];
        }

        // Nạp bảng đơn giá QCVN từ tblqcvn
        $qcvnPrices = self::loadQcvnPrices($pdo, $useV2);

        // Nạp bảng biểu phí PT7 theo kích cỡ lô hàng từ tblpt7
        $pt7Tiers = self::loadPt7Tiers($pdo);

        // Nạp bảng biểu phí PT5 / PT3 không ISO theo quy mô nhân sự từ tblpt5
        $pt5Tiers = self::loadPt5Tiers($pdo);

        // Lọc sản phẩm có cờ cap_tbp = 1
        $billableProducts = array_values(array_filter(
            $products,
            static fn (array $p): bool => !isset($p['cap_tbp']) || (bool) $p['cap_tbp']
        ));

        if (empty($billableProducts)) {
            return [
                'items' => [],
                'subtotal' => 0.0,
                'vat_rate' => $vatRate,
                'vat_amount' => 0.0,
                'total_after_vat' => 0.0,
                'total_in_words' => 'Không đồng',
                'pricing_version' => $useV2 ? 'v2_after_' . $effectiveV2 : 'v1_before_' . $effectiveV2,
                'reference_date' => $refDate,
                'pt7_mode' => $pt7Mode,
                'is_full_combo' => false,
                'bank_account' => $settings['bank_account_unified'],
                'signing_leader' => [
                    'name' => $settings['signing_leader_name'],
                    'title_tbp' => $settings['signing_leader_title_tbp'],
                ],
            ];
        }

        // Nhóm sản phẩm theo phương thức chứng nhận (thường mỗi hồ sơ/đợt chỉ có 1 PT)
        $byPt = [];
        foreach ($billableProducts as $p) {
            $pt = trim((string) ($p['phuong_thuc_chung_nhan'] ?? '3'));
            if ($pt === '') {
                $pt = '3';
            }
            $byPt[$pt][] = $p;
        }

        $items = [];
        $globalRowIdx = 0;

        foreach ($byPt as $ptKey => $groupProducts) {
            $pt = (string) $ptKey;
            $groupCount = count($groupProducts);
            $distinctIsos = self::collectDistinctIsos($groupProducts);
            $hasIso = !empty($distinctIsos);
            $tqcLayMau = !empty($dossier['tqc_lay_mau']);
            $hasSxtn = self::groupHasSxtn($groupProducts);

            // PT3 không có ISO (tương đương PT5): BẮT BUỘC phải có quy mô nhân sự DN (quymo) tra bảng tblpt5
            $matchedPt5 = null;
            if (($pt === '3' || $pt === '5') && !$hasIso) {
                $quymo = self::resolveEnterpriseQuymo($pdo, $dossier);
                if ($quymo === '') {
                    throw new \DomainException(
                        'Hồ sơ Phương thức 3 không có chứng chỉ ISO: Bắt buộc nhập Quy mô nhân sự doanh nghiệp (quymo) trước khi tính phí.'
                    );
                }
                $matchedPt5 = self::matchPt5Tier($quymo, $pt5Tiers);
                if ($matchedPt5 === null) {
                    throw new \DomainException(
                        "Quy mô nhân sự \"{$quymo}\" không khớp biểu phí tblpt5. Vui lòng chọn đúng bậc quy mô (1-5, 6-10, ..., 276-425, Trên 425)."
                    );
                }
            }

            // Đọc cấu hình các khoản phí của phương thức từ tbltbp
            $tbpRows = self::loadTbpRows($pdo, (string) $pt, $hasIso, $tqcLayMau);

            if (!empty($tbpRows)) {
                $qcvnSummary = self::summarizeQcvns($groupProducts, $qcvnPrices);
                $pt7LotQtys = self::collectPt7LotQuantities($groupProducts);
                $pt7DistinctDk = self::collectPt7DistinctDk($groupProducts);

                foreach ($tbpRows as $row) {
                    $loaiphi = trim((string) ($row['loaiphi'] ?? ''));
                    $ghichu = trim((string) ($row['ghichu'] ?? ''));
                    $dongia = is_numeric($row['dongia'] ?? null) ? (float) $row['dongia'] : 0.0;

                    if ($loaiphi === '') {
                        continue;
                    }

                    // 1. Phí đánh giá sự phù hợp (theo QCVN từ tblqcvn)
                    if ($loaiphi === 'Phí đánh giá sự phù hợp') {
                        if (empty($qcvnSummary)) {
                            continue;
                        }
                        $globalRowIdx++;
                        if (count($qcvnSummary) === 1) {
                            $q = $qcvnSummary[0];
                            $lineTotal = round($q['price'] * $q['qty'], 0);
                            $items[] = [
                                'stt' => (string) $globalRowIdx,
                                'loaiphi' => $loaiphi . ' ' . $q['label'],
                                'dongia' => $q['price'],
                                'soluong' => (float) $q['qty'],
                                'thanhtien' => $lineTotal,
                                'is_active' => 1,
                                'ghichu' => 'Quy chuẩn áp dụng',
                            ];
                        } else {
                            // Dòng tiêu đề cha giống ModBaoPhi.vb & frmBaogia.vb
                            $items[] = [
                                'stt' => (string) $globalRowIdx,
                                'loaiphi' => $loaiphi,
                                'dongia' => null,
                                'soluong' => null,
                                'thanhtien' => null,
                                'is_active' => 1,
                                'ghichu' => '',
                            ];
                            foreach ($qcvnSummary as $qIdx => $q) {
                                $lineTotal = round($q['price'] * $q['qty'], 0);
                                $items[] = [
                                    'stt' => $globalRowIdx . '.' . ($qIdx + 1),
                                    'loaiphi' => $q['label'],
                                    'dongia' => $q['price'],
                                    'soluong' => (float) $q['qty'],
                                    'thanhtien' => $lineTotal,
                                    'is_active' => 1,
                                    'ghichu' => 'Quy chuẩn áp dụng',
                                ];
                            }
                        }
                        continue;
                    }

                    // 2. Phí đánh giá lô hàng (PT7 theo kích cỡ lô trong tblpt7)
                    if ($loaiphi === 'Phí đánh giá lô hàng') {
                        $matchedTiers = self::matchPt7Tiers($pt7LotQtys, $pt7Tiers);
                        if (empty($matchedTiers)) {
                            continue;
                        }
                        $globalRowIdx++;
                        if (count($matchedTiers) === 1) {
                            $t = $matchedTiers[0];
                            $lineTotal = round($t['dongia'] * $t['soluong'], 0);
                            $items[] = [
                                'stt' => (string) $globalRowIdx,
                                'loaiphi' => $loaiphi . ': ' . $t['label'],
                                'dongia' => $t['dongia'],
                                'soluong' => (float) $t['soluong'],
                                'thanhtien' => $lineTotal,
                                'is_active' => 1,
                                'ghichu' => $t['label'],
                            ];
                        } else {
                            $items[] = [
                                'stt' => (string) $globalRowIdx,
                                'loaiphi' => $loaiphi,
                                'dongia' => null,
                                'soluong' => null,
                                'thanhtien' => null,
                                'is_active' => 1,
                                'ghichu' => '',
                            ];
                            foreach ($matchedTiers as $tIdx => $t) {
                                $lineTotal = round($t['dongia'] * $t['soluong'], 0);
                                $items[] = [
                                    'stt' => $globalRowIdx . '.' . ($tIdx + 1),
                                    'loaiphi' => $t['label'],
                                    'dongia' => $t['dongia'],
                                    'soluong' => (float) $t['soluong'],
                                    'thanhtien' => $lineTotal,
                                    'is_active' => 1,
                                    'ghichu' => 'Lô sản phẩm',
                                ];
                            }
                        }
                        continue;
                    }

                    // 3. Phí xem xét phương thức
                    if ($loaiphi === 'Phí xem xét phương thức') {
                        $globalRowIdx++;
                        if ($pt === '1' || $pt === '3') {
                            if (!$hasIso) {
                                $ghichu = 'Quy trình sản xuất';
                                $qty = 1;
                            } else {
                                $qty = max(1, count($distinctIsos));
                            }
                        } elseif ($pt === '7') {
                            $qty = $pt7Mode === 'dk_ktcl_distinct'
                                ? max(1, count($pt7DistinctDk))
                                : $groupCount;
                        } else {
                            $qty = 1;
                        }
                        $items[] = [
                            'stt' => (string) $globalRowIdx,
                            'loaiphi' => $loaiphi,
                            'dongia' => $dongia,
                            'soluong' => (float) $qty,
                            'thanhtien' => round($dongia * $qty, 0),
                            'is_active' => 1,
                            'ghichu' => $ghichu,
                        ];
                        continue;
                    }

                    // 4. Các khoản phí còn lại từ tbltbp (Phí đánh giá mẫu sản phẩm, Phí cấp giấy, Phí lấy mẫu, Phí đánh giá quá trình SX...)
                    $globalRowIdx++;
                    $qty = $groupCount;
                    $loaiphiNorm = mb_strtolower(preg_replace('/\s+/u', ' ', $loaiphi) ?: $loaiphi, 'UTF-8');

                    // PT3 không ISO (hoặc PT5): tra đơn giá Phí đánh giá quá trình sản xuất từ tblpt5 theo quy mô nhân sự
                    if (
                        $matchedPt5 !== null
                        && $loaiphiNorm === mb_strtolower('Phí đánh giá quá trình sản xuất xét cấp giấy Chứng nhận hợp quy', 'UTF-8')
                    ) {
                        $dongia = $matchedPt5['dongia'];
                        $qty = 1;
                        $ghichu = $dongia > 0
                            ? "Quy mô {$matchedPt5['quymo']} nhân sự"
                            : "Quy mô {$matchedPt5['quymo']} nhân sự (nhập đơn giá theo thỏa thuận)";
                    }

                    // Áp dụng đồng nhất đơn giá 2.100.000 đ (fee_sxtn_sample_price_v2) cho
                    // "Phí đánh giá mẫu sản phẩm" đối với PT3 & SXTN từ mốc hiệu lực v2 (khớp ModBaoPhi.vb)
                    if (
                        $useV2
                        && $loaiphiNorm === 'phí đánh giá mẫu sản phẩm'
                        && ($pt === '3' && $hasSxtn)
                    ) {
                        $dongia = $sxtnSamplePrice;
                    }

                    $items[] = [
                        'stt' => (string) $globalRowIdx,
                        'loaiphi' => $loaiphi,
                        'dongia' => $dongia,
                        'soluong' => (float) $qty,
                        'thanhtien' => round($dongia * $qty, 0),
                        'is_active' => 1,
                        'ghichu' => $ghichu,
                    ];
                }
            } else {
                // Fallback an toàn nếu bảng tbltbp trống (môi trường test chưa nạp danh mục biểu phí)
                $qcvnSummary = self::summarizeQcvns($groupProducts, $qcvnPrices);
                foreach ($qcvnSummary as $q) {
                    $globalRowIdx++;
                    $items[] = [
                        'stt' => (string) $globalRowIdx,
                        'loaiphi' => 'Phí đánh giá sự phù hợp ' . $q['label'],
                        'dongia' => $q['price'],
                        'soluong' => (float) $q['qty'],
                        'thanhtien' => round($q['price'] * $q['qty'], 0),
                        'is_active' => 1,
                        'ghichu' => 'Quy chuẩn áp dụng',
                    ];
                }
                if ($pt === '3' && $hasSxtn) {
                    $globalRowIdx++;
                    $items[] = [
                        'stt' => (string) $globalRowIdx,
                        'loaiphi' => 'Phí đánh giá mẫu sản phẩm',
                        'dongia' => $sxtnSamplePrice,
                        'soluong' => (float) $groupCount,
                        'thanhtien' => round($sxtnSamplePrice * $groupCount, 0),
                        'is_active' => 1,
                        'ghichu' => 'Mẫu sản phẩm',
                    ];
                }
            }
        }

        $subtotal = 0.0;
        foreach ($items as $it) {
            if (!empty($it['is_active']) && $it['thanhtien'] !== null) {
                $subtotal += (float) $it['thanhtien'];
            }
        }
        $subtotal = round($subtotal, 0);
        $vatAmount = round($subtotal * ($vatRate / 100.0), 0);
        $totalAfterVat = $subtotal + $vatAmount;

        return [
            'items' => $items,
            'subtotal' => $subtotal,
            'vat_rate' => $vatRate,
            'vat_amount' => $vatAmount,
            'total_after_vat' => $totalAfterVat,
            'total_in_words' => self::numberToVietnameseWords((int) $totalAfterVat),
            'pricing_version' => $useV2 ? 'v2_after_' . $effectiveV2 : 'v1_before_' . $effectiveV2,
            'reference_date' => $refDate,
            'pt7_mode' => $pt7Mode,
            'is_full_combo' => false,
            'bank_account' => $settings['bank_account_unified'],
            'signing_leader' => [
                'name' => $settings['signing_leader_name'],
                'title_tbp' => $settings['signing_leader_title_tbp'],
            ],
        ];
    }

    /**
     * @return array<string, array{code: string, price: float}>
     */
    private static function loadQcvnPrices(PDO $pdo, bool $useV2): array
    {
        $map = [];
        try {
            foreach ($pdo->query('SELECT qcvn, dongia, dongia2 FROM tblqcvn') as $r) {
                $code = trim((string) ($r['qcvn'] ?? ''));
                if ($code === '') {
                    continue;
                }
                $key = mb_strtolower($code, 'UTF-8');
                $dg1 = is_numeric($r['dongia'] ?? null) ? (float) $r['dongia'] : 0.0;
                $dg2 = is_numeric($r['dongia2'] ?? null) ? (float) $r['dongia2'] : 0.0;
                $price = ($useV2 && $dg2 > 0) ? $dg2 : $dg1;
                if (!isset($map[$key]) || $price > $map[$key]['price']) {
                    $map[$key] = ['code' => $code, 'price' => $price];
                }
            }
        } catch (\Throwable) {
            // Bỏ qua nếu chưa có tblqcvn
        }
        return $map;
    }

    /**
     * @return array<int, array{loaiphi: string, dongia: mixed, ghichu: mixed}>
     */
    private static function loadTbpRows(PDO $pdo, string $pt, bool $hasIso, bool $tqcLayMau): array
    {
        try {
            $stmt = $pdo->prepare('SELECT loaiphi, dongia, ghichu FROM tbltbp WHERE pt = :pt ORDER BY id ASC');
            $stmt->execute([':pt' => $pt]);
            $rows = $stmt->fetchAll();
        } catch (\Throwable) {
            return [];
        }

        $excluded = [];
        if ($hasIso) {
            $excluded[] = mb_strtolower('Phí đánh giá quá trình sản xuất xét cấp giấy Chứng nhận hợp quy', 'UTF-8');
            if (!($pt === '3' && $tqcLayMau)) {
                $excluded[] = mb_strtolower('Phí lấy mẫu sản phẩm', 'UTF-8');
            }
        }

        return array_values(array_filter(
            $rows,
            static fn (array $r): bool => !in_array(
                mb_strtolower(preg_replace('/\s+/u', ' ', trim((string) ($r['loaiphi'] ?? ''))) ?: '', 'UTF-8'),
                $excluded,
                true
            )
        ));
    }

    /**
     * @return array<int, array{lohang: string, min: int, max: int, dongia: float}>
     */
    private static function loadPt7Tiers(PDO $pdo): array
    {
        $tiers = [];
        try {
            foreach ($pdo->query('SELECT lohang, dongia FROM tblpt7 ORDER BY id ASC') as $r) {
                $lh = trim((string) ($r['lohang'] ?? ''));
                $dg = is_numeric($r['dongia'] ?? null) ? (float) $r['dongia'] : 0.0;
                if ($lh === '') {
                    continue;
                }
                if (preg_match('/(\d+)\s*tới\s*(\d+)/u', $lh, $m) === 1) {
                    $tiers[] = ['lohang' => $lh, 'min' => (int) $m[1], 'max' => (int) $m[2], 'dongia' => $dg];
                } elseif (preg_match('/(\d+)\s*trở\s*lên/u', $lh, $m) === 1) {
                    $tiers[] = ['lohang' => $lh, 'min' => (int) $m[1], 'max' => 999999999, 'dongia' => $dg];
                }
            }
        } catch (\Throwable) {
            // Bỏ qua nếu chưa có tblpt7
        }
        return $tiers;
    }

    /**
     * @param array<int, array<string, mixed>> $products
     * @param array<string, array{code: string, price: float}> $qcvnPrices
     * @return array<int, array{label: string, price: float, qty: int}>
     */
    private static function summarizeQcvns(array $products, array $qcvnPrices): array
    {
        $counts = [];
        $labels = [];
        foreach ($products as $p) {
            $qList = [];
            if (!empty($p['qcvns']) && is_array($p['qcvns'])) {
                foreach ($p['qcvns'] as $q) {
                    $code = is_array($q) ? trim((string) ($q['qcvn_code'] ?? '')) : trim((string) $q);
                    if ($code !== '') {
                        $qList[] = $code;
                    }
                }
            } else {
                $qList = CertificateCodeService::splitQcvn((string) ($p['quy_chuan_ky_thuat'] ?? ''));
            }

            foreach (array_unique($qList) as $qCode) {
                $norm = mb_strtolower($qCode, 'UTF-8');
                $counts[$norm] = ($counts[$norm] ?? 0) + 1;
                $labels[$norm] = $qcvnPrices[$norm]['code'] ?? $qCode;
            }
        }

        ksort($counts);
        $out = [];
        foreach ($counts as $norm => $qty) {
            $out[] = [
                'label' => $labels[$norm],
                'price' => $qcvnPrices[$norm]['price'] ?? 0.0,
                'qty' => $qty,
            ];
        }
        return $out;
    }

    /**
     * @param array<int, array<string, mixed>> $products
     * @return array<int, string>
     */
    private static function collectDistinctIsos(array $products): array
    {
        $isos = [];
        foreach ($products as $p) {
            if (!empty($p['factories']) && is_array($p['factories'])) {
                foreach ($p['factories'] as $f) {
                    $rawIso = trim((string) ($f['so_gcn_iso_pt1'] ?? $f['chung_chi_iso'] ?? ''));
                    if ($rawIso === '') {
                        continue;
                    }
                    foreach (explode('#*', $rawIso) as $part) {
                        $iso = trim($part);
                        if ($iso !== '') {
                            $isos[mb_strtolower($iso, 'UTF-8')] = $iso;
                        }
                    }
                }
            }
            $flatIso = trim((string) ($p['so_gcn_iso_pt1'] ?? $p['chung_chi_iso'] ?? ''));
            if ($flatIso !== '') {
                foreach (explode('#*', $flatIso) as $part) {
                    $iso = trim($part);
                    if ($iso !== '') {
                        $isos[mb_strtolower($iso, 'UTF-8')] = $iso;
                    }
                }
            }
        }
        return array_values($isos);
    }

    /** @param array<int, array<string, mixed>> $products */
    private static function groupHasSxtn(array $products): bool
    {
        foreach ($products as $p) {
            $ng = mb_strtolower(trim((string) ($p['nguon_goc_nhap_khau_sxtn'] ?? '')), 'UTF-8');
            if ($ng === 'sxtn' || str_contains($ng, 'sxtn') || str_contains($ng, 'trong nước')) {
                return true;
            }
        }
        return false;
    }

    /**
     * @param array<int, array<string, mixed>> $products
     * @return array<int, int>
     */
    private static function collectPt7LotQuantities(array $products): array
    {
        $qtys = [];
        foreach ($products as $p) {
            $raw = trim((string) ($p['pt7_lot']['so_luong_sp_cua_lo_hang_pt7'] ?? $p['so_luong_sp_cua_lo_hang_pt7'] ?? ''));
            if ($raw === '') {
                continue;
            }
            foreach (preg_split('/[;,]+/', $raw) ?: [] as $part) {
                $num = (int) preg_replace('/[^0-9]/', '', $part);
                if ($num > 0) {
                    $qtys[] = $num;
                }
            }
        }
        return $qtys;
    }

    /**
     * @param array<int, array<string, mixed>> $products
     * @return array<string, bool>
     */
    private static function collectPt7DistinctDk(array $products): array
    {
        $dkSet = [];
        foreach ($products as $p) {
            $dk = trim((string) ($p['pt7_lot']['so_dang_ky_ktcl_pt7'] ?? $p['so_dang_ky_ktcl_pt7'] ?? ''));
            if ($dk !== '') {
                $dkSet[mb_strtolower($dk, 'UTF-8')] = true;
            }
        }
        return $dkSet;
    }

    /**
     * @param array<int, int> $qtys
     * @param array<int, array{lohang: string, min: int, max: int, dongia: float}> $tiers
     * @return array<int, array{label: string, dongia: float, soluong: int, min_qty: int}>
     */
    private static function matchPt7Tiers(array $qtys, array $tiers): array
    {
        $grouped = [];
        foreach ($qtys as $qty) {
            foreach ($tiers as $t) {
                if ($qty >= $t['min'] && $qty <= $t['max']) {
                    $key = $t['lohang'] . '|' . $t['dongia'];
                    if (!isset($grouped[$key])) {
                        $label = ($t['lohang'] === '500001 trở lên')
                            ? 'Lô hàng kích cỡ từ 500001 sản phẩm trở lên'
                            : "Lô hàng kích cỡ từ {$t['lohang']} sản phẩm";
                        $grouped[$key] = [
                            'label' => $label,
                            'dongia' => $t['dongia'],
                            'soluong' => 0,
                            'min_qty' => $qty,
                        ];
                    }
                    $grouped[$key]['soluong']++;
                    $grouped[$key]['min_qty'] = min($grouped[$key]['min_qty'], $qty);
                    break;
                }
            }
        }

        usort($grouped, static fn (array $a, array $b): int => $a['min_qty'] <=> $b['min_qty']);
        return array_values($grouped);
    }

    /**
     * @return array<int, array{quymo: string, min: int|null, max: int|null, dongia: float}>
     */
    private static function loadPt5Tiers(PDO $pdo): array
    {
        $tiers = [];
        try {
            foreach ($pdo->query('SELECT quymo, dongia FROM tblpt5 ORDER BY id ASC') as $r) {
                $qm = trim((string) ($r['quymo'] ?? ''));
                $dg = is_numeric($r['dongia'] ?? null) ? (float) $r['dongia'] : 0.0;
                if ($qm === '') {
                    continue;
                }
                $min = null;
                $max = null;
                if (preg_match('/^(\d+)\s*-\s*(\d+)$/u', $qm, $m) === 1) {
                    $min = (int) $m[1];
                    $max = (int) $m[2];
                } elseif (preg_match('/trên\s*(\d+)/iu', $qm, $m) === 1) {
                    $min = ((int) $m[1]) + 1;
                    $max = 999999999;
                }
                $tiers[] = ['quymo' => $qm, 'min' => $min, 'max' => $max, 'dongia' => $dg];
            }
        } catch (\Throwable) {
            // Bỏ qua nếu chưa có tblpt5
        }
        return $tiers;
    }

    /**
     * Lấy quy mô nhân sự doanh nghiệp từ hồ sơ hoặc trực tiếp từ tbldn1.quymo.
     *
     * @param array<string, mixed> $dossier
     */
    private static function resolveEnterpriseQuymo(PDO $pdo, array $dossier): string
    {
        $direct = trim((string) ($dossier['quymo'] ?? ''));
        if ($direct !== '') {
            return $direct;
        }

        try {
            $dn1Id = (int) ($dossier['dn1_id'] ?? 0);
            if ($dn1Id > 0) {
                $stmt = $pdo->prepare('SELECT quymo FROM tbldn1 WHERE id = :id LIMIT 1');
                $stmt->execute([':id' => $dn1Id]);
                $val = trim((string) ($stmt->fetchColumn() ?: ''));
                if ($val !== '') {
                    return $val;
                }
            }

            $mst = trim((string) ($dossier['ma_so_dn'] ?? ''));
            $dnVn = trim((string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''));
            if ($mst !== '' || $dnVn !== '') {
                $stmt = $pdo->prepare(
                    'SELECT quymo
                     FROM tbldn1
                     WHERE (quymo IS NOT NULL AND quymo <> "")
                       AND ((:mst <> "" AND ma_so_dn = :mst2) OR (:vn <> "" AND don_vi_de_nghi_cnhq_vn = :vn2))
                     LIMIT 1'
                );
                $stmt->execute([':mst' => $mst, ':mst2' => $mst, ':vn' => $dnVn, ':vn2' => $dnVn]);
                $val = trim((string) ($stmt->fetchColumn() ?: ''));
                if ($val !== '') {
                    return $val;
                }
            }
        } catch (\Throwable) {
            // Cột quymo chưa được thêm vào tbldn1
        }

        return '';
    }

    /**
     * @param array<int, array{quymo: string, min: int|null, max: int|null, dongia: float}> $tiers
     * @return array{quymo: string, min: int|null, max: int|null, dongia: float}|null
     */
    private static function matchPt5Tier(string $quymo, array $tiers): ?array
    {
        $norm = mb_strtolower(trim($quymo), 'UTF-8');
        foreach ($tiers as $t) {
            if (mb_strtolower($t['quymo'], 'UTF-8') === $norm) {
                return $t;
            }
        }
        if (ctype_digit($norm)) {
            $num = (int) $norm;
            foreach ($tiers as $t) {
                if ($t['min'] !== null && $t['max'] !== null && $num >= $t['min'] && $num <= $t['max']) {
                    return $t;
                }
            }
        }
        return null;
    }

    /**
     * Đọc số tiền thành chữ tiếng Việt chuẩn cho Báo giá & Thông báo nộp tiền.
     */
    public static function numberToVietnameseWords(int $number): string
    {
        if ($number <= 0) {
            return 'Không đồng';
        }
        $digits = ['không', 'một', 'hai', 'ba', 'bốn', 'năm', 'sáu', 'bảy', 'tám', 'chín'];
        $units = ['', 'nghìn', 'triệu', 'tỷ', 'nghìn tỷ', 'triệu tỷ'];

        $groups = [];
        $n = $number;
        while ($n > 0) {
            $groups[] = $n % 1000;
            $n = intdiv($n, 1000);
        }

        $parts = [];
        $totalGroups = count($groups);
        for ($i = $totalGroups - 1; $i >= 0; $i--) {
            $g = $groups[$i];
            if ($g === 0) {
                continue;
            }
            $isHighest = ($i === $totalGroups - 1);
            $hundreds = intdiv($g, 100);
            $tens = intdiv($g % 100, 10);
            $ones = $g % 10;

            $seg = [];
            if ($hundreds > 0 || !$isHighest) {
                $seg[] = $digits[$hundreds] . ' trăm';
            }
            if ($tens === 0 && $ones > 0 && ($hundreds > 0 || !$isHighest)) {
                $seg[] = 'linh';
            } elseif ($tens === 1) {
                $seg[] = 'mười';
            } elseif ($tens > 1) {
                $seg[] = $digits[$tens] . ' mươi';
            }

            if ($ones > 0) {
                if ($ones === 1 && $tens > 1) {
                    $seg[] = 'mốt';
                } elseif ($ones === 5 && $tens >= 1) {
                    $seg[] = 'lăm';
                } else {
                    $seg[] = $digits[$ones];
                }
            }

            if ($units[$i] !== '') {
                $seg[] = $units[$i];
            }
            $parts[] = implode(' ', $seg);
        }

        $text = trim(implode(' ', $parts)) . ' đồng';
        return mb_strtoupper(mb_substr($text, 0, 1, 'UTF-8'), 'UTF-8') . mb_substr($text, 1, null, 'UTF-8');
    }
}
