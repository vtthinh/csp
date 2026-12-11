<?php
declare(strict_types=1);

namespace App\Services;

use App\Core\Response;
use PDO;

/**
 * Kiểm tra các trường dữ liệu trong các bảng cnhq_* bắt buộc khác NULL và khác Empty
 * theo cấu hình `required_fields_tdnb` trong cnhq_settings ngay tại thời điểm chuyển Thẩm định nội bộ.
 */
final class RequiredFieldValidator
{
    /**
     * Danh mục các trường hợp lệ thuộc các bảng cnhq_* có thể cấu hình bắt buộc.
     *
     * @return array<int, array<string, mixed>>
     */
    public static function getCatalog(): array
    {
        return [
            [
                'table' => 'cnhq_dossiers',
                'group_label' => 'Hồ sơ, Doanh nghiệp & Liên hệ',
                'note' => 'Kiểm tra ở cấp hồ sơ chung trước khi chuyển Thẩm định nội bộ.',
                'fields' => [
                    ['key' => 'cnhq_dossiers.so_ho_so', 'label' => 'Số hồ sơ'],
                    ['key' => 'cnhq_dossiers.ngay_dang_ky', 'label' => 'Ngày đăng ký'],
                    ['key' => 'cnhq_dossiers.ngay_tiep_nhan', 'label' => 'Ngày tiếp nhận chính thức'],
                    ['key' => 'cnhq_dossiers.hinh_thuc_nop_hs', 'label' => 'Hình thức nộp hồ sơ'],
                    ['key' => 'cnhq_dossiers.loaihinh_dn_cnhq', 'label' => 'Loại hình ĐN CNHQ'],
                    ['key' => 'cnhq_dossiers.hsgom', 'label' => 'Hồ sơ gồm (thành phần HS)'],
                    ['key' => 'cnhq_dossiers.tra_kq_tai', 'label' => 'Trả kết quả tại'],
                    ['key' => 'cnhq_dossiers.hinh_thuc_tra', 'label' => 'Hình thức trả kết quả'],
                    ['key' => 'cnhq_dossiers.don_vi_de_nghi_cnhq_vn', 'label' => 'Đơn vị đề nghị CNHQ (VN)'],
                    ['key' => 'cnhq_dossiers.don_vi_de_nghi_cnhq_en', 'label' => 'Đơn vị đề nghị CNHQ (EN)'],
                    ['key' => 'cnhq_dossiers.ma_so_dn', 'label' => 'Mã số doanh nghiệp / MST'],
                    ['key' => 'cnhq_dossiers.quymo', 'label' => 'Quy mô nhân sự doanh nghiệp'],
                    ['key' => 'cnhq_dossiers.dia_chi_dang_ky_kinh_doanh', 'label' => 'Địa chỉ ĐKKD (VN)'],
                    ['key' => 'cnhq_dossiers.dia_chi_en', 'label' => 'Địa chỉ ĐKKD (EN)'],
                    ['key' => 'cnhq_dossiers.email_nhan_hoa_don', 'label' => 'Email nhận hóa đơn'],
                    ['key' => 'cnhq_dossiers.ten_don_vi_bao_phi', 'label' => 'Tên đơn vị báo phí'],
                    ['key' => 'cnhq_dossiers.ma_so_dn_bao_phi', 'label' => 'MST đơn vị báo phí'],
                    ['key' => 'cnhq_dossiers.dia_chi_dkkd_don_vi_bao_phi', 'label' => 'Địa chỉ ĐKKD đơn vị báo phí'],
                    ['key' => 'cnhq_dossiers.email_dvbp', 'label' => 'Email đơn vị báo phí'],
                    ['key' => 'cnhq_dossiers.nguoi_lien_he', 'label' => 'Người liên hệ'],
                    ['key' => 'cnhq_dossiers.so_dien_thoai', 'label' => 'Số điện thoại liên hệ'],
                    ['key' => 'cnhq_dossiers.email_nlh', 'label' => 'Email người liên hệ'],
                    ['key' => 'cnhq_dossiers.cccd', 'label' => 'Số CCCD/CMND'],
                    ['key' => 'cnhq_dossiers.nguoi_xu_ly', 'label' => 'Người xử lý (NXL)'],
                    ['key' => 'cnhq_dossiers.nguoi_tham_dinh', 'label' => 'Người thẩm định nội bộ (NTĐ)'],
                    ['key' => 'cnhq_dossiers.deadline', 'label' => 'Hạn xử lý (Deadline)'],
                ],
            ],
            [
                'table' => 'cnhq_products',
                'group_label' => 'Sản phẩm trong đợt chuyển Thẩm định nội bộ',
                'note' => 'Kiểm tra từng sản phẩm được chọn chuyển Thẩm định nội bộ.',
                'fields' => [
                    ['key' => 'cnhq_products.ten_san_pham_vn', 'label' => 'Tên sản phẩm (VN)'],
                    ['key' => 'cnhq_products.ten_san_pham_en', 'label' => 'Tên sản phẩm (EN)'],
                    ['key' => 'cnhq_products.ky_hieu', 'label' => 'Ký hiệu / Model'],
                    ['key' => 'cnhq_products.nhanhieu', 'label' => 'Nhãn hiệu'],
                    ['key' => 'cnhq_products.thong_tin_bo_sung', 'label' => 'Thông tin bổ sung sản phẩm'],
                    ['key' => 'cnhq_products.ma_hs', 'label' => 'Mã HS'],
                    ['key' => 'cnhq_products.hang_san_xuat_vn', 'label' => 'Hãng sản xuất (VN)'],
                    ['key' => 'cnhq_products.hang_san_xuat_en', 'label' => 'Hãng sản xuất (EN)'],
                    ['key' => 'cnhq_products.phuong_thuc_chung_nhan', 'label' => 'Phương thức chứng nhận'],
                    ['key' => 'cnhq_products.nguon_goc_nhap_khau_sxtn', 'label' => 'Nguồn gốc (Nhập khẩu / SXTN)'],
                    ['key' => 'cnhq_products.ma_loai_hinh_s', 'label' => 'Mã loại hình S'],
                    ['key' => 'cnhq_products.ma_nhom_san_pham_ppp', 'label' => 'Mã nhóm sản phẩm PPP'],
                    ['key' => 'cnhq_products.ma_nguon_goc_tl', 'label' => 'Mã nguồn gốc TL'],
                    ['key' => 'cnhq_products.quy_chuan_ky_thuat', 'label' => 'Quy chuẩn kỹ thuật (QCVN)'],
                    ['key' => 'cnhq_products.ghi_chu_qcvn', 'label' => 'Ghi chú QCVN'],
                ],
            ],
            [
                'table' => 'cnhq_product_test_reports',
                'group_label' => 'Kết quả đo kiểm',
                'note' => 'Mỗi sản phẩm trong đợt phải có ít nhất 1 Kết quả đo kiểm và các thông tin đã chọn phải được nhập đầy đủ.',
                'fields' => [
                    ['key' => 'cnhq_product_test_reports.ten_don_vi_do_kiem_vn', 'label' => 'Đơn vị đo kiểm (VN)'],
                    ['key' => 'cnhq_product_test_reports.ten_don_vi_do_kiem_en', 'label' => 'Đơn vị đo kiểm (EN)'],
                    ['key' => 'cnhq_product_test_reports.nguon_goc_sp_mau', 'label' => 'Nguồn gốc mẫu đo kiểm'],
                    ['key' => 'cnhq_product_test_reports.serial_mau_san_pham_do_kiem', 'label' => 'Serial mẫu đo kiểm'],
                    ['key' => 'cnhq_product_test_reports.so_ket_qua_do_kiem', 'label' => 'Số kết quả đo kiểm'],
                    ['key' => 'cnhq_product_test_reports.ngay_cap_ket_qua_do', 'label' => 'Ngày cấp KQĐK'],
                ],
            ],
            [
                'table' => 'cnhq_product_factories',
                'group_label' => 'Nhà máy sản xuất & Chứng chỉ ISO',
                'note' => 'Mỗi sản phẩm trong đợt phải có ít nhất 1 Nhà máy/ISO và các thông tin đã chọn phải được nhập đầy đủ.',
                'fields' => [
                    ['key' => 'cnhq_product_factories.nha_may_san_xuat', 'label' => 'Nhà máy sản xuất'],
                    ['key' => 'cnhq_product_factories.dia_chi_noi_san_xuat', 'label' => 'Địa chỉ nơi sản xuất'],
                    ['key' => 'cnhq_product_factories.so_gcn_iso_pt1', 'label' => 'Số GCN ISO'],
                    ['key' => 'cnhq_product_factories.ngay_cap_iso_pt1', 'label' => 'Ngày cấp ISO'],
                    ['key' => 'cnhq_product_factories.ngay_het_han_iso_pt1', 'label' => 'Ngày hết hạn ISO'],
                    ['key' => 'cnhq_product_factories.to_chuc_cap_iso_pt1', 'label' => 'Tổ chức cấp ISO'],
                    ['key' => 'cnhq_product_factories.loai_chung_chi', 'label' => 'Loại chứng chỉ ISO'],
                ],
            ],
            [
                'table' => 'cnhq_product_pt7_lots',
                'group_label' => 'Lô hàng Phương thức 7',
                'note' => 'Chỉ kiểm tra đối với sản phẩm thuộc Phương thức 7.',
                'fields' => [
                    ['key' => 'cnhq_product_pt7_lots.so_dang_ky_ktcl_pt7', 'label' => 'Số ĐK KTCL (PT7)'],
                    ['key' => 'cnhq_product_pt7_lots.ngay_xac_nhan_dang_ky_ktcl_pt7', 'label' => 'Ngày xác nhận ĐK KTCL (PT7)'],
                    ['key' => 'cnhq_product_pt7_lots.so_luong_sp_cua_lo_hang_pt7', 'label' => 'Số lượng SP của lô hàng (PT7)'],
                    ['key' => 'cnhq_product_pt7_lots.ghi_chu_thong_tin_lo_hang_pt7', 'label' => 'Ghi chú thông tin lô hàng (PT7)'],
                ],
            ],
            [
                'table' => 'cnhq_product_pt7_docs',
                'group_label' => 'Tờ khai Hải quan / Hóa đơn (PT7)',
                'note' => 'Chỉ kiểm tra đối với sản phẩm thuộc Phương thức 7 (cần ít nhất 1 chứng từ).',
                'fields' => [
                    ['key' => 'cnhq_product_pt7_docs.so_chung_tu', 'label' => 'Số TKHQ / Hóa đơn (PT7)'],
                    ['key' => 'cnhq_product_pt7_docs.ngay_chung_tu', 'label' => 'Ngày TKHQ / Hóa đơn (PT7)'],
                ],
            ],
            [
                'table' => 'cnhq_evaluations',
                'group_label' => 'Đoàn đánh giá',
                'note' => 'Kiểm tra thông tin đoàn đánh giá của hồ sơ.',
                'fields' => [
                    ['key' => 'cnhq_evaluations.dia_chi_danh_gia', 'label' => 'Địa chỉ đánh giá'],
                    ['key' => 'cnhq_evaluations.truongdoan', 'label' => 'Trưởng đoàn đánh giá'],
                    ['key' => 'cnhq_evaluations.ngay_danh_gia', 'label' => 'Ngày đánh giá'],
                    ['key' => 'cnhq_evaluations.ngay_hoan_thanh_dg', 'label' => 'Ngày hoàn thành đánh giá'],
                ],
            ],
        ];
    }

    /** @return array<string, string> Map field_key => label */
    public static function getValidKeyLabels(): array
    {
        $map = [];
        foreach (self::getCatalog() as $grp) {
            foreach ($grp['fields'] as $f) {
                $map[(string) $f['key']] = (string) $f['label'];
            }
        }
        return $map;
    }

    /** @return array<int, string> */
    public static function loadConfiguredKeys(PDO $pdo): array
    {
        try {
            $stmt = $pdo->prepare("SELECT setting_value FROM cnhq_settings WHERE setting_key = 'required_fields_tdnb' LIMIT 1");
            $stmt->execute();
            $raw = $stmt->fetchColumn();
            if (!is_string($raw) || trim($raw) === '') {
                return ['cnhq_products.quy_chuan_ky_thuat'];
            }
            $decoded = json_decode($raw, true);
            if (!is_array($decoded)) {
                return ['cnhq_products.quy_chuan_ky_thuat'];
            }
            $valid = self::getValidKeyLabels();
            $out = [];
            foreach ($decoded as $k) {
                $s = trim((string) $k);
                if ($s !== '' && isset($valid[$s])) {
                    $out[$s] = $s;
                }
            }
            return array_values($out);
        } catch (\Throwable) {
            return ['cnhq_products.quy_chuan_ky_thuat'];
        }
    }

    /**
     * Kiểm tra toàn bộ trường bắt buộc khi chuyển Thẩm định nội bộ.
     *
     * @param array<string, mixed> $dossier
     * @param array<int, array<string, mixed>> $products
     */
    public static function validateForTdnb(PDO $pdo, array $dossier, array $products): void
    {
        $keys = self::loadConfiguredKeys($pdo);
        if (empty($keys)) {
            return;
        }

        $labels = self::getValidKeyLabels();
        $byTable = [];
        foreach ($keys as $k) {
            if (!str_contains($k, '.')) {
                continue;
            }
            [$tbl, $col] = explode('.', $k, 2);
            $byTable[$tbl][] = ['key' => $k, 'col' => $col, 'label' => $labels[$k] ?? $k];
        }

        $violations = [];

        // 1. Hồ sơ chung
        foreach ($byTable['cnhq_dossiers'] ?? [] as $f) {
            if (self::isEmptyValue($dossier[$f['col']] ?? null)) {
                $violations[] = "Hồ sơ thiếu {$f['label']}";
            }
        }

        // 2. Đoàn đánh giá
        if (!empty($byTable['cnhq_evaluations'])) {
            $eStmt = $pdo->prepare('SELECT * FROM cnhq_evaluations WHERE dossier_id = :did ORDER BY id DESC LIMIT 1');
            $eStmt->execute([':did' => (int) $dossier['id']]);
            $eval = $eStmt->fetch() ?: null;
            if (!$eval) {
                $reqLabels = implode(', ', array_column($byTable['cnhq_evaluations'], 'label'));
                $violations[] = "Hồ sơ chưa có thông tin Đoàn đánh giá (thiếu: {$reqLabels})";
            } else {
                foreach ($byTable['cnhq_evaluations'] as $f) {
                    if (self::isEmptyValue($eval[$f['col']] ?? null)) {
                        $violations[] = "Đoàn đánh giá thiếu {$f['label']}";
                    }
                }
            }
        }

        if (empty($products)) {
            self::failIfViolations($violations);
            return;
        }

        $pids = array_map(static fn (array $p): int => (int) $p['id'], $products);
        $in = implode(',', array_fill(0, count($pids), '?'));

        $factoriesByPid = [];
        if (!empty($byTable['cnhq_product_factories'])) {
            $fStmt = $pdo->prepare("SELECT * FROM cnhq_product_factories WHERE product_id IN ({$in}) ORDER BY sort_order ASC, id ASC");
            $fStmt->execute($pids);
            foreach ($fStmt->fetchAll() as $r) {
                $factoriesByPid[(int) $r['product_id']][] = $r;
            }
        }

        $reportsByPid = [];
        if (!empty($byTable['cnhq_product_test_reports'])) {
            $rStmt = $pdo->prepare("SELECT * FROM cnhq_product_test_reports WHERE product_id IN ({$in}) ORDER BY sort_order ASC, id ASC");
            $rStmt->execute($pids);
            foreach ($rStmt->fetchAll() as $r) {
                $reportsByPid[(int) $r['product_id']][] = $r;
            }
        }

        $lotsByPid = [];
        $docsByPid = [];
        if (!empty($byTable['cnhq_product_pt7_lots']) || !empty($byTable['cnhq_product_pt7_docs'])) {
            $lStmt = $pdo->prepare("SELECT * FROM cnhq_product_pt7_lots WHERE product_id IN ({$in})");
            $lStmt->execute($pids);
            $lotIds = [];
            foreach ($lStmt->fetchAll() as $r) {
                $lotsByPid[(int) $r['product_id']] = $r;
                $lotIds[(int) $r['id']] = (int) $r['product_id'];
            }
            if (!empty($byTable['cnhq_product_pt7_docs']) && !empty($lotIds)) {
                $inL = implode(',', array_fill(0, count($lotIds), '?'));
                $dStmt = $pdo->prepare("SELECT * FROM cnhq_product_pt7_docs WHERE pt7_lot_id IN ({$inL}) ORDER BY sort_order ASC, id ASC");
                $dStmt->execute(array_keys($lotIds));
                foreach ($dStmt->fetchAll() as $dr) {
                    $ownerPid = $lotIds[(int) $dr['pt7_lot_id']] ?? 0;
                    if ($ownerPid > 0) {
                        $docsByPid[$ownerPid][] = $dr;
                    }
                }
            }
        }

        // 3. Kiểm tra từng sản phẩm trong đợt
        foreach ($products as $p) {
            $pid = (int) $p['id'];
            $spTag = 'SP #' . ($p['stt'] ?? $pid) . ' (' . ($p['ky_hieu'] ?? '-') . ')';

            foreach ($byTable['cnhq_products'] ?? [] as $f) {
                if (self::isEmptyValue($p[$f['col']] ?? null)) {
                    $violations[] = "{$spTag} thiếu {$f['label']}";
                }
            }

            if (!empty($byTable['cnhq_product_test_reports'])) {
                $rows = $reportsByPid[$pid] ?? [];
                if (empty($rows)) {
                    $reqLabels = implode(', ', array_column($byTable['cnhq_product_test_reports'], 'label'));
                    $violations[] = "{$spTag} chưa có Kết quả đo kiểm (thiếu {$reqLabels})";
                } else {
                    foreach ($rows as $idx => $row) {
                        foreach ($byTable['cnhq_product_test_reports'] as $f) {
                            if (self::isEmptyValue($row[$f['col']] ?? null)) {
                                $violations[] = "{$spTag} (KQĐK #" . ($idx + 1) . ") thiếu {$f['label']}";
                            }
                        }
                    }
                }
            }

            if (!empty($byTable['cnhq_product_factories'])) {
                $rows = $factoriesByPid[$pid] ?? [];
                if (empty($rows)) {
                    $reqLabels = implode(', ', array_column($byTable['cnhq_product_factories'], 'label'));
                    $violations[] = "{$spTag} chưa có Nhà máy / ISO (thiếu {$reqLabels})";
                } else {
                    foreach ($rows as $idx => $row) {
                        foreach ($byTable['cnhq_product_factories'] as $f) {
                            if (self::isEmptyValue($row[$f['col']] ?? null)) {
                                $violations[] = "{$spTag} (Nhà máy #" . ($idx + 1) . ") thiếu {$f['label']}";
                            }
                        }
                    }
                }
            }

            if ((string) ($p['phuong_thuc_chung_nhan'] ?? '') === '7') {
                if (!empty($byTable['cnhq_product_pt7_lots'])) {
                    $lot = $lotsByPid[$pid] ?? null;
                    if (!$lot) {
                        $reqLabels = implode(', ', array_column($byTable['cnhq_product_pt7_lots'], 'label'));
                        $violations[] = "{$spTag} chưa có thông tin Lô hàng PT7 (thiếu {$reqLabels})";
                    } else {
                        foreach ($byTable['cnhq_product_pt7_lots'] as $f) {
                            if (self::isEmptyValue($lot[$f['col']] ?? null)) {
                                $violations[] = "{$spTag} thiếu {$f['label']}";
                            }
                        }
                    }
                }
                if (!empty($byTable['cnhq_product_pt7_docs'])) {
                    $docs = $docsByPid[$pid] ?? [];
                    if (empty($docs)) {
                        $reqLabels = implode(', ', array_column($byTable['cnhq_product_pt7_docs'], 'label'));
                        $violations[] = "{$spTag} chưa có chứng từ TKHQ / Hóa đơn PT7 (thiếu {$reqLabels})";
                    } else {
                        foreach ($docs as $idx => $doc) {
                            foreach ($byTable['cnhq_product_pt7_docs'] as $f) {
                                if (self::isEmptyValue($doc[$f['col']] ?? null)) {
                                    $violations[] = "{$spTag} (Chứng từ PT7 #" . ($idx + 1) . ") thiếu {$f['label']}";
                                }
                            }
                        }
                    }
                }
            }
        }

        self::failIfViolations($violations);
    }

    private static function isEmptyValue(mixed $val): bool
    {
        if ($val === null) {
            return true;
        }
        return trim((string) $val) === '';
    }

    /** @param array<int, string> $violations */
    private static function failIfViolations(array $violations): void
    {
        if (empty($violations)) {
            return;
        }
        $shown = array_slice($violations, 0, 8);
        $more = count($violations) > 8 ? sprintf(' (và %d lỗi khác)', count($violations) - 8) : '';
        Response::error(
            'MISSING_REQUIRED_FIELDS',
            'Không thể chuyển Thẩm định nội bộ vì thiếu thông tin bắt buộc: ' . implode('; ', $shown) . $more,
            422,
            ['missing_fields' => $violations]
        );
    }
}
