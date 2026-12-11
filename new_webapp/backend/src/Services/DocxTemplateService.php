<?php
declare(strict_types=1);

namespace App\Services;

use DOMDocument;
use DOMElement;
use DOMXPath;
use RuntimeException;
use ZipArchive;

/**
 * Dịch vụ điền & xuất biểu mẫu Word (.docx) thuần PHP 8.1 (ZipArchive + DOMDocument, không phụ thuộc Composer CLI).
 *
 * Hỗ trợ đầy đủ bộ file mẫu .docx thực tế đặt trong backend/storage/templates/:
 *   - Phiếu tiếp nhận: BM04.docx (ưu tiên) / BM01.docx
 *   - Giấy chứng nhận: gcnnew.docx (TT14/2026) / gcn.docx (mẫu cũ)
 *   - Thông báo nộp tiền: tbp.docx
 *   - Thông báo giá: tbg.docx / bg.docx
 *   - Phiếu đánh giá hồ sơ: pdghs.docx
 *   - Đoàn đánh giá: pdg7.docx / pdg1.docx / pdg5.docx, khdg7.docx / khdg1.docx / khdg5.docx, qdct.docx
 *   - Lấy mẫu PT7: bblv7.docx, bcdg7.docx
 *
 * Tính năng XML thông minh:
 *   - Tự xử lý placeholder bị Word tách qua nhiều thẻ <w:r><w:t> (VD: #ngaytbp, #spen, #so_gcn...) mà vẫn giữ nguyên định dạng từng đoạn.
 *   - Tự chèn các dòng bảng (<w:tr>) động cho bảng phí TBP/Báo giá, bảng mẫu PT7, bảng sản phẩm đoàn đánh giá.
 *   - Fallback tự sinh .docx sạch nếu chưa có file mẫu.
 */
final class DocxTemplateService
{
    private const W_NS = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main';

    /** @var array<int, string> */
    public const HSGOM_OPTIONS = [
        'Văn bản đề nghị chứng nhận hợp quy',
        'Giấy tờ về tư cách pháp nhân',
        'Tài liệu kỹ thuật',
        'Kết quả đo kiểm',
        'Quy trình sản xuất',
        'Quy trình bảo đảm chất lượng',
        'Chứng chỉ hệ thống quản lý chất lượng',
        'Tài liệu khác',
    ];

    /**
     * Xuất Phiếu tiếp nhận hồ sơ (.docx) — ưu tiên BM04.docx, fallback BM01.docx.
     *
     * @param array<string, mixed> $dossier
     * @param array<int, array<string, mixed>> $products
     */
    public static function generateReceiptDocx(array $dossier, array $products): string
    {
        $templatePath = self::resolveTemplate(['BM04.docx', 'BM01.docx', 'bm01.docx']);

        $selectedHsgom = array_map('trim', explode(',', (string) ($dossier['hsgom'] ?? '')));
        $hsgomSet = array_flip(array_filter($selectedHsgom));

        $tenSpUnique = [];
        $kyHieuList = [];
        $ptUnique = [];
        $ngUnique = [];
        foreach ($products as $p) {
            if (!empty($p['ten_san_pham_vn'])) {
                $tenSpUnique[(string) $p['ten_san_pham_vn']] = true;
            }
            if (!empty($p['ky_hieu'])) {
                $kyHieuList[] = (string) $p['ky_hieu'];
            }
            if (!empty($p['phuong_thuc_chung_nhan'])) {
                $ptUnique['Phương thức ' . $p['phuong_thuc_chung_nhan']] = true;
            }
            if (!empty($p['nguon_goc_nhap_khau_sxtn'])) {
                $ngUnique[(string) $p['nguon_goc_nhap_khau_sxtn']] = true;
            }
        }

        $ngayRaw = (string) ($dossier['ngay_dang_ky'] ?? date('Y-m-d'));
        $ngayDisplay = self::formatVnLongDate($ngayRaw);

        $htNop = trim((string) ($dossier['hinh_thuc_nop_hs'] ?? ''));
        $htNopLower = mb_strtolower($htNop, 'UTF-8');
        $htNopPrint = str_contains($htNopLower, 'bưu điện') ? 'Nộp hồ sơ qua bưu điện' : '';

        $htTraLower = mb_strtolower(trim((string) ($dossier['hinh_thuc_tra'] ?? '')), 'UTF-8');
        $isTraTrucTiep = str_contains($htTraLower, 'trực tiếp');
        $isTraCpn = str_contains($htTraLower, 'chuyển phát');

        $loaiHinhLower = mb_strtolower(trim((string) ($dossier['loaihinh_dn_cnhq'] ?? '')), 'UTF-8');
        $isLh1 = str_contains($loaiHinhLower, 'mới');
        $isLh2 = str_contains($loaiHinhLower, 'mở rộng');
        $isLh3 = str_contains($loaiHinhLower, 'lại') || str_contains($loaiHinhLower, 'giám sát');

        $traTaiUpper = strtoupper((string) ($dossier['tra_kq_tai'] ?? ''));
        $isCombo = trim((string) ($dossier['hinhthuc_combo'] ?? 'Không Combo')) !== 'Không Combo';
        $nguoiTiepNhan = (string) ($dossier['nguoi_tiep_nhan'] ?? '');

        if ($templatePath !== null) {
            $replacements = [
                '#sohs' => (string) ($dossier['so_ho_so'] ?? ''),
                '#sohoso' => (string) ($dossier['so_ho_so'] ?? ''),
                '#ngaytn' => $ngayDisplay,
                '#dvdn' => (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
                '#tenvn' => (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
                '#dvhd' => self::firstNonEmpty($dossier['ten_don_vi_bao_phi'] ?? null, $dossier['don_vi_de_nghi_cnhq_vn'] ?? null),
                '#dvbp' => self::firstNonEmpty($dossier['ten_don_vi_bao_phi'] ?? null, $dossier['don_vi_de_nghi_cnhq_vn'] ?? null),
                '#diachi' => (string) ($dossier['dia_chi_dang_ky_kinh_doanh'] ?? ''),
                '#mst' => (string) ($dossier['ma_so_dn'] ?? ''),
                '#nguoinop' => (string) ($dossier['nguoi_lien_he'] ?? ''),
                '#nlh' => (string) ($dossier['nguoi_lien_he'] ?? ''),
                '#sdt' => (string) ($dossier['so_dien_thoai'] ?? ''),
                '#email' => (string) ($dossier['email_nhan_hoa_don'] ?? ''),
                '#tensp' => implode('; ', array_keys($tenSpUnique)),
                '#kyhieu' => implode('; ', $kyHieuList),
                '#ptcn' => implode(', ', array_keys($ptUnique)),
                '#nguongoc' => implode(', ', array_keys($ngUnique)),
                '#hinh_thuc_nop_hs' => $htNopPrint,
                '#nguoitn' => $nguoiTiepNhan,
                '#ghichu' => (string) ($dossier['ghichu'] ?? ''),
                '#yes' => $isCombo ? '☑' : '☐',
                '#no' => $isCombo ? '☐' : '☑',
                '#tt' => $isTraTrucTiep ? '☑' : '☐',
                '#cpn' => $isTraCpn ? '☑' : '☐',
                '#lh1' => $isLh1 ? '☑' : '☐',
                '#lh2' => $isLh2 ? '☑' : '☐',
                '#lh3' => $isLh3 ? '☑' : '☐',
                '#mb' => str_contains($traTaiUpper, 'MB') ? '☑' : '☐',
                '#mn' => str_contains($traTaiUpper, 'MN') ? '☑' : '☐',
                '#mt' => str_contains($traTaiUpper, 'MT') ? '☑' : '☐',
            ];
            foreach (self::HSGOM_OPTIONS as $idx => $opt) {
                $checked = isset($hsgomSet[$opt]);
                $mark = $checked ? '☑' : '☐';
                // BM01 / BM04 dùng #hsgom1..#hsgom8 (hiển thị mục được tích hoặc biểu tượng checkbox)
                $replacements['#hsgom' . ($idx + 1)] = $checked ? ($mark . ' ' . $opt) : ($mark . ' ' . $opt);
                $replacements['#hs' . ($idx + 1)] = $mark;
            }
            // Tạo ảnh QR bo tròn có logo TQC trỏ tới https://hoso-cnhq.tqc.gov.vn?id=<qrcode> (khớp modQRCoder.vb)
            $mediaReplacements = [];
            $qrHash = trim((string) ($dossier['qrcode'] ?? ''));
            if ($qrHash === '') {
                $qrHash = md5((string) ($dossier['so_ho_so'] ?? '') . $nguoiTiepNhan);
            }
            $receiptQrUrl = str_starts_with($qrHash, 'http') ? $qrHash : ('https://hoso-cnhq.tqc.gov.vn?id=' . $qrHash);
            $qrJpeg = QrCodeService::generateWithLogo($receiptQrUrl, 380);
            if ($qrJpeg !== null) {
                $mediaReplacements['word/media/image1.jpeg'] = $qrJpeg;
            }

            return self::fillExistingTemplate($templatePath, $replacements, [], [], false, $mediaReplacements);
        }

        // Fallback tích hợp sẵn
        $paragraphs = [
            ['text' => 'TRUNG TÂM ĐO LƯỜNG CHẤT LƯỢNG VIỄN THÔNG (TQC)', 'bold' => true, 'align' => 'center', 'size' => 24],
            ['text' => 'PHIẾU TIẾP NHẬN HỒ SƠ CHỨNG NHẬN HỢP QUY', 'bold' => true, 'align' => 'center', 'size' => 28],
            ['text' => 'Số hồ sơ: ' . (string) ($dossier['so_ho_so'] ?? '') . '   |   ' . ucfirst($ngayDisplay), 'bold' => false, 'align' => 'center', 'size' => 22],
            ['text' => 'Đơn vị đề nghị CNHQ: ' . (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''), 'bold' => false, 'align' => 'left', 'size' => 22],
            ['text' => 'Tên sản phẩm: ' . implode('; ', array_keys($tenSpUnique)), 'bold' => false, 'align' => 'left', 'size' => 22],
            ['text' => 'Ký hiệu (' . count($products) . ' SP): ' . implode('; ', $kyHieuList), 'bold' => false, 'align' => 'left', 'size' => 22],
            ['text' => 'Cán bộ tiếp nhận: ' . ($nguoiTiepNhan !== '' ? $nguoiTiepNhan : '............................'), 'bold' => true, 'align' => 'right', 'size' => 22],
        ];
        return self::buildSimpleDocx($paragraphs);
    }

    /**
     * Xuất 5 loại phiếu Đoàn đánh giá (pdx, khdg, qdct, bblv, bcdg) dùng file mẫu thật (pdg7/khdg7/qdct/bblv7/bcdg7...).
     *
     * @param array<string, mixed> $dossier
     * @param array<string, mixed> $evaluation
     * @param array<int, array<string, mixed>> $products
     */
    public static function generateEvaluationDocx(string $docType, array $dossier, array $evaluation, array $products): string
    {
        $primaryPt = !empty($products) ? trim((string) ($products[0]['phuong_thuc_chung_nhan'] ?? '7')) : '7';
        $ptSuffix = in_array($primaryPt, ['1', '5', '7'], true) ? $primaryPt : '7';

        $candidates = match ($docType) {
            'pdx' => ["pdg{$ptSuffix}.docx", 'pdg7.docx', 'pdg1.docx', 'eval_pdx.docx'],
            'khdg' => ["khdg{$ptSuffix}.docx", 'khdg7.docx', 'khdg1.docx', 'eval_khdg.docx'],
            'qdct' => ['qdct.docx', 'eval_qdct.docx'],
            'bblv' => ['bblv7.docx', 'eval_bblv.docx'],
            'bcdg' => ['bcdg7.docx', 'eval_bcdg.docx'],
            default => [],
        };
        $templatePath = self::resolveTemplate($candidates);

        $summary = self::summarizeProducts($products);
        $ngayDg = (string) ($evaluation['ngay_danh_gia'] ?? '');
        $ngayTn = (string) ($dossier['ngay_tiep_nhan'] ?? $dossier['ngay_dang_ky'] ?? '');
        $laixe = trim((string) ($evaluation['laixe'] ?? ''));
        $useCar = ($laixe !== '' && !str_contains(mb_strtolower($laixe, 'UTF-8'), 'không sử dụng'));

        $td = (string) ($evaluation['truongdoan'] ?? '');
        $tv = (string) ($evaluation['thanhvien'] ?? '');
        $tinh = self::regionCityName((string) ($dossier['ma_i'] ?? 'A'));

        $firstLot = !empty($products[0]['pt7_lot']) ? (array) $products[0]['pt7_lot'] : [];
        $replacements = [
            '#nam' => date('Y'),
            '#sohoso' => (string) ($dossier['so_ho_so'] ?? ''),
            '#tendn' => (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
            '#tenvn' => (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
            '#diachidn' => (string) ($dossier['dia_chi_dang_ky_kinh_doanh'] ?? ''),
            '#diachi' => (string) ($dossier['dia_chi_dang_ky_kinh_doanh'] ?? ''),
            '#diachidg' => self::firstNonEmpty($evaluation['dia_chi_danh_gia'] ?? null, $dossier['dia_chi_dang_ky_kinh_doanh'] ?? null),
            '#dclm' => self::firstNonEmpty($evaluation['dia_chi_danh_gia'] ?? null, $dossier['dia_chi_dang_ky_kinh_doanh'] ?? null),
            '#tinh' => $tinh,
            '#ngaytn' => self::formatVnDate($ngayTn),
            '#ngaydg' => self::formatVnDate($ngayDg),
            '#ngaydx' => self::formatVnLongDate(date('Y-m-d')),
            '#ngaybb' => self::formatVnLongDate($ngayDg !== '' ? $ngayDg : date('Y-m-d')),
            '#ngayht' => self::formatVnDate((string) ($evaluation['ngay_hoan_thanh_dg'] ?? '')),
            '#tensp' => $summary['ten_sp'],
            '#kyhieu' => $summary['ky_hieu'],
            '#qcvn' => $summary['qcvn'],
            '#truongdoan' => $td,
            '#truongdoanCh' => $td,
            '#thanhvien' => $tv,
            '#doandg' => trim($td . ($tv !== '' ? ', ' . $tv : '')),
            '#tenvt' => self::initialsOf($td, $tv),
            '#chucdanhtd' => 'Chuyên viên',
            '#chucdanhtv' => 'Chuyên viên',
            '#danhxung1' => 'Ông/Bà',
            '#danhxung2' => 'Ông/Bà',
            '#ndx' => (string) ($evaluation['nguoidexuat'] ?? ''),
            '#nguoidexuat' => (string) ($evaluation['nguoidexuat'] ?? ''),
            '#ptbp' => (string) ($evaluation['phutrachbp'] ?? ''),
            '#phutrachbp' => (string) ($evaluation['phutrachbp'] ?? ''),
            '#nguoigiaodg' => (string) ($evaluation['nguoigiaodg'] ?? ''),
            '#daidien' => (string) ($evaluation['nguoi_dai_dien'] ?? ''),
            '#nguoidaidien' => (string) ($evaluation['nguoi_dai_dien'] ?? ''),
            '#oto' => $useCar ? 'Có' : 'Không',
            '#laixe' => $laixe !== '' ? $laixe : 'Không sử dụng xe Trung tâm',
            '#soluong' => (string) ($firstLot['so_luong_sp_cua_lo_hang_pt7'] ?? ''),
            '#sodkcl' => (string) ($firstLot['so_dang_ky_ktcl_pt7'] ?? ''),
            '#ngaydkcl' => self::formatVnDate((string) ($firstLot['ngay_xac_nhan_dang_ky_ktcl_pt7'] ?? '')),
            '#sotk' => '',
            '#ngaytk' => '',
            '#somau' => (string) count($products),
            '#noidung' => 'Đánh giá sự phù hợp sản phẩm theo quy chuẩn kỹ thuật hiện hành.',
            '#dgtdn' => 'Hồ sơ và sản phẩm phù hợp yêu cầu chứng nhận.',
            '#chucdanh' => 'GIÁM ĐỐC',
            '#ldtt' => '',
        ];

        if ($templatePath !== null) {
            $tableInjections = [];
            $baseName = strtolower(basename($templatePath));
            if (str_starts_with($baseName, 'pdg')) {
                $rows = [];
                foreach ($products as $i => $p) {
                    $rows[] = [(string) ($i + 1), (string) ($p['ten_san_pham_vn'] ?? ''), (string) ($p['ky_hieu'] ?? '')];
                }
                $tableInjections[0] = $rows;
            } elseif (str_starts_with($baseName, 'khdg')) {
                $rows = [];
                foreach ($products as $i => $p) {
                    $rows[] = [
                        (string) ($i + 1),
                        (string) ($p['ten_san_pham_vn'] ?? ''),
                        (string) ($p['ky_hieu'] ?? ''),
                        (string) ($p['nguon_goc_nhap_khau_sxtn'] ?? ''),
                        'PT' . (string) ($p['phuong_thuc_chung_nhan'] ?? ''),
                        (string) ($p['quy_chuan_ky_thuat'] ?? ''),
                    ];
                }
                $tableInjections[2] = $rows;
            }
            return self::fillExistingTemplate($templatePath, $replacements, $tableInjections);
        }

        // Fallback tích hợp sẵn
        return self::buildSimpleDocx([
            ['text' => 'HỒ SƠ ĐOÀN ĐÁNH GIÁ (' . strtoupper($docType) . ')', 'bold' => true, 'align' => 'center', 'size' => 26],
            ['text' => 'Số hồ sơ: ' . $replacements['#sohoso'] . ' — ' . $replacements['#tendn'], 'bold' => false, 'align' => 'left', 'size' => 22],
        ]);
    }

    /**
     * Xuất Biên bản làm việc (bblv7.docx) / Báo cáo đánh giá (bcdg7.docx) Lấy mẫu PT7 kèm bảng Serial.
     *
     * @param array<string, mixed> $dossier
     * @param array<string, mixed>|null $evaluation
     * @param array<int, array<string, mixed>> $products
     * @param array<int, array<string, mixed>> $samples
     */
    public static function generateSamplingDocx(string $docType, array $dossier, ?array $evaluation, array $products, array $samples): string
    {
        $templatePath = self::resolveTemplate($docType === 'bcdg' ? ['bcdg7.docx'] : ['bblv7.docx']);
        $eval = $evaluation ?? [];
        $td = (string) ($eval['truongdoan'] ?? '');
        $tv = (string) ($eval['thanhvien'] ?? '');
        $ngayDg = (string) ($eval['ngay_danh_gia'] ?? '');

        $prodNameByKh = [];
        foreach ($products as $p) {
            $prodNameByKh[trim((string) ($p['ky_hieu'] ?? ''))] = (string) ($p['ten_san_pham_vn'] ?? '');
        }

        $replacements = [
            '#sohoso' => (string) ($dossier['so_ho_so'] ?? ''),
            '#tendn' => (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
            '#diachidg' => self::firstNonEmpty($eval['dia_chi_danh_gia'] ?? null, $dossier['dia_chi_dang_ky_kinh_doanh'] ?? null),
            '#tinh' => self::regionCityName((string) ($dossier['ma_i'] ?? 'A')),
            '#ngaytn' => self::formatVnDate((string) ($dossier['ngay_tiep_nhan'] ?? $dossier['ngay_dang_ky'] ?? '')),
            '#ngaydg' => self::formatVnDate($ngayDg),
            '#ngaybb' => self::formatVnLongDate($ngayDg !== '' ? $ngayDg : date('Y-m-d')),
            '#truongdoan' => $td,
            '#truongdoanCh' => $td,
            '#thanhvien' => $tv,
            '#chucdanhtd' => 'Chuyên viên',
            '#danhxung1' => 'Ông/Bà',
            '#daidien' => self::firstNonEmpty($eval['dai_dien_lay_mau'] ?? null, $eval['nguoi_dai_dien'] ?? null),
            '#somau' => str_pad((string) count($samples), 2, '0', STR_PAD_LEFT),
            '#noidung' => 'Đánh giá lô hàng và lấy mẫu kiểm nghiệm theo Phương thức 7.',
            '#dgtdn' => 'Lô hàng phù hợp số lượng và chủng loại đăng ký.',
        ];

        if ($templatePath !== null) {
            $tableInjections = [];
            if ($docType === 'bcdg') {
                // bcdg7.docx Table #1: ['STT', 'Model', 'Số Serial', 'Ghi chú']
                $rows = [];
                foreach ($samples as $i => $s) {
                    $rows[] = [(string) ($i + 1), (string) ($s['ky_hieu'] ?? ''), (string) ($s['serial'] ?? ''), (string) ($s['ghi_chu'] ?? '')];
                }
                $tableInjections[1] = $rows;
            } else {
                // bblv7.docx Table #0: ['STT', 'Tên sản phẩm', 'Ký hiệu', 'Số S/N']
                $rows = [];
                foreach ($samples as $i => $s) {
                    $kh = trim((string) ($s['ky_hieu'] ?? ''));
                    $rows[] = [(string) ($i + 1), $prodNameByKh[$kh] ?? ($products[0]['ten_san_pham_vn'] ?? ''), $kh, (string) ($s['serial'] ?? '')];
                }
                $tableInjections[0] = $rows;
            }
            return self::fillExistingTemplate($templatePath, $replacements, $tableInjections);
        }

        return self::buildSimpleDocx([
            ['text' => 'BIÊN BẢN LẤY MẪU PT7 — ' . $replacements['#sohoso'], 'bold' => true, 'align' => 'center', 'size' => 26],
        ]);
    }

    /**
     * Xuất Phiếu đánh giá hồ sơ (pdghs.docx) hoặc Phiếu đề xuất ký duyệt (dxpd).
     *
     * @param array<string, mixed> $dossier
     * @param array<int, array<string, mixed>> $products
     * @param array<int, array<string, mixed>> $comments
     * @param array<string, mixed>|null $feeSummary
     */
    public static function generatePdgOrDxpdDocx(string $docType, array $dossier, array $products, array $comments = [], ?array $feeSummary = null): string
    {
        $templatePath = self::resolveTemplate($docType === 'pdg' ? ['pdghs.docx'] : ['pdxkd.docx', 'pdghs.docx']);
        $summary = self::summarizeProducts($products);

        $hsxUnique = [];
        $ngUnique = [];
        $pppUnique = [];
        $gcnList = [];
        $kqdkParts = [];
        $ptSet = [];
        $dkclNo = '';
        $dkclDate = '';
        foreach ($products as $p) {
            if (!empty($p['phuong_thuc_chung_nhan'])) {
                $ptSet[(string) $p['phuong_thuc_chung_nhan']] = true;
            }
            if (!empty($p['hang_san_xuat_vn'])) {
                $hsxUnique[(string) $p['hang_san_xuat_vn']] = true;
            }
            if (!empty($p['nguon_goc_nhap_khau_sxtn'])) {
                $ngUnique[(string) $p['nguon_goc_nhap_khau_sxtn']] = true;
            }
            if (!empty($p['ma_nhom_san_pham_ppp'])) {
                $pppUnique[(string) $p['ma_nhom_san_pham_ppp']] = true;
            }
            if (!empty($p['certificate']['so_gcn'])) {
                $gcnList[] = (string) $p['certificate']['so_gcn'];
            }
            foreach ((array) ($p['test_reports'] ?? []) as $tr) {
                $so = trim((string) ($tr['so_ket_qua_do_kiem'] ?? ''));
                $ngay = self::formatVnDate((string) ($tr['ngay_cap_ket_qua_do'] ?? ''));
                $dv = trim((string) ($tr['ten_don_vi_do_kiem_vn'] ?? ''));
                if ($so !== '') {
                    $kqdkParts[] = trim($so . ($ngay !== '' ? " ngày {$ngay}" : '') . ($dv !== '' ? " của {$dv}" : ''));
                }
            }
            if ($dkclNo === '' && !empty($p['pt7_lot']['so_dang_ky_ktcl_pt7'])) {
                $dkclNo = (string) $p['pt7_lot']['so_dang_ky_ktcl_pt7'];
                $dkclDate = self::formatVnDate((string) ($p['pt7_lot']['ngay_xac_nhan_dang_ky_ktcl_pt7'] ?? ''));
            }
        }

        if ($templatePath !== null) {
            $ngayDx = sprintf('ngày %s tháng %s năm %s', date('d'), date('m'), date('Y'));
            $ngayDgRaw = (string) ($feeSummary['ngay_tbp'] ?? '');
            $ngayDgStr = $ngayDgRaw !== ''
                ? self::formatVnLongDate($ngayDgRaw)
                : $ngayDx;
            $soTbpStr = trim((string) ($feeSummary['so_thong_bao_nop_tien'] ?? ''));
            if ($soTbpStr === '') {
                $soTbpStr = 'Chưa được cấp số';
            }
            $hinhThucNop = trim((string) ($dossier['hinh_thuc_nop_hs'] ?? ''));
            $firstGcn = $gcnList[0] ?? '';
            $noiCapChar = $firstGcn !== '' ? strtoupper(substr($firstGcn, 0, 1)) : strtoupper((string) ($dossier['ma_i'] ?? 'A'));

            $replacements = [
                '#nam' => date('Y'),
                '#ngaydx' => $ngayDx,
                '#sohoso' => (string) ($dossier['so_ho_so'] ?? ''),
                '#tendn' => (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
                '#diachidn' => (string) ($dossier['dia_chi_dang_ky_kinh_doanh'] ?? ''),
                '#diachidg' => (string) ($dossier['dia_chi_danh_gia'] ?? ''),
                '#nguoi_lien_he' => (string) ($dossier['nguoi_lien_he'] ?? ''),
                '#so_dien_thoai' => (string) ($dossier['so_dien_thoai'] ?? ''),
                '#ngaytn' => self::formatVnDate((string) ($dossier['ngay_tiep_nhan'] ?? $dossier['ngay_dang_ky'] ?? '')),
                '#ngaydg' => $ngayDgStr,
                '#ten_san_pham_vn' => $summary['ten_sp'],
                '#kyhieu' => $summary['ky_hieu'],
                '#hang_san_xuat_vn' => implode('; ', array_keys($hsxUnique)),
                '#quy_chuan_ky_thuat' => $summary['qcvn'],
                '#nguongoc' => implode(', ', array_keys($ngUnique)),
                '#ppp' => implode(', ', array_keys($pppUnique)),
                '#nguoixl' => (string) ($dossier['nguoi_xu_ly'] ?? ''),
                '#nguoitd' => (string) ($dossier['nguoi_tham_dinh'] ?? ''),
                '#so_gcn' => implode(', ', $gcnList),
                '#mien' => self::regionCityName($noiCapChar),
                '#kqdk' => implode('; ', array_unique($kqdkParts)),
                '#tbp' => $soTbpStr,
                '#sotien' => !empty($feeSummary['tong_sau_vat']) ? number_format((float) $feeSummary['tong_sau_vat'], 0, ',', '.') : '',
                '#kqdl' => $dkclNo,
                '#ngaydkcl' => $dkclDate,
            ];
            if ($hinhThucNop !== '') {
                $replacements['Nộp trực tiếp'] = $hinhThucNop;
            }
            if (isset($ptSet['7']) && !isset($ptSet['3'])) {
                $replacements['05 năm'] = 'Theo lô hàng';
            } elseif (isset($ptSet['1']) && !isset($ptSet['3'])) {
                $replacements['05 năm'] = '03 năm';
            }
            $tableInjections = [];
            if (!empty($comments)) {
                $cmtRows = [];
                foreach ($comments as $c) {
                    $cmtRows[] = [
                        (string) ($c['y_kien'] ?? ''),
                        self::formatVnDate(substr((string) ($c['created'] ?? ''), 0, 10)),
                        (string) ($c['nguoi_y_kien'] ?? ''),
                        (string) ($c['ghi_chu'] ?? ''),
                    ];
                }
                $tableInjections[1] = $cmtRows;
            }
            return self::fillExistingTemplate($templatePath, $replacements, $tableInjections);
        }

        return self::buildSimpleDocx([
            ['text' => 'PHIẾU ĐÁNH GIÁ HỒ SƠ — ' . (string) ($dossier['so_ho_so'] ?? ''), 'bold' => true, 'align' => 'center', 'size' => 26],
        ]);
    }

    /**
     * Xuất file Word Báo giá (.docx) theo cách cũ dùng mẫu bg.docx (dự phòng tbg.docx).
     *
     * @param array<string, mixed> $dossier
     * @param array<int, array<string, mixed>> $products
     * @param array<string, mixed> $calc
     */
    public static function generateQuoteDocx(array $dossier, array $products, array $calc): string
    {
        $templatePath = self::resolveTemplate(['bg.docx', 'tbg.docx']);
        $bank = (array) ($calc['bank_account'] ?? []);
        $leader = (array) ($calc['signing_leader'] ?? []);
        $bankLine = trim(implode(' - ', array_filter([
            !empty($bank['account_number']) ? 'Số TK: ' . $bank['account_number'] : '',
            (string) ($bank['account_name'] ?? ''),
            (string) ($bank['bank_name'] ?? ''),
        ])));

        if ($templatePath !== null) {
            $dvbp = self::firstNonEmpty($dossier['ten_don_vi_bao_phi'] ?? null, $dossier['don_vi_de_nghi_cnhq_vn'] ?? null);
            $diachi = self::firstNonEmpty($dossier['dia_chi_dkkd_don_vi_bao_phi'] ?? null, $dossier['dia_chi_dang_ky_kinh_doanh'] ?? null);
            $totalAfter = (float) ($calc['total_after_vat'] ?? 0);
            $maI = strtoupper((string) ($dossier['ma_i'] ?? 'A'));
            $mien = match ($maI) {
                'B' => 'Phòng Chứng nhận - Chi nhánh Miền Nam',
                'C' => 'Phòng Chứng nhận - Chi nhánh Miền Trung',
                default => 'Phòng Chứng nhận',
            };
            $replacements = [
                '#sobg' => self::firstNonEmpty($dossier['so_tbg'] ?? null, $dossier['so_ho_so'] ?? null),
                '#sotn' => (string) ($dossier['so_ho_so'] ?? ''),
                '#ngaybg' => self::regionCityName($maI) . ', ' . self::formatVnLongDate(date('Y-m-d')),
                '#ngaytn' => self::formatVnDate((string) ($dossier['ngay_tiep_nhan'] ?? $dossier['ngay_dang_ky'] ?? '')),
                '#donvibaophi' => $dvbp,
                '#dvbp' => $dvbp,
                '#diachi' => $diachi,
                '#mien' => $mien,
                '#sotienbangchu' => (string) ($calc['total_in_words'] ?? ''),
                '#sotiendot1' => number_format($totalAfter, 0, ',', '.'),
                '#bank' => $bankLine,
                '#mst' => self::firstNonEmpty($dossier['ma_so_dn_bao_phi'] ?? null, $dossier['ma_so_dn'] ?? null),
                '#email' => self::firstNonEmpty($dossier['email_dvbp'] ?? null, $dossier['email_nhan_hoa_don'] ?? null),
                '#chucdanh' => self::firstNonEmpty($leader['title_tbp'] ?? null, 'KT. GIÁM ĐỐC'),
                '#ldtt' => (string) ($leader['name'] ?? ''),
            ];

            $feeTableRows = self::buildFeeTableRows(
                (array) ($calc['items'] ?? []),
                (float) ($calc['subtotal'] ?? 0),
                (float) ($calc['vat_rate'] ?? 10),
                (float) ($calc['vat_amount'] ?? 0),
                $totalAfter,
                true
            );
            // bg.docx (và tbg.docx) có bảng phí chính ở Table #1
            return self::fillExistingTemplate($templatePath, $replacements, [1 => $feeTableRows]);
        }

        return self::buildSimpleDocx([
            ['text' => 'BÁO GIÁ DỊCH VỤ — ' . (string) ($dossier['so_ho_so'] ?? ''), 'bold' => true, 'align' => 'center', 'size' => 26],
        ]);
    }

    /**
     * Xuất file Word Thông báo nộp tiền (TBP) (.docx) — ưu tiên tbp.docx.
     *
     * @param array<string, mixed> $dossier
     * @param array<string, mixed> $feeNotice
     * @param array<int, array<string, mixed>> $items
     * @param array<string, mixed> $settings
     * @param array<int, string> $gcnNumbers
     */
    public static function generateFeeNoticeDocx(array $dossier, array $feeNotice, array $items, array $settings, array $gcnNumbers = []): string
    {
        $templatePath = self::resolveTemplate(['tbp.docx']);
        $bank = (array) ($settings['bank_account_unified'] ?? []);
        $bankLine = trim(implode(' - ', array_filter([
            !empty($bank['account_number']) ? 'Số TK: ' . $bank['account_number'] : '',
            (string) ($bank['account_name'] ?? ''),
            (string) ($bank['bank_name'] ?? ''),
        ])));

        $subtotal = (float) ($feeNotice['tong_truoc_vat'] ?? 0);
        $vatRate = (float) ($feeNotice['vat_rate'] ?? 10);
        $vatAmount = (float) ($feeNotice['tien_vat'] ?? 0);
        $totalAfter = (float) ($feeNotice['tong_sau_vat'] ?? 0);

        if ($templatePath !== null) {
            $replacements = [
                '#sotbp' => (string) ($feeNotice['so_thong_bao_nop_tien'] ?? ''),
                '#so_thong_bao_nop_tien' => self::firstNonEmpty($dossier['so_tbg'] ?? null, $dossier['so_ho_so'] ?? null),
                '#ngaytbp' => self::formatVnLongDate((string) ($feeNotice['ngay_tbp'] ?? date('Y-m-d'))),
                '#ngaybg' => self::formatVnDate((string) ($dossier['ngay_tiep_nhan'] ?? $dossier['ngay_dang_ky'] ?? '')),
                '#donvibaophi' => self::firstNonEmpty($dossier['ten_don_vi_bao_phi'] ?? null, $dossier['don_vi_de_nghi_cnhq_vn'] ?? null),
                '#diachi' => self::firstNonEmpty($dossier['dia_chi_dkkd_don_vi_bao_phi'] ?? null, $dossier['dia_chi_dang_ky_kinh_doanh'] ?? null),
                '#mst' => self::firstNonEmpty($dossier['ma_so_dn_bao_phi'] ?? null, $dossier['ma_so_dn'] ?? null),
                '#email' => self::firstNonEmpty($dossier['email_dvbp'] ?? null, $dossier['email_nhan_hoa_don'] ?? null),
                '#bank' => $bankLine,
                '#sotienbangchu' => FeeCalculatorService::numberToVietnameseWords((int) round($totalAfter)),
                '#cacsogcn' => implode(', ', $gcnNumbers),
                '#chucdanh' => self::firstNonEmpty($settings['signing_leader_title_tbp'] ?? null, 'KT. GIÁM ĐỐC'),
                '#ldtt' => (string) ($settings['signing_leader_name'] ?? ''),
            ];

            $feeTableRows = self::buildFeeTableRows($items, $subtotal, $vatRate, $vatAmount, $totalAfter);
            // tbp.docx bảng phí nằm ở Table #2
            return self::fillExistingTemplate($templatePath, $replacements, [2 => $feeTableRows]);
        }

        return self::buildSimpleDocx([
            ['text' => 'THÔNG BÁO NỘP TIỀN — ' . (string) ($feeNotice['so_thong_bao_nop_tien'] ?? ''), 'bold' => true, 'align' => 'center', 'size' => 26],
        ]);
    }

    /**
     * Xuất Giấy chứng nhận hợp quy (.docx) — khớp đầy đủ logic frmExportGcn.vb cho cả gcnnew.docx (TT14/2026) và gcn.docx (mẫu cũ):
     * - Đánh số ghi chú tự động (1), (2), (3)... và chèn đầy đủ vào bảng Phụ lục I (Chú thích / Remarks).
     * - Xóa sạch (*c#), *b#, *a#, *ghichu#, (#stthq), không bao giờ để sót placeholder.
     * - Chỉ giữ Phụ lục II (Danh sách sản phẩm thuộc lô hàng - Table #3) khi là PT7 + SXTN; các trường hợp khác xóa bỏ Phụ lục II.
     *
     * @param array<string, mixed> $dossier
     * @param array<string, mixed> $product
     * @param array<string, mixed> $settings
     */
    public static function generateCertificateDocx(array $dossier, array $product, array $settings, string $templateMode = 'auto'): string
    {
        $cert = (array) ($product['certificate'] ?? []);
        $ngayCap = (string) ($cert['ngay_cap_gcn'] ?? '');
        $ngayHetHan = (string) ($cert['ngay_het_han_gcn'] ?? '');
        $useTt14 = $templateMode === 'tt14' || ($templateMode === 'auto' && ($ngayCap === '' || $ngayCap >= '2026-07-01'));

        $templatePath = self::resolveTemplate(
            $useTt14 ? ['gcnnew.docx', 'gcn_tt14_2026.docx'] : ['gcn.docx', 'gcn_legacy.docx']
        );

        $pt = trim((string) ($product['phuong_thuc_chung_nhan'] ?? '3'));
        $nguonGoc = mb_strtolower(trim((string) ($product['nguon_goc_nhap_khau_sxtn'] ?? '')), 'UTF-8');
        $isSxtn = ($nguonGoc === 'sxtn' || str_contains($nguonGoc, 'sxtn') || str_contains($nguonGoc, 'trong nước'));
        $soGcn = (string) ($cert['so_gcn'] ?? '');
        $codeCr = trim((string) ($product['maquanly_code'] ?? ''));

        $tungay = self::formatVnDate($ngayCap);
        $denngay = self::formatVnDate($ngayHetHan);
        $fromday = self::formatEnDate($ngayCap);
        $today = self::formatEnDate($ngayHetHan);

        $capchovn = trim((string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''));
        $capchoen = trim((string) ($dossier['don_vi_de_nghi_cnhq_en'] ?? ''));
        $diaChiVn = trim((string) ($dossier['dia_chi_dang_ky_kinh_doanh'] ?? ''));
        $diaChiEn = trim((string) ($dossier['dia_chi_en'] ?? ''));

        $hangsxvn = trim((string) ($product['hang_san_xuat_vn'] ?? ''));
        $hangsxen = trim((string) ($product['hang_san_xuat_en'] ?? ''));
        $kyHieu = trim((string) ($product['ky_hieu'] ?? ''));
        $thongTinBoSung = trim((string) ($product['thong_tin_bo_sung'] ?? ''));
        $qcvnStr = trim((string) ($product['quy_chuan_ky_thuat'] ?? ''));
        $ghiChuQcvn = trim((string) ($product['ghi_chu_qcvn'] ?? ''));

        // Xây dựng danh sách chú thích (1), (2), (3)... cho Phụ lục I khớp frmExportGcn.vb
        $stt = 0;
        $ghichus = [];
        $remarkRows = [];

        // 1) Ghi chú Ký hiệu (thong_tin_bo_sung)
        $kyHieuDisplay = $kyHieu;
        if ($thongTinBoSung !== '') {
            $stt++;
            $ghichus[] = "({$stt})";
            $kyHieuDisplay .= "*sup* ({$stt})*sup#";
            $remarkRows[] = ["({$stt})", $thongTinBoSung];
        }

        // 2) Ghi chú Nơi sản xuất / Nhà máy (factories)
        $factories = (array) ($product['factories'] ?? []);
        $validFactories = [];
        foreach ($factories as $f) {
            $nm = trim((string) ($f['nha_may_san_xuat'] ?? ''));
            $dc = trim((string) ($f['dia_chi_noi_san_xuat'] ?? ''));
            if ($nm !== '' || $dc !== '') {
                $validFactories[] = ['nm' => $nm, 'dc' => $dc];
            }
        }
        $noisxText = self::buildManufacturingRemark($pt, $validFactories);
        $hangsxvnDisplay = $hangsxvn;
        $hangsxenDisplay = $hangsxen;
        if ($noisxText !== '') {
            $stt++;
            $ghichus[] = "({$stt})";
            $hangsxvnDisplay = $hangsxvn !== '' ? "{$hangsxvn}*sup* ({$stt})*sup#" : "*sup*({$stt})*sup#";
            if ($hangsxen !== '') {
                $hangsxenDisplay = "{$hangsxen}*sup* ({$stt})*sup#";
            }
            $remarkRows[] = ["({$stt})", $noisxText];
        }

        // 3) Ghi chú Địa chỉ Đơn vị được cấp (*a#)
        $stt++;
        $sttAddr = $stt;
        $ghichus[] = "({$stt})";
        $capchovnDisplay = $capchovn !== '' ? "{$capchovn}*sup* ({$stt})*sup#" : "*sup*({$stt})*sup#";
        $capchoenDisplay = $capchoen !== '' ? "{$capchoen}*sup* ({$stt})*sup#" : '';
        $addrRemark = 'Địa chỉ / *en*Address*en#: ' . $diaChiVn . ($diaChiEn !== '' ? " / *en*{$diaChiEn}*en#" : '');
        $remarkRows[] = ["({$stt})", $addrRemark];

        // 4) Ghi chú QCVN (ghi_chu_qcvn)
        $qctcDisplay = $qcvnStr;
        if ($ghiChuQcvn !== '') {
            $cleanQcNote = str_replace(
                [' (2G và 4G)', ' (3G và 4G)', ' (2G)', ' (4G)', ' (2G, 3G và 4G)', ' (trạm 1-C)', ' (trạm 1-H)', ' (trạm 1-O)', ' (trạm 2-O)'],
                '',
                $ghiChuQcvn
            );
            $stt++;
            $ghichus[] = "({$stt})";
            $qctcDisplay .= "*sup* ({$stt})*sup#";
            $remarkRows[] = ["({$stt})", $cleanQcNote];
        }

        // 5) Hiệu lực & Ghi chú hiệu lực Giấy chứng nhận (*b#)
        $sttHieuLuc = null;
        if ($pt === '3' || ($pt === '7' && !$isSxtn)) {
            $stt++;
            $sttHieuLuc = $stt;
            $ghichus[] = "({$stt})";
            if ($pt === '7') {
                $ghichuGcn = self::buildPt7ShipmentRemark((array) ($product['pt7_lot'] ?? []));
            } else {
                $ghichuGcn = $useTt14
                    ? 'Sản phẩm phải được đánh giá giám sát theo quy định tại Thông tư số 14/2026/TT-BKHCN ngày 09/04/2026 / *en*The product shall be subject to surveillance assessment in accordance with Circular No. 14/2026/TT-BKHCN dated Apr 9, 2026*en#'
                    : 'Sản phẩm phải được đánh giá giám sát theo quy định tại Thông tư số 28/2012/TT-BKHCN ngày 12/12/2012 / *en*The product shall be subject to surveillance assessment in accordance with Circular No. 28/2012/TT-BKHCN dated Dec 12, 2012*en#';
            }
            $extraHieuLuc = trim((string) ($cert['ghi_chu_ve_hieu_luc_gcn'] ?? ''));
            if ($extraHieuLuc !== '') {
                $ghichuGcn = "- {$ghichuGcn}\n- {$extraHieuLuc}";
            }
            $remarkRows[] = ["({$stt})", $ghichuGcn];
        }

        // 6) Dấu hợp quy CR (chỉ hiện nếu doanh nghiệp đã cấp CODE và ngayindau IS NULL hoặc <= CURDATE())
        $sttCr = null;
        if ($codeCr !== '') {
            $stt++;
            $sttCr = $stt;
            $ghichus[] = "({$stt})";
            $remarkRows[] = [
                "({$stt})",
                'Hình dạng, kích thước và việc sử dụng dấu hợp quy thực hiện theo quy định tại Điều 4, Điều 14 và Phụ lục I của Thông tư số 14/2026/TT-BKHCN ngày 09/04/2026 / *en*The design, dimensions and use of the regulation mark shall comply with Article 4, Article 14 and Appendix I to Circular No. 14/2026/TT-BKHCN dated Apr 9, 2026*en#',
            ];
        }

        if ($pt === '3') {
            $hieulucvn = ($tungay !== '' && $denngay !== '') ? "Từ ngày {$tungay} đến ngày {$denngay}" : '5 năm kể từ ngày cấp';
            $hieulucen = ($fromday !== '' && $today !== '') ? "*en*From {$fromday} to {$today}*en#" : '*en*5 years from issue date*en#';
        } elseif ($pt === '7' && $isSxtn) {
            $hieulucvn = "Theo Phụ lục II - Giấy chứng nhận hợp quy số {$soGcn}";
            $hieulucen = "*en*Refer to Appendix II - Certificate No. {$soGcn}*en#";
        } else {
            $hieulucvn = '';
            $hieulucen = '';
        }

        $notevn = $useTt14
            ? 'theo Thông tư số 14/2026/TT-BKHCN ngày 09/04/2026'
            : 'theo Thông tư số 28/2012/TT-BKHCN ngày 12/12/2012';
        $noteen = $useTt14
            ? 'according to Circular No. 14/2026/TT-BKHCN dated Apr 09, 2026'
            : 'according to Circular No. 28/2012/TT-BKHCN dated Dec 12, 2012';

        $noicapCode = $soGcn !== '' ? strtoupper($soGcn[0]) : strtoupper((string) ($dossier['ma_i'] ?? 'A'));
        $noicapvn = match ($noicapCode) {
            'B' => 'TP. Hồ Chí Minh',
            'C' => 'Đà Nẵng',
            default => 'Hà Nội',
        };
        $noicapen = match ($noicapCode) {
            'B' => 'Ho Chi Minh City',
            'C' => 'Danang',
            default => 'Hanoi',
        };

        if ($templatePath !== null) {
            $replacements = [
                ' (*c#)' => '',
                '(*c#)' => '',
                '*c#' => '',
                '*a#' => (string) $sttAddr,
                '*ghichu#' => implode(', ', $ghichus),
                ' (#hieulucvn)' => $hieulucvn !== '' ? " {$hieulucvn}" : '',
                ' (#hieulucen)' => $hieulucen !== '' ? " {$hieulucen}" : '',
                '(#hieulucvn)' => $hieulucvn,
                '(#hieulucen)' => $hieulucen,
                '#hieulucvn' => $hieulucvn,
                '#hieulucen' => $hieulucen,
                'TQC - T12345678' => $codeCr !== '' ? ('TQC - ' . $codeCr) : '',
                '#sogcn' => $soGcn,
                '#spvn' => (string) ($product['ten_san_pham_vn'] ?? ''),
                '#spen' => (string) ($product['ten_san_pham_en'] ?? ''),
                '#nhanhieu' => (string) ($product['nhanhieu'] ?? ''),
                '#kyhieu' => $kyHieuDisplay,
                '#hangsxvn' => $hangsxvnDisplay,
                '#hangsxen' => $hangsxenDisplay,
                '#capchovn' => $capchovnDisplay,
                '#capchoen' => $capchoenDisplay,
                '#qctc' => $qctcDisplay,
                '#notevn' => $notevn,
                '#noteen' => $noteen,
                '#noicapvn' => $noicapvn,
                '#noicapen' => $noicapen,
                '#tungay' => $tungay,
                '#denngay' => $denngay,
                '#fromday' => $fromday,
                '#today' => $today,
                '#pt' => $pt,
                '#chucdanh' => self::firstNonEmpty($settings['signing_leader_title_gcn'] ?? null, 'GIÁM ĐỐC'),
                '#ldtt' => (string) ($settings['signing_leader_name'] ?? ''),
            ];

            // Giữ nguyên run superscript gốc của (*b#) và (#stthq) khi có số; chỉ xóa cả cụm khi null
            if ($sttHieuLuc !== null) {
                $replacements['*b#'] = (string) $sttHieuLuc;
            } else {
                $replacements[' (*b#)'] = '';
                $replacements['(*b#)'] = '';
                $replacements['*b#'] = '';
            }

            if ($sttCr !== null) {
                $replacements['#stthq'] = (string) $sttCr;
            } else {
                $replacements['(#stthq)'] = '';
                $replacements['#stthq'] = '';
            }

            // Điều chỉnh câu chữ đặc thù theo PT7 (khớp frmExportGcn.vb)
            if ($pt === '7') {
                $replacements['Hiệu lực của Giấy chứng nhận'] = 'Hiệu lực của Giấy chứng nhận cho lô hàng';
                $replacements['Validity of the certificate'] = 'Validity of the certificate for the shipment';
                if ($isSxtn) {
                    $replacements['Phụ lục kèm theo'] = 'Phụ lục I kèm theo';
                    $replacements['attached Appendix'] = 'attached Appendix I';
                    $replacements['PHỤ LỤC GIẤY CHỨNG NHẬN'] = 'PHỤ LỤC I GIẤY CHỨNG NHẬN';
                    $replacements['Appendix of the'] = 'Appendix I of the';
                } else {
                    $replacements['Đơn vị được cấp'] = 'Được nhập khẩu bởi';
                    $replacements['Certificate holder'] = 'Imported by';
                }
            }

            // Nếu doanh nghiệp chưa cấp mã CODE dấu hợp quy -> ẩn nhãn dấu hợp quy
            if ($codeCr === '') {
                $replacements['Và được phép sử dụng dấu hợp quy / And permitted to use conformity regulation (CR) mark'] = '';
                $replacements['Dấu hợp quy và  thông tin liên quan'] = '';
                $replacements['Dấu hợp quy và thông tin liên quan'] = '';
                $replacements['CR mark and related information'] = '';
            }

            $baseName = strtolower(basename($templatePath));
            $isNewTemplate = str_contains($baseName, 'gcnnew') || str_contains($baseName, 'tt14');
            // gcnnew.docx: Table #2 là Phụ lục I (Chú thích), Table #3 là Phụ lục II (Danh sách lô hàng PT7 SXTN)
            // gcn.docx: Table #1 là Phụ lục (Chú thích)
            $remarkTableIdx = $isNewTemplate ? 2 : 1;
            $tableInjections = [$remarkTableIdx => $remarkRows];

            // Xóa hoàn toàn Phụ lục II (Table #3) nếu KHÔNG phải PT7 + SXTN (khớp frmExportGcn.vb dòng 546-551)
            $removeTables = ($isNewTemplate && !($pt === '7' && $isSxtn)) ? [3] : [];

            // Tạo ảnh QR Code thật (gọi API TQC + render JPEG thuần PHP) thay cho logo chờ word/media/image1.jpeg
            $mediaReplacements = [];
            if ($isNewTemplate && $soGcn !== '') {
                $qrJpeg = QrCodeService::generateForCertificate($soGcn, (string) ($settings['qr_api_endpoint'] ?? ''));
                if ($qrJpeg !== null) {
                    $mediaReplacements['word/media/image1.jpeg'] = $qrJpeg;
                }
            }

            return self::fillExistingTemplate($templatePath, $replacements, $tableInjections, $removeTables, $codeCr === '', $mediaReplacements);
        }

        return self::buildSimpleDocx([
            ['text' => 'GIẤY CHỨNG NHẬN HỢP QUY — ' . $soGcn, 'bold' => true, 'align' => 'center', 'size' => 28],
            ['text' => 'Đơn vị: ' . $capchovn, 'bold' => false, 'align' => 'left', 'size' => 22],
            ['text' => 'Sản phẩm: ' . (string) ($product['ten_san_pham_vn'] ?? '') . ' — ' . $kyHieu, 'bold' => false, 'align' => 'left', 'size' => 22],
        ]);
    }

    /**
     * Đóng gói toàn bộ GCN (.docx) trong một hồ sơ thành 1 file .zip.
     *
     * @param array<string, mixed> $dossier
     * @param array<int, array<string, mixed>> $products
     * @param array<string, mixed> $settings
     */
    public static function generateCertificatesZip(array $dossier, array $products, array $settings, string $templateMode = 'auto'): string
    {
        $tmpFile = tempnam(sys_get_temp_dir(), 'cnhq_zip_');
        if ($tmpFile === false) {
            throw new RuntimeException('Không thể tạo file tạm .zip.');
        }

        $zip = new ZipArchive();
        if ($zip->open($tmpFile, ZipArchive::CREATE | ZipArchive::OVERWRITE) !== true) {
            @unlink($tmpFile);
            throw new RuntimeException('Không thể khởi tạo file .zip.');
        }

        foreach ($products as $p) {
            $docx = self::generateCertificateDocx($dossier, $p, $settings, $templateMode);
            $soGcn = (string) ($p['certificate']['so_gcn'] ?? ('SP_' . $p['stt']));
            $safe = preg_replace('/[^A-Za-z0-9_-]/', '_', $soGcn . '_' . (string) ($p['ky_hieu'] ?? '')) ?: ('GCN_' . $p['id']);
            $zip->addFromString($safe . '.docx', $docx);
        }

        $zip->close();
        $binary = (string) file_get_contents($tmpFile);
        @unlink($tmpFile);
        return $binary;
    }

    // =========================================================================
    // ENGINE ĐIỀN TEMPLATE .DOCX CHUẨN DOM (HỖ TRỢ RUN-MERGING & TABLE ROWS)
    // =========================================================================

    /**
     * Tìm file mẫu không phân biệt hoa/thường trong backend/storage/templates/.
     *
     * @param array<int, string> $candidates
     */
    public static function resolveTemplate(array $candidates): ?string
    {
        $dir = __DIR__ . '/../../storage/templates';
        if (!is_dir($dir)) {
            return null;
        }
        $files = @scandir($dir);
        if (!is_array($files)) {
            return null;
        }
        $map = [];
        foreach ($files as $f) {
            if ($f === '.' || $f === '..') {
                continue;
            }
            $map[strtolower($f)] = $dir . '/' . $f;
        }
        foreach ($candidates as $cand) {
            $k = strtolower(trim($cand));
            if (isset($map[$k]) && is_file($map[$k])) {
                return $map[$k];
            }
        }
        return null;
    }

    /**
     * @param array<string, string> $replacements
     * @param array<int, array<int, array<int, string>>> $tableInjections [tableIndex => [[cell1, cell2, ...], ...]]
     * @param array<int, int> $removeTableIndices Danh sách chỉ số bảng <w:tbl> cần xóa khỏi document.xml
     * @param array<string, string> $mediaReplacements [zipEntryPath => rawBinary] (VD: thay word/media/image1.jpeg bằng ảnh QR Code)
     */
    private static function fillExistingTemplate(
        string $templatePath,
        array $replacements,
        array $tableInjections = [],
        array $removeTableIndices = [],
        bool $removeCrMarkShape = false,
        array $mediaReplacements = []
    ): string {
        $tmpFile = tempnam(sys_get_temp_dir(), 'cnhq_docx_');
        if ($tmpFile === false) {
            throw new RuntimeException('Không thể tạo file tạm để xuất Word.');
        }
        copy($templatePath, $tmpFile);

        $zip = new ZipArchive();
        if ($zip->open($tmpFile) !== true) {
            @unlink($tmpFile);
            throw new RuntimeException('Không thể mở file mẫu .docx.');
        }

        // Sắp xếp key dài hơn trước để tránh thay thế chồng lấn (VD: #truongdoanCh trước #truongdoan, (#hieulucvn) trước #hieulucvn)
        uksort($replacements, static fn (string $a, string $b): int => strlen($b) <=> strlen($a));

        for ($i = 0; $i < $zip->numFiles; $i++) {
            $name = $zip->getNameIndex($i);
            if ($name === false) {
                continue;
            }
            if (!preg_match('#^word/(document|header\d*|footer\d*)\.xml$#', $name)) {
                continue;
            }
            $xml = $zip->getFromName($name);
            if ($xml === false) {
                continue;
            }

            $updatedXml = self::processXmlWithDom(
                $xml,
                $replacements,
                $name === 'word/document.xml' ? $tableInjections : [],
                $name === 'word/document.xml' ? $removeTableIndices : [],
                $name === 'word/document.xml' && $removeCrMarkShape
            );
            $zip->addFromString($name, $updatedXml);
        }

        // Thay thế file ảnh nhúng bên trong gói .docx (VD: QR Code thay cho logo chờ)
        foreach ($mediaReplacements as $entryName => $binary) {
            if ($zip->locateName($entryName) !== false) {
                $zip->addFromString($entryName, $binary);
            }
        }

        $zip->close();
        $content = (string) file_get_contents($tmpFile);
        @unlink($tmpFile);
        return $content;
    }

    /**
     * Xử lý XML bằng DOMDocument:
     * 1) Xóa shape dấu hợp quy (CR mark) nếu doanh nghiệp chưa được phép in dấu (khớp DelSharp() trong frmExportGcn.vb).
     * 2) Ghép run ảo trên từng đoạn <w:p> để thay thế chính xác 100% các placeholder bị Word tách lẻ nhiều <w:t>.
     * 3) Chèn thêm các dòng bảng <w:tr> động giữ nguyên khung viền & font chữ.
     * 4) Xóa các bảng tùy chọn (VD: Phụ lục II của gcnnew.docx khi không phải PT7 SXTN).
     * 5) Chuyển toàn bộ cặp *en*...*en# thành in nghiêng thật (<w:i/>) và xóa sạch marker.
     *
     * @param array<string, string> $replacements
     * @param array<int, array<int, array<int, string>>> $tableInjections
     * @param array<int, int> $removeTableIndices
     */
    private static function processXmlWithDom(
        string $xml,
        array $replacements,
        array $tableInjections,
        array $removeTableIndices = [],
        bool $removeCrMarkShape = false
    ): string {
        $dom = new DOMDocument('1.0', 'UTF-8');
        $dom->preserveWhiteSpace = true;
        $dom->formatOutput = false;
        if (!@$dom->loadXML($xml)) {
            // Fallback raw string nếu XML bất thường
            foreach ($replacements as $k => $v) {
                $escaped = htmlspecialchars($v, ENT_XML1 | ENT_QUOTES, 'UTF-8');
                $xml = str_replace($k, $escaped, $xml);
            }
            return str_ireplace(['*en*', '*en#', '*sup*', '*sup#', '*sub*', '*sub#', '<sup>', '</sup>', '<sub>', '</sub>'], '', $xml);
        }

        $xpath = new DOMXPath($dom);
        $xpath->registerNamespace('w', self::W_NS);
        $xpath->registerNamespace('mc', 'http://schemas.openxmlformats.org/markup-compatibility/2006');

        // Bước 0: Xóa khung ảnh dấu hợp quy (CR) nếu chưa được phép in dấu hợp quy (không đụng logo TQC)
        if ($removeCrMarkShape) {
            self::removeCrMarkShapes($xpath);
        }

        // Bước 1: Thay thế placeholder trên mọi <w:p> (kể cả token bị Word tách qua nhiều <w:t>)
        $paragraphs = $xpath->query('//w:p');
        if ($paragraphs !== false) {
            foreach ($paragraphs as $p) {
                $tNodes = $xpath->query('.//w:t', $p);
                if ($tNodes === false || $tNodes->length === 0) {
                    continue;
                }

                $texts = [];
                $offsets = [];
                $cursor = 0;
                foreach ($tNodes as $idx => $tNode) {
                    $val = $tNode->nodeValue ?? '';
                    $len = strlen($val);
                    $texts[$idx] = $val;
                    $offsets[$idx] = [$cursor, $cursor + $len];
                    $cursor += $len;
                }

                $full = implode('', $texts);
                if ($full === '') {
                    continue;
                }

                $changed = false;
                foreach ($replacements as $search => $replace) {
                    while (($pos = strpos($full, $search)) !== false) {
                        $changed = true;
                        $endPos = $pos + strlen($search);
                        $cleanReplace = $replace;

                        $firstTouched = true;
                        for ($i = 0; $i < count($texts); $i++) {
                            [$s, $e] = $offsets[$i];
                            if ($e <= $pos || $s >= $endPos) {
                                continue;
                            }
                            $localStart = max(0, $pos - $s);
                            $localEnd = min(strlen($texts[$i]), $endPos - $s);
                            $before = substr($texts[$i], 0, $localStart);
                            $after = substr($texts[$i], $localEnd);

                            if ($firstTouched) {
                                $texts[$i] = $before . $cleanReplace . $after;
                                $firstTouched = false;
                            } else {
                                $texts[$i] = $before . $after;
                            }
                        }

                        // Tính lại offsets sau khi thay thế
                        $cursor = 0;
                        foreach ($texts as $i => $val) {
                            $len = strlen($val);
                            $offsets[$i] = [$cursor, $cursor + $len];
                            $cursor += $len;
                        }
                        $full = implode('', $texts);
                    }
                }

                if ($changed) {
                    foreach ($tNodes as $idx => $tNode) {
                        if (!($tNode instanceof DOMElement)) {
                            continue;
                        }
                        $newVal = $texts[$idx];
                        if (str_contains($newVal, "\n")) {
                            self::setTextWithLineBreaks($dom, $tNode, $newVal);
                        } else {
                            $tNode->nodeValue = '';
                            $tNode->appendChild($dom->createTextNode($newVal));
                            if ($newVal !== '' && ($newVal[0] === ' ' || $newVal[strlen($newVal) - 1] === ' ')) {
                                $tNode->setAttribute('xml:space', 'preserve');
                            }
                        }
                    }
                }
            }
        }

        // Bước 2: Chèn thêm dòng bảng <w:tr> động (TBP, Báo giá, Lấy mẫu PT7, Danh sách SP đoàn ĐG, Phụ lục GCN)
        $tables = $xpath->query('//w:tbl');
        if (!empty($tableInjections) && $tables !== false) {
            foreach ($tableInjections as $tblIndex => $rowsData) {
                if (empty($rowsData) || $tblIndex >= $tables->length) {
                    continue;
                }
                $tbl = $tables->item($tblIndex);
                if (!($tbl instanceof DOMElement)) {
                    continue;
                }
                $headerTr = $xpath->query('./w:tr', $tbl)?->item(0);
                $colCount = 0;
                if ($headerTr instanceof DOMElement) {
                    $colCount = $xpath->query('./w:tc', $headerTr)?->length ?? 0;
                }
                foreach ($rowsData as $rowSpec) {
                    $isBoldRow = false;
                    $cells = $rowSpec;
                    if (isset($rowSpec['cells']) && is_array($rowSpec['cells'])) {
                        $cells = $rowSpec['cells'];
                        $isBoldRow = !empty($rowSpec['bold']);
                    }
                    $tr = self::createTableRow($dom, $cells, max($colCount, count($cells)), $isBoldRow);
                    $tbl->appendChild($tr);
                }
            }
        }

        // Bước 3: Xóa các bảng tùy chọn (duyệt ngược chỉ số để không làm lệch vị trí DOM)
        if (!empty($removeTableIndices) && $tables !== false) {
            $sortedRemove = array_unique(array_map('intval', $removeTableIndices));
            rsort($sortedRemove, SORT_NUMERIC);
            foreach ($sortedRemove as $rmIdx) {
                if ($rmIdx >= 0 && $rmIdx < $tables->length) {
                    $rmTbl = $tables->item($rmIdx);
                    if ($rmTbl instanceof DOMElement && $rmTbl->parentNode !== null) {
                        $rmTbl->parentNode->removeChild($rmTbl);
                    }
                }
            }
        }

        // Bước 4: Áp dụng in nghiêng (*en*...*en#), chỉ số trên/dưới (*sup*/<sup>, *sub*/<sub>) và số thứ tự tiếng Anh (1^st, 2^nd...)
        self::applyRichTextMarkers($dom, $xpath);

        return $dom->saveXML() ?: $xml;
    }

    /**
     * Xóa toàn bộ khung ảnh & text box Dấu hợp quy (CR) trong ô chứa "TQC - T12345678"
     * khi DN chưa có CODE hoặc ngayindau > CURDATE() (không đụng tới ảnh QR Code ở ô bên trái).
     */
    private static function removeCrMarkShapes(DOMXPath $xpath): void
    {
        $nodes = $xpath->query(
            '//w:tc[contains(., "TQC - T12345678")]//mc:AlternateContent'
            . ' | //w:tc[contains(., "TQC - T12345678")]//w:drawing'
            . ' | //w:tc[contains(., "TQC - T12345678")]//w:pict'
        );
        if ($nodes === false) {
            return;
        }
        $toRemove = [];
        foreach ($nodes as $n) {
            $toRemove[] = $n;
        }
        foreach ($toRemove as $n) {
            if ($n->parentNode !== null) {
                $n->parentNode->removeChild($n);
            }
        }
    }

    /**
     * Chuyển các marker định dạng trong <w:t> thành XML định dạng thật của Word:
     * - *en*...*en#                -> in nghiêng (<w:i/><w:iCs/>)
     * - *sup*...*sup#, <sup>...</sup> -> chỉ số trên / superscript (<w:vertAlign w:val="superscript"/>)
     * - *sub*...*sub#, <sub>...</sub> -> chỉ số dưới / subscript (<w:vertAlign w:val="subscript"/>)
     * - 1^st, 2^nd, 3^rd, 4^th...  -> xóa dấu ^ và đặt hậu tố thành superscript (khớp ReplaceOrdinalSuperscript)
     */
    private static function applyRichTextMarkers(DOMDocument $dom, DOMXPath $xpath): void
    {
        $allTNodes = $xpath->query('//w:t');
        if ($allTNodes === false || $allTNodes->length === 0) {
            return;
        }

        $markerDetect = '/\*en\*|\*en#|\*sup\*|\*sup#|\*sub\*|\*sub#|<\s*\/?\s*(?:sup|sub)\s*>|\d+\^(?:st|nd|rd|th)\b/iu';

        // Thu thập danh sách <w:r> cần tách trước để tránh thay đổi DOM khi đang duyệt
        $runsToProcess = [];
        foreach ($allTNodes as $tNode) {
            $val = $tNode->nodeValue ?? '';
            if ($val === '' || preg_match($markerDetect, $val) !== 1) {
                continue;
            }
            $run = $tNode->parentNode;
            if ($run instanceof DOMElement && $run->localName === 'r') {
                $runsToProcess[spl_object_id($run)] = $run;
            }
        }

        if (empty($runsToProcess)) {
            return;
        }

        $splitPattern = '/(\*en\*|\*en#|\*sup\*|\*sup#|\*sub\*|\*sub#|<\s*sup\s*>|<\s*\/\s*sup\s*>|<\s*sub\s*>|<\s*\/\s*sub\s*>|\d+\^(?:st|nd|rd|th)\b)/iu';

        foreach ($runsToProcess as $run) {
            $parentP = $run->parentNode;
            if ($parentP === null) {
                continue;
            }
            $origRPr = $xpath->query('./w:rPr', $run)?->item(0);

            $inItalic = false;
            $vertAlign = null; // null | 'superscript' | 'subscript'
            $newRuns = [];
            $children = [];
            foreach ($run->childNodes as $ch) {
                $children[] = $ch;
            }

            foreach ($children as $ch) {
                if (!($ch instanceof DOMElement)) {
                    continue;
                }
                if ($ch->localName === 'rPr') {
                    continue;
                }
                if ($ch->localName === 'br') {
                    $brRun = $dom->createElementNS(self::W_NS, 'w:r');
                    if ($origRPr instanceof DOMElement) {
                        $brRun->appendChild($origRPr->cloneNode(true));
                    }
                    $brRun->appendChild($dom->createElementNS(self::W_NS, 'w:br'));
                    $newRuns[] = $brRun;
                    continue;
                }
                if ($ch->localName === 't') {
                    $raw = $ch->nodeValue ?? '';
                    $tokens = preg_split($splitPattern, $raw, -1, PREG_SPLIT_DELIM_CAPTURE);
                    if (!is_array($tokens)) {
                        $tokens = [$raw];
                    }
                    foreach ($tokens as $tok) {
                        if ($tok === '') {
                            continue;
                        }
                        $lower = strtolower($tok);
                        if ($lower === '*en*') {
                            $inItalic = true;
                            continue;
                        }
                        if ($lower === '*en#') {
                            $inItalic = false;
                            continue;
                        }
                        if ($lower === '*sup*' || preg_match('/^<\s*sup\s*>$/i', $tok) === 1) {
                            $vertAlign = 'superscript';
                            continue;
                        }
                        if ($lower === '*sup#' || preg_match('/^<\s*\/\s*sup\s*>$/i', $tok) === 1) {
                            $vertAlign = null;
                            continue;
                        }
                        if ($lower === '*sub*' || preg_match('/^<\s*sub\s*>$/i', $tok) === 1) {
                            $vertAlign = 'subscript';
                            continue;
                        }
                        if ($lower === '*sub#' || preg_match('/^<\s*\/\s*sub\s*>$/i', $tok) === 1) {
                            $vertAlign = null;
                            continue;
                        }
                        if (preg_match('/^(\d+)\^(st|nd|rd|th)$/i', $tok, $ordMatch) === 1) {
                            $newRuns[] = self::createStyledTextRun($dom, $xpath, $origRPr instanceof DOMElement ? $origRPr : null, $ordMatch[1], $inItalic, $vertAlign);
                            $newRuns[] = self::createStyledTextRun($dom, $xpath, $origRPr instanceof DOMElement ? $origRPr : null, strtolower($ordMatch[2]), $inItalic, 'superscript');
                            continue;
                        }
                        $newRuns[] = self::createStyledTextRun($dom, $xpath, $origRPr instanceof DOMElement ? $origRPr : null, $tok, $inItalic, $vertAlign);
                    }
                }
            }

            foreach ($newRuns as $nr) {
                $parentP->insertBefore($nr, $run);
            }
            $parentP->removeChild($run);
        }
    }

    private static function createStyledTextRun(
        DOMDocument $dom,
        DOMXPath $xpath,
        ?DOMElement $origRPr,
        string $text,
        bool $inItalic,
        ?string $vertAlign
    ): DOMElement {
        $segRun = $dom->createElementNS(self::W_NS, 'w:r');
        $rPr = ($origRPr instanceof DOMElement)
            ? $origRPr->cloneNode(true)
            : $dom->createElementNS(self::W_NS, 'w:rPr');

        if ($rPr instanceof DOMElement) {
            if ($inItalic) {
                $italicBefore = $xpath->query('./w:color | ./w:spacing | ./w:w | ./w:kern | ./w:position | ./w:sz | ./w:szCs | ./w:highlight | ./w:u | ./w:vertAlign | ./w:lang', $rPr)?->item(0);
                if (($xpath->query('./w:i', $rPr)?->length ?? 0) === 0) {
                    $iEl = $dom->createElementNS(self::W_NS, 'w:i');
                    if ($italicBefore !== null) {
                        $rPr->insertBefore($iEl, $italicBefore);
                    } else {
                        $rPr->appendChild($iEl);
                    }
                }
                if (($xpath->query('./w:iCs', $rPr)?->length ?? 0) === 0) {
                    $iCsEl = $dom->createElementNS(self::W_NS, 'w:iCs');
                    if ($italicBefore !== null) {
                        $rPr->insertBefore($iCsEl, $italicBefore);
                    } else {
                        $rPr->appendChild($iCsEl);
                    }
                }
            }

            if ($vertAlign !== null) {
                $oldVaList = $xpath->query('./w:vertAlign', $rPr);
                if ($oldVaList !== false) {
                    foreach ($oldVaList as $oldVa) {
                        $rPr->removeChild($oldVa);
                    }
                }
                $vaEl = $dom->createElementNS(self::W_NS, 'w:vertAlign');
                $vaEl->setAttributeNS(self::W_NS, 'w:val', $vertAlign);
                $vaBefore = $xpath->query('./w:rtl | ./w:cs | ./w:em | ./w:lang | ./w:eastAsianLayout', $rPr)?->item(0);
                if ($vaBefore !== null) {
                    $rPr->insertBefore($vaEl, $vaBefore);
                } else {
                    $rPr->appendChild($vaEl);
                }
            }
        }

        $segRun->appendChild($rPr);
        $newT = $dom->createElementNS(self::W_NS, 'w:t');
        $newT->setAttribute('xml:space', 'preserve');
        $newT->appendChild($dom->createTextNode($text));
        $segRun->appendChild($newT);
        return $segRun;
    }

    private static function setTextWithLineBreaks(DOMDocument $dom, DOMElement $tNode, string $text): void
    {
        $lines = explode("\n", str_replace("\r\n", "\n", $text));
        $parentRun = $tNode->parentNode;
        $tNode->nodeValue = '';
        $tNode->appendChild($dom->createTextNode($lines[0]));
        $tNode->setAttribute('xml:space', 'preserve');

        if ($parentRun === null) {
            return;
        }
        $refNode = $tNode->nextSibling;
        for ($i = 1; $i < count($lines); $i++) {
            $br = $dom->createElementNS(self::W_NS, 'w:br');
            $nextT = $dom->createElementNS(self::W_NS, 'w:t');
            $nextT->setAttribute('xml:space', 'preserve');
            $nextT->appendChild($dom->createTextNode($lines[$i]));
            if ($refNode !== null) {
                $parentRun->insertBefore($br, $refNode);
                $parentRun->insertBefore($nextT, $refNode);
            } else {
                $parentRun->appendChild($br);
                $parentRun->appendChild($nextT);
            }
        }
    }

    /** @param array<int, string> $cells */
    private static function createTableRow(DOMDocument $dom, array $cells, int $colCount, bool $bold = false): DOMElement
    {
        $tr = $dom->createElementNS(self::W_NS, 'w:tr');
        for ($c = 0; $c < $colCount; $c++) {
            $val = (string) ($cells[$c] ?? '');
            $tc = $dom->createElementNS(self::W_NS, 'w:tc');

            $tcPr = $dom->createElementNS(self::W_NS, 'w:tcPr');
            $borders = $dom->createElementNS(self::W_NS, 'w:tcBorders');
            foreach (['top', 'left', 'bottom', 'right'] as $side) {
                $b = $dom->createElementNS(self::W_NS, 'w:' . $side);
                $b->setAttributeNS(self::W_NS, 'w:val', 'single');
                $b->setAttributeNS(self::W_NS, 'w:sz', '4');
                $b->setAttributeNS(self::W_NS, 'w:space', '0');
                $b->setAttributeNS(self::W_NS, 'w:color', '000000');
                $borders->appendChild($b);
            }
            $tcPr->appendChild($borders);
            $tc->appendChild($tcPr);

            $p = $dom->createElementNS(self::W_NS, 'w:p');
            $pPr = $dom->createElementNS(self::W_NS, 'w:pPr');
            $jc = $dom->createElementNS(self::W_NS, 'w:jc');
            $align = ($c === 0) ? 'center' : (($c >= 2 && $colCount === 5) ? 'right' : 'left');
            $jc->setAttributeNS(self::W_NS, 'w:val', $align);
            $pPr->appendChild($jc);
            $p->appendChild($pPr);

            $r = $dom->createElementNS(self::W_NS, 'w:r');
            $rPr = $dom->createElementNS(self::W_NS, 'w:rPr');
            $fonts = $dom->createElementNS(self::W_NS, 'w:rFonts');
            $fonts->setAttributeNS(self::W_NS, 'w:ascii', 'Times New Roman');
            $fonts->setAttributeNS(self::W_NS, 'w:hAnsi', 'Times New Roman');
            $fonts->setAttributeNS(self::W_NS, 'w:cs', 'Times New Roman');
            $rPr->appendChild($fonts);
            if ($bold) {
                $rPr->appendChild($dom->createElementNS(self::W_NS, 'w:b'));
            }
            $sz = $dom->createElementNS(self::W_NS, 'w:sz');
            $sz->setAttributeNS(self::W_NS, 'w:val', '22');
            $rPr->appendChild($sz);
            $r->appendChild($rPr);

            $lines = explode("\n", str_replace(["\r\n", "\r"], "\n", $val));
            foreach ($lines as $lIdx => $lineText) {
                if ($lIdx > 0) {
                    $r->appendChild($dom->createElementNS(self::W_NS, 'w:br'));
                }
                $t = $dom->createElementNS(self::W_NS, 'w:t');
                $t->setAttribute('xml:space', 'preserve');
                $t->appendChild($dom->createTextNode($lineText));
                $r->appendChild($t);
            }
            $p->appendChild($r);
            $tc->appendChild($p);
            $tr->appendChild($tc);
        }
        return $tr;
    }

    /**
     * @param array<int, array{nm: string, dc: string}> $factories
     */
    private static function buildManufacturingRemark(string $pt, array $factories): string
    {
        if (empty($factories)) {
            return '';
        }
        $prefix = 'Nơi sản xuất / *en*Place of manufacturing*en#: ';
        if ($pt === '7') {
            $first = $factories[0];
            $nsx = trim($first['nm'] . ($first['nm'] !== '' && $first['dc'] !== '' ? ', ' : '') . $first['dc']);
            return "- {$prefix}{$nsx}\n- Thông tin về hãng sản xuất, nơi sản xuất do đơn vị được cấp giấy chứng nhận tự khai báo và chịu trách nhiệm / *en*The information about manufacturer and place of manufacturing based on the declaration and responsibility of the certificate holder.*en#";
        }

        if (count($factories) === 1) {
            $f = $factories[0];
            if ($f['nm'] === '') {
                return $prefix . $f['dc'];
            }
            return $prefix . $f['nm'] . ($f['dc'] !== '' ? "\nĐịa chỉ / *en*Address*en#: " . $f['dc'] : '');
        }

        $lines = [$prefix];
        foreach ($factories as $i => $f) {
            $num = $i + 1;
            $lines[] = "{$num}. {$f['nm']}";
            if ($f['dc'] !== '') {
                $lines[] = 'Địa chỉ / *en*Address*en#: ' . $f['dc'];
            }
        }
        return implode("\n", $lines);
    }

    /**
     * @param array<string, mixed> $pt7Lot
     */
    private static function buildPt7ShipmentRemark(array $pt7Lot): string
    {
        $docs = (array) ($pt7Lot['docs'] ?? []);
        $tkVi = [];
        $tkEn = [];
        $hdVi = [];
        $hdEn = [];

        foreach ($docs as $doc) {
            $type = strtoupper(trim((string) ($doc['doc_type'] ?? 'TKHQ')));
            $so = trim((string) ($doc['so_chung_tu'] ?? ''));
            $ngayRaw = trim((string) ($doc['ngay_chung_tu'] ?? ''));
            if ($so === '') {
                continue;
            }
            $nVi = self::formatVnDate($ngayRaw);
            $nEn = self::formatEnDate($ngayRaw);
            if ($type === 'HOADON') {
                $hdVi[] = $nVi !== '' ? "{$so} ngày {$nVi}" : $so;
                $hdEn[] = $nEn !== '' ? "{$so} dated {$nEn}" : $so;
            } else {
                $tkVi[] = $nVi !== '' ? "{$so} ngày {$nVi}" : $so;
                $tkEn[] = $nEn !== '' ? "{$so} dated {$nEn}" : $so;
            }
        }

        $joinList = static function (array $arr, string $conj): string {
            $c = count($arr);
            if ($c === 0) {
                return '';
            }
            if ($c === 1) {
                return $arr[0];
            }
            if ($c === 2) {
                return $arr[0] . " {$conj} " . $arr[1];
            }
            return implode(', ', array_slice($arr, 0, -1)) . " {$conj} " . $arr[$c - 1];
        };

        $viParts = [];
        $enParts = [];
        if (!empty($tkVi)) {
            $viParts[] = 'Tờ khai hàng hóa nhập khẩu số ' . $joinList($tkVi, 'và');
            $enParts[] = 'Import Declaration No. ' . $joinList($tkEn, 'and');
        }
        if (!empty($hdVi)) {
            $viParts[] = 'Hóa đơn số ' . $joinList($hdVi, 'và');
            $enParts[] = 'Invoice No. ' . $joinList($hdEn, 'and');
        }

        $slRaw = trim((string) ($pt7Lot['so_luong_sp_cua_lo_hang_pt7'] ?? ''));
        $slNum = (int) preg_replace('/[^0-9]/', '', $slRaw);
        if ($slNum > 0) {
            $slPad = str_pad((string) $slNum, 2, '0', STR_PAD_LEFT);
            $viParts[] = "Số lượng sản phẩm thuộc lô hàng: {$slPad}";
            $enParts[] = "Number of products in the shipment: {$slPad}";
        }

        $note = trim((string) ($pt7Lot['ghi_chu_thong_tin_lo_hang_pt7'] ?? ''));
        $viStr = implode('; ', $viParts);
        $enStr = implode('; ', $enParts);
        $res = "Thông tin của lô hàng / *en*Information of shipment*en#:\n" . trim($viStr . ($enStr !== '' ? " / *en*{$enStr}*en#" : ''));
        if ($note !== '') {
            $res .= '; ' . $note;
        }
        return $res;
    }

    private static function firstNonEmpty(mixed ...$candidates): string
    {
        foreach ($candidates as $c) {
            if ($c === null) {
                continue;
            }
            $s = trim((string) $c);
            if ($s !== '') {
                return $s;
            }
        }
        return '';
    }

    /**
     * @param array<int, array<string, mixed>> $items
     * @return array<int, array<string, mixed>>
     */
    private static function buildFeeTableRows(array $items, float $subtotal, float $vatRate, float $vatAmount, float $totalAfter, bool $isQuote = false): array
    {
        $rows = [];
        $idx = 0;
        foreach ($items as $it) {
            if (isset($it['is_active']) && !(bool) $it['is_active']) {
                continue;
            }
            $idx++;
            $isHeaderRow = ($it['dongia'] === null && $it['soluong'] === null && $it['thanhtien'] === null);
            if ($isHeaderRow) {
                $rows[] = [
                    'bold' => false,
                    'cells' => [
                        (string) ($it['stt'] ?: $idx),
                        (string) ($it['loaiphi'] ?? ''),
                        '',
                        '',
                        '',
                    ],
                ];
                continue;
            }

            $dgText = number_format((float) ($it['dongia'] ?? 0), 0, ',', '.');
            $ghichu = trim((string) ($it['ghichu'] ?? ''));
            if ($isQuote && $ghichu !== '') {
                $dgText .= '/' . $ghichu;
            }

            $rows[] = [
                'bold' => false,
                'cells' => [
                    (string) ($it['stt'] ?: $idx),
                    (string) ($it['loaiphi'] ?? ''),
                    $dgText,
                    rtrim(rtrim(number_format((float) ($it['soluong'] ?? 0), 2, '.', ''), '0'), '.'),
                    number_format((float) ($it['thanhtien'] ?? 0), 0, ',', '.'),
                ],
            ];
        }

        if ($isQuote) {
            // Khớp chính xác 3 dòng tổng kết của frmBaogia.vb (mẫu bg.docx)
            $vatLabel = rtrim(rtrim(number_format($vatRate, 2, '.', ''), '0'), '.');
            $rows[] = ['bold' => true, 'cells' => ['', 'Cộng', '', '', number_format($subtotal, 0, ',', '.')]];
            $rows[] = ['bold' => true, 'cells' => ['', "Thuế GTGT (VAT {$vatLabel}%)", '', '', number_format($vatAmount, 0, ',', '.')]];
            $rows[] = ['bold' => true, 'cells' => ['', 'Tổng cộng', '', '', number_format($totalAfter, 0, ',', '.')]];
        } else {
            $rows[] = ['bold' => true, 'cells' => ['', 'Cộng tiền trước thuế GTGT', '', '', number_format($subtotal, 0, ',', '.')]];
            $rows[] = ['bold' => false, 'cells' => ['', "Thuế GTGT ({$vatRate}%)", '', '', number_format($vatAmount, 0, ',', '.')]];
            $rows[] = ['bold' => true, 'cells' => ['', 'Tổng cộng tiền thanh toán', '', '', number_format($totalAfter, 0, ',', '.')]];
        }
        return $rows;
    }

    /**
     * @param array<int, array<string, mixed>> $products
     * @return array{ten_sp: string, ky_hieu: string, qcvn: string}
     */
    private static function summarizeProducts(array $products): array
    {
        $sp = [];
        $kh = [];
        $qc = [];
        foreach ($products as $p) {
            if (!empty($p['ten_san_pham_vn'])) {
                $sp[(string) $p['ten_san_pham_vn']] = true;
            }
            if (!empty($p['ky_hieu'])) {
                $kh[] = (string) $p['ky_hieu'];
            }
            if (!empty($p['quy_chuan_ky_thuat'])) {
                $qc[(string) $p['quy_chuan_ky_thuat']] = true;
            }
        }
        return [
            'ten_sp' => implode('; ', array_keys($sp)),
            'ky_hieu' => implode('; ', $kh),
            'qcvn' => implode('; ', array_keys($qc)),
        ];
    }

    private static function formatVnDate(string $ymd): string
    {
        if (preg_match('/^(\d{4})-(\d{2})-(\d{2})$/', trim($ymd), $m) === 1) {
            return "{$m[3]}/{$m[2]}/{$m[1]}";
        }
        return trim($ymd);
    }

    private static function formatVnLongDate(string $ymd): string
    {
        if (preg_match('/^(\d{4})-(\d{2})-(\d{2})$/', trim($ymd), $m) === 1) {
            return "ngày {$m[3]} tháng {$m[2]} năm {$m[1]}";
        }
        return trim($ymd);
    }

    private static function formatEnDate(string $ymd): string
    {
        $dt = \DateTimeImmutable::createFromFormat('!Y-m-d', trim($ymd));
        return $dt instanceof \DateTimeImmutable ? $dt->format('M d, Y') : trim($ymd);
    }

    private static function regionCityName(string $maI): string
    {
        return match (strtoupper(trim($maI))) {
            'B' => 'TP. Hồ Chí Minh',
            'C' => 'Đà Nẵng',
            default => 'Hà Nội',
        };
    }

    private static function initialsOf(string $a, string $b): string
    {
        $make = static function (string $name): string {
            $parts = preg_split('/\s+/u', trim($name)) ?: [];
            $out = '';
            foreach ($parts as $p) {
                if ($p !== '') {
                    $out .= mb_strtoupper(mb_substr($p, 0, 1, 'UTF-8'), 'UTF-8');
                }
            }
            return $out;
        };
        return implode(', ', array_filter([$make($a), $make($b)]));
    }

    /**
     * @param array<int, array{text: string, bold: bool, align: string, size: int}> $paragraphs
     */
    private static function buildSimpleDocx(array $paragraphs): string
    {
        $tmpFile = tempnam(sys_get_temp_dir(), 'cnhq_docx_');
        if ($tmpFile === false) {
            throw new RuntimeException('Không thể tạo file tạm để xuất Word.');
        }

        $zip = new ZipArchive();
        if ($zip->open($tmpFile, ZipArchive::CREATE | ZipArchive::OVERWRITE) !== true) {
            @unlink($tmpFile);
            throw new RuntimeException('Không thể khởi tạo file .docx.');
        }

        $contentTypes = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
            . '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>'
            . '<Default Extension="xml" ContentType="application/xml"/>'
            . '<Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>'
            . '</Types>';

        $rels = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
            . '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>'
            . '</Relationships>';

        $bodyXml = '';
        foreach ($paragraphs as $p) {
            $align = in_array($p['align'], ['left', 'center', 'right', 'both'], true) ? $p['align'] : 'left';
            $boldXml = $p['bold'] ? '<w:b/>' : '';
            $sz = max(16, (int) $p['size']);
            $text = htmlspecialchars($p['text'], ENT_XML1 | ENT_QUOTES, 'UTF-8');
            $bodyXml .= '<w:p>'
                . '<w:pPr><w:jc w:val="' . $align . '"/><w:spacing w:after="100"/></w:pPr>'
                . '<w:r><w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman"/>'
                . $boldXml . '<w:sz w:val="' . $sz . '"/><w:szCs w:val="' . $sz . '"/></w:rPr>'
                . '<w:t xml:space="preserve">' . $text . '</w:t></w:r></w:p>';
        }

        $documentXml = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">'
            . '<w:body>' . $bodyXml
            . '<w:sectPr><w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="1134" w:right="1134" w:bottom="1134" w:left="1417"/></w:sectPr>'
            . '</w:body></w:document>';

        $zip->addFromString('[Content_Types].xml', $contentTypes);
        $zip->addFromString('_rels/.rels', $rels);
        $zip->addFromString('word/document.xml', $documentXml);
        $zip->close();

        $content = (string) file_get_contents($tmpFile);
        @unlink($tmpFile);
        return $content;
    }
}
