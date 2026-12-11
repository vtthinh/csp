<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AttachmentStorageService;
use App\Services\AuditLogService;
use App\Services\CertificateCodeService;
use App\Services\CommentLogService;
use App\Services\DocxTemplateService;
use App\Services\NotificationService;
use App\Services\XlsxService;
use PDO;

/**
 * Nghiệp vụ tiếp nhận hồ sơ trực tuyến dành cho Doanh nghiệp (Portal Khách hàng).
 * - Chỉ thao tác trên hồ sơ thuộc đúng dn1_id đang đăng nhập.
 * - Tự điền & khóa các thông tin doanh nghiệp đã phê duyệt trong tbldn1.
 * - Hỗ trợ nạp trực tiếp từ mẫu Excel input.xlsx (43 cột) và đính kèm 5 định dạng <= 150MB.
 */
final class PortalDossierController
{
    /** @var array<int, string> */
    private const INPUT_XLSX_HEADERS = [
        'don_vi_de_nghi_cnhq_vn', 'don_vi_de_nghi_cnhq_en', 'ma_so_dn',
        'dia_chi_dang_ky_kinh_doanh', 'dia_chi_danh_gia', 'email_nhan_hoa_don',
        'ten_don_vi_bao_phi', 'ma_so_dn_bao_phi', 'dia_chi_dkkd_don_vi_bao_phi',
        'nguoi_lien_he', 'so_dien_thoai', 'hinh_thuc_nop_hs',
        'ten_san_pham_vn', 'ten_san_pham_en', 'ky_hieu', 'thong_tin_bo_sung', 'ma_hs',
        'hang_san_xuat_vn', 'hang_san_xuat_en', 'nha_may_san_xuat', 'dia_chi_noi_san_xuat',
        'phuong_thuc_chung_nhan', 'so_gcn_iso_pt1', 'ngay_cap_iso_pt1', 'ngay_het_han_iso_pt1', 'to_chuc_cap_iso_pt1',
        'so_dang_ky_ktcl_pt7', 'ngay_xac_nhan_dang_ky_ktcl_pt7', 'so_to_khai_hai_quan_pt7', 'ngay_to_khai_hai_quan_pt7',
        'so_luong_sp_cua_lo_hang_pt7', 'ghi_chu_thong_tin_lo_hang_pt7',
        'nguon_goc_nhap_khau_sxtn', 'nguon_goc_sp_mau', 'so_ket_qua_do_kiem', 'ngay_cap_ket_qua_do',
        'ten_don_vi_do_kiem_vn', 'ten_don_vi_do_kiem_en', 'serial_mau_san_pham_do_kiem',
        'quy_chuan_ky_thuat', 'loai_chung_chi', 'hsgom', 'hinhthuc',
    ];

    public function bootstrap(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $pdo = Database::pdo();
        $dn1Id = (int) $dn['id'];

        $dn2Stmt = $pdo->prepare('SELECT id, ten_don_vi_bao_phi, ma_so_dn_bao_phi, dia_chi_dkkd_don_vi_bao_phi, email_dvbp FROM tbldn2 WHERE id1 = :id ORDER BY id ASC');
        $dn2Stmt->execute([':id' => $dn1Id]);
        $billingUnits = $dn2Stmt->fetchAll();

        $dn2Ids = array_map(static fn (array $r): int => (int) $r['id'], $billingUnits);
        $contacts = [];
        if (!empty($dn2Ids)) {
            $in = implode(',', array_fill(0, count($dn2Ids), '?'));
            $dn3Stmt = $pdo->prepare("SELECT id, id2, nguoi_lien_he, so_dien_thoai, email_nlh, cccd FROM tbldn3 WHERE id2 IN ({$in}) ORDER BY id ASC");
            $dn3Stmt->execute($dn2Ids);
            $contacts = $dn3Stmt->fetchAll();
        }

        $products = $pdo->query("SELECT id, ten_san_pham_vn, ten_san_pham_en, ma_s, qcvn FROM tbltensp WHERE duyet = 'Đã duyệt' ORDER BY ten_san_pham_vn ASC LIMIT 600")->fetchAll();
        $qcvns = $pdo->query('SELECT DISTINCT qcvn FROM tblqcvn ORDER BY qcvn ASC')->fetchAll(PDO::FETCH_COLUMN);
        $manufacturers = $pdo->query("SELECT id, hang_san_xuat_vn, hang_san_xuat_en FROM tblhsx1 WHERE duyet = 'Đã duyệt' ORDER BY hang_san_xuat_vn ASC LIMIT 600")->fetchAll();
        $labs = $pdo->query("SELECT id, ten_don_vi_do_kiem_vn, ten_don_vi_do_kiem_en FROM tbldvdk WHERE duyet = 'Đã duyệt' ORDER BY ten_don_vi_do_kiem_vn ASC LIMIT 300")->fetchAll();
        $cfg = AttachmentStorageService::loadConfig($pdo);

        Response::ok([
            'enterprise' => $dn,
            'billing_units' => $billingUnits,
            'contacts' => $contacts,
            'catalogs' => [
                'products' => $products,
                'qcvns' => array_values(array_filter(array_map('strval', $qcvns))),
                'manufacturers' => $manufacturers,
                'labs' => $labs,
                'hsgom_options' => DocxTemplateService::HSGOM_OPTIONS,
            ],
            'upload_rules' => [
                'allowed_extensions' => AttachmentStorageService::ALLOWED_EXTENSIONS,
                'max_total_bytes' => $cfg['max_total_bytes'],
            ],
        ]);
    }

    public function index(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $pdo = Database::pdo();
        $dn1Id = (int) $dn['id'];
        $statusFilter = trim((string) $request->input('trang_thai', ''));

        $where = ['d.dn1_id = :dn1_id', 'd.is_online_submission = 1'];
        $params = [':dn1_id' => $dn1Id];
        if ($statusFilter !== '') {
            $where[] = 'EXISTS (SELECT 1 FROM cnhq_products p WHERE p.dossier_id = d.id AND p.trang_thai = :st)';
            $params[':st'] = $statusFilter;
        }

        $sql = 'SELECT d.id, d.so_ho_so, d.ma_i, d.ngay_dang_ky, d.ngay_tiep_nhan,
                       d.loaihinh_dn_cnhq, d.hinhthuc_combo, d.online_return_reason,
                       d.online_submitted_at, d.online_returned_at, d.online_resubmitted_at,
                       d.created_at,
                       (SELECT COUNT(*) FROM cnhq_products p WHERE p.dossier_id = d.id) AS product_count,
                       (SELECT GROUP_CONCAT(DISTINCT p.trang_thai SEPARATOR " | ") FROM cnhq_products p WHERE p.dossier_id = d.id) AS trang_thai_summary,
                       (SELECT GROUP_CONCAT(p.ky_hieu ORDER BY p.stt SEPARATOR "; ") FROM cnhq_products p WHERE p.dossier_id = d.id) AS ky_hieu_summary,
                       (SELECT GROUP_CONCAT(DISTINCT p.ten_san_pham_vn SEPARATOR "; ") FROM cnhq_products p WHERE p.dossier_id = d.id) AS ten_sp_summary,
                       (SELECT COUNT(*) FROM cnhq_dossier_attachments a WHERE a.dossier_id = d.id) AS attachment_count,
                       (SELECT COALESCE(SUM(a.file_size), 0) FROM cnhq_dossier_attachments a WHERE a.dossier_id = d.id) AS attachment_bytes
                FROM cnhq_dossiers d
                WHERE ' . implode(' AND ', $where) . '
                ORDER BY d.id DESC
                LIMIT 200';
        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $items = $stmt->fetchAll();

        foreach ($items as &$it) {
            $it['id'] = (int) $it['id'];
            $it['product_count'] = (int) $it['product_count'];
            $it['attachment_count'] = (int) $it['attachment_count'];
            $it['attachment_bytes'] = (int) $it['attachment_bytes'];
        }
        unset($it);

        Response::ok(['items' => $items]);
    }

    public function show(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findOwnedDossier($pdo, $id, (int) $dn['id']);

        $evStmt = $pdo->prepare('SELECT dia_chi_danh_gia FROM cnhq_evaluations WHERE dossier_id = :did ORDER BY id ASC LIMIT 1');
        $evStmt->execute([':did' => $id]);
        $dossier['dia_chi_danh_gia'] = (string) ($evStmt->fetchColumn() ?: '');

        $pStmt = $pdo->prepare('SELECT * FROM cnhq_products WHERE dossier_id = :did ORDER BY stt ASC, id ASC');
        $pStmt->execute([':did' => $id]);
        $products = $pStmt->fetchAll();

        $pids = array_map(static fn (array $r): int => (int) $r['id'], $products);
        $qcvnByProd = [];
        $facByProd = [];
        $testByProd = [];
        $pt7ByProd = [];
        $pt7DocsByLot = [];

        if (!empty($pids)) {
            $in = implode(',', array_fill(0, count($pids), '?'));
            $sQ = $pdo->prepare("SELECT * FROM cnhq_product_qcvns WHERE product_id IN ({$in}) ORDER BY sort_order ASC, id ASC");
            $sQ->execute($pids);
            foreach ($sQ->fetchAll() as $r) {
                $qcvnByProd[(int) $r['product_id']][] = $r;
            }

            $sF = $pdo->prepare("SELECT * FROM cnhq_product_factories WHERE product_id IN ({$in}) ORDER BY sort_order ASC, id ASC");
            $sF->execute($pids);
            foreach ($sF->fetchAll() as $r) {
                $facByProd[(int) $r['product_id']][] = $r;
            }

            $sT = $pdo->prepare("SELECT * FROM cnhq_product_test_reports WHERE product_id IN ({$in}) ORDER BY sort_order ASC, id ASC");
            $sT->execute($pids);
            foreach ($sT->fetchAll() as $r) {
                $testByProd[(int) $r['product_id']][] = $r;
            }

            $sL = $pdo->prepare("SELECT * FROM cnhq_product_pt7_lots WHERE product_id IN ({$in})");
            $sL->execute($pids);
            $lotIds = [];
            foreach ($sL->fetchAll() as $r) {
                $pt7ByProd[(int) $r['product_id']] = $r;
                $lotIds[] = (int) $r['id'];
            }
            if (!empty($lotIds)) {
                $inLot = implode(',', array_fill(0, count($lotIds), '?'));
                $sD = $pdo->prepare("SELECT * FROM cnhq_product_pt7_docs WHERE pt7_lot_id IN ({$inLot}) ORDER BY doc_type ASC, sort_order ASC, id ASC");
                $sD->execute($lotIds);
                foreach ($sD->fetchAll() as $r) {
                    $pt7DocsByLot[(int) $r['pt7_lot_id']][] = $r;
                }
            }
        }

        foreach ($products as &$p) {
            $pid = (int) $p['id'];
            $p['id'] = $pid;
            $p['qcvn_list'] = array_map(static fn (array $q): string => (string) $q['qcvn_code'], $qcvnByProd[$pid] ?? []);
            $p['factories'] = $facByProd[$pid] ?? [];
            $p['test_reports'] = $testByProd[$pid] ?? [];
            $lot = $pt7ByProd[$pid] ?? null;
            if ($lot !== null) {
                $lot['docs'] = $pt7DocsByLot[(int) $lot['id']] ?? [];
            }
            $p['pt7_lot'] = $lot;
        }
        unset($p);

        $attStmt = $pdo->prepare(
            'SELECT id, original_name, file_ext, mime_type, file_size, storage_driver, uploaded_by_type, doc_category, created_at
             FROM cnhq_dossier_attachments
             WHERE dossier_id = :did
             ORDER BY id ASC'
        );
        $attStmt->execute([':did' => $id]);
        $attachments = $attStmt->fetchAll();
        $totalBytes = 0;
        foreach ($attachments as &$att) {
            $att['id'] = (int) $att['id'];
            $att['file_size'] = (int) $att['file_size'];
            $totalBytes += $att['file_size'];
        }
        unset($att);

        $histStmt = $pdo->prepare(
            'SELECT id, from_status, to_status, action, reason, actor_name, created_at
             FROM cnhq_status_history
             WHERE dossier_id = :did
             ORDER BY id DESC
             LIMIT 50'
        );
        $histStmt->execute([':did' => $id]);

        $cfg = AttachmentStorageService::loadConfig($pdo);

        Response::ok([
            'dossier' => $dossier,
            'products' => $products,
            'attachments' => $attachments,
            'attachments_total_bytes' => $totalBytes,
            'max_total_bytes' => $cfg['max_total_bytes'],
            'history' => $histStmt->fetchAll(),
        ]);
    }

    /**
     * Tải file Excel mẫu (khớp 43 cột của input.xlsx) đã điền sẵn thông tin đã duyệt từ tbldn1.
     */
    public function inputTemplate(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $sampleRow = [
            $dn['don_vi_de_nghi_cnhq_vn'],
            $dn['don_vi_de_nghi_cnhq_en'],
            $dn['ma_so_dn'],
            $dn['dia_chi_dang_ky_kinh_doanh'],
            '',
            $dn['email_nhan_hoa_don'],
            $dn['don_vi_de_nghi_cnhq_vn'],
            $dn['ma_so_dn'],
            $dn['dia_chi_dang_ky_kinh_doanh'],
            '',
            '',
            'Nộp HS trực tuyến',
            'THIẾT BỊ NHẬN DẠNG VÔ TUYẾN ĐIỆN (RFID)',
            'Radio frequency identification equipment (RFID)',
            'MODEL-A1',
            '',
            '8517.62.59',
            'Hãng sản xuất mẫu',
            'Sample Manufacturer',
            'Nhà máy mẫu',
            'Địa chỉ nhà máy mẫu',
            '3',
            'ISO-2025-001',
            '2025-01-15',
            '2028-01-14',
            'Tổ chức cấp ISO',
            '',
            '',
            '',
            '',
            '',
            '',
            'Nhập khẩu',
            'Nhà NK lấy mẫu từ lô hàng nhập khẩu',
            'KQ-2026-001',
            date('Y-m-d'),
            'Đơn vị đo kiểm',
            'Testing Lab',
            'SN-0001',
            'QCVN 55:2023/BTTTT',
            'ISO 9001:2015',
            'Văn bản đề nghị chứng nhận hợp quy,Giấy tờ về tư cách pháp nhân,Tài liệu kỹ thuật,Kết quả đo kiểm,Chứng chỉ hệ thống quản lý chất lượng',
            'Không Combo',
        ];

        $binary = XlsxService::buildXlsx(self::INPUT_XLSX_HEADERS, [$sampleRow], 'Data');
        Response::download($binary, 'input.xlsx', 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet');
    }

    /**
     * Đọc file input.xlsx do khách hàng tải lên và điền sẵn vào form nộp hồ sơ online.
     */
    public function parseInputXlsx(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $this->assertPasswordChanged($dn);

        $file = $_FILES['file'] ?? null;
        if (!is_array($file) || ($file['error'] ?? UPLOAD_ERR_NO_FILE) !== UPLOAD_ERR_OK) {
            Response::error('UPLOAD_ERROR', 'Vui lòng chọn file input.xlsx hợp lệ.', 422);
        }
        $tmpPath = (string) ($file['tmp_name'] ?? '');
        $origName = (string) ($file['name'] ?? 'input.xlsx');
        if (strtolower(pathinfo($origName, PATHINFO_EXTENSION)) !== 'xlsx') {
            Response::error('VALIDATION_ERROR', 'Vui lòng tải lên đúng file Excel định dạng .xlsx theo mẫu input.xlsx.', 422);
        }

        try {
            $parsed = XlsxService::parseXlsx($tmpPath);
        } catch (\Throwable $e) {
            Response::error('EXCEL_PARSE_ERROR', $e->getMessage(), 422);
        }

        $rows = $parsed['rows'] ?? [];
        if (empty($rows)) {
            Response::error('EMPTY_FILE', 'File input.xlsx không có dòng dữ liệu nào bên dưới dòng tiêu đề.', 422);
        }
        if (count($rows) > 200) {
            Response::error('VALIDATION_ERROR', 'Mỗi hồ sơ online hỗ trợ tối đa 200 dòng sản phẩm.', 422);
        }

        $pdo = Database::pdo();
        $spMap = [];
        foreach ($pdo->query("SELECT id, ten_san_pham_vn, ten_san_pham_en, ma_s, qcvn FROM tbltensp WHERE duyet = 'Đã duyệt'") as $r) {
            $spMap[mb_strtolower(trim((string) $r['ten_san_pham_vn']), 'UTF-8')] = $r;
        }

        $r0 = $rows[0];
        $general = [
            'hinh_thuc_nop_hs' => trim((string) ($r0['hinh_thuc_nop_hs'] ?? '')) ?: 'Nộp HS trực tuyến',
            'hinhthuc_combo' => trim((string) ($r0['hinhthuc'] ?? ($r0['hinhthuc_combo'] ?? ''))) ?: 'Không Combo',
            'hsgom' => trim((string) ($r0['hsgom'] ?? '')),
            'dia_chi_danh_gia' => trim((string) ($r0['dia_chi_danh_gia'] ?? '')),
            'ten_don_vi_bao_phi' => trim((string) ($r0['ten_don_vi_bao_phi'] ?? '')) ?: $dn['don_vi_de_nghi_cnhq_vn'],
            'ma_so_dn_bao_phi' => trim((string) ($r0['ma_so_dn_bao_phi'] ?? '')) ?: $dn['ma_so_dn'],
            'dia_chi_dkkd_don_vi_bao_phi' => trim((string) ($r0['dia_chi_dkkd_don_vi_bao_phi'] ?? '')) ?: $dn['dia_chi_dang_ky_kinh_doanh'],
            'email_dvbp' => trim((string) ($r0['email_dvbp'] ?? '')) ?: $dn['email_nhan_hoa_don'],
            'nguoi_lien_he' => trim((string) ($r0['nguoi_lien_he'] ?? '')),
            'so_dien_thoai' => trim((string) ($r0['so_dien_thoai'] ?? '')),
        ];

        $products = [];
        foreach ($rows as $idx => $raw) {
            $spVn = trim((string) ($raw['ten_san_pham_vn'] ?? ''));
            $spMatch = $spVn !== '' ? ($spMap[mb_strtolower($spVn, 'UTF-8')] ?? null) : null;
            $qcvnList = CertificateCodeService::splitQcvn((string) ($raw['quy_chuan_ky_thuat'] ?? ($spMatch['qcvn'] ?? '')));

            $ptRaw = trim((string) ($raw['phuong_thuc_chung_nhan'] ?? '3'));
            $pt = trim(preg_replace('/^(?:pt|phương\s*thức)\s*/iu', '', $ptRaw) ?? $ptRaw);
            if (!in_array($pt, ['3', '7', '1', '5'], true)) {
                $pt = '3';
            }

            $maHs = trim((string) ($raw['ma_hs'] ?? ''));
            if (preg_match('/^\d{8}$/', $maHs) === 1) {
                $maHs = substr($maHs, 0, 4) . '.' . substr($maHs, 4, 2) . '.' . substr($maHs, 6, 2);
            }

            $products[] = [
                'stt' => $idx + 1,
                'ten_san_pham_vn' => $spVn,
                'ten_san_pham_en' => trim((string) ($raw['ten_san_pham_en'] ?? ($spMatch['ten_san_pham_en'] ?? ''))),
                'ky_hieu' => trim((string) ($raw['ky_hieu'] ?? '')),
                'nhanhieu' => trim((string) ($raw['nhanhieu'] ?? '')),
                'thong_tin_bo_sung' => trim((string) ($raw['thong_tin_bo_sung'] ?? '')),
                'ma_hs' => $maHs,
                'hang_san_xuat_vn' => trim((string) ($raw['hang_san_xuat_vn'] ?? '')),
                'hang_san_xuat_en' => trim((string) ($raw['hang_san_xuat_en'] ?? '')),
                'phuong_thuc_chung_nhan' => $pt,
                'nguon_goc_nhap_khau_sxtn' => trim((string) ($raw['nguon_goc_nhap_khau_sxtn'] ?? '')) ?: 'Nhập khẩu',
                'qcvn_list' => $qcvnList,
                'factories' => $this->parseFactoriesFromRow($raw),
                'test_reports' => $this->parseTestReportsFromRow($raw),
                'pt7_lot' => $pt === '7' ? [
                    'so_dang_ky_ktcl_pt7' => trim((string) ($raw['so_dang_ky_ktcl_pt7'] ?? '')),
                    'ngay_xac_nhan_dang_ky_ktcl_pt7' => $this->normalizeDate($raw['ngay_xac_nhan_dang_ky_ktcl_pt7'] ?? ''),
                    'so_luong_sp_cua_lo_hang_pt7' => is_numeric($raw['so_luong_sp_cua_lo_hang_pt7'] ?? null) ? (int) $raw['so_luong_sp_cua_lo_hang_pt7'] : null,
                    'ghi_chu_thong_tin_lo_hang_pt7' => trim((string) ($raw['ghi_chu_thong_tin_lo_hang_pt7'] ?? '')),
                    'docs' => $this->parsePt7DocsFromRow($raw),
                ] : null,
            ];
        }

        Response::ok([
            'filename' => $origName,
            'general' => $general,
            'products' => $products,
        ]);
    }

    public function store(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $this->assertPasswordChanged($dn);

        $maI = strtoupper(trim((string) $request->input('ma_i', '')));
        if (!in_array($maI, ['A', 'B', 'C'], true)) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn 1 trong 3 miền tiếp nhận (Miền Bắc, Miền Nam hoặc Miền Trung).', 422);
        }

        $productsInput = (array) $request->input('products', []);
        if (empty($productsInput) || count($productsInput) > 200) {
            Response::error('VALIDATION_ERROR', 'Hồ sơ phải có từ 1 đến 200 sản phẩm.', 422);
        }

        $validatedProducts = $this->validateProductsPayload($productsInput);
        $pdo = Database::pdo();
        $dn1Id = (int) $dn['id'];
        $mien = match ($maI) {
            'B' => 'MN',
            'C' => 'MT',
            default => 'MB',
        };

        $created = Database::transaction(function (PDO $db) use ($request, $dn, $dn1Id, $maI, $mien, $validatedProducts): array {
            $tempNo = 'ONL-' . date('Ymd') . '-' . strtoupper(substr(bin2hex(random_bytes(3)), 0, 6));
            $hsgom = $this->normalizeHsgom($request->input('hsgom'));
            $hinhthucCombo = trim((string) $request->input('hinhthuc_combo', 'Không Combo'));
            if (!in_array($hinhthucCombo, ['Không Combo', 'Combo 1 phần', 'Combo toàn phần'], true)) {
                $hinhthucCombo = 'Không Combo';
            }

            $insD = $db->prepare(
                'INSERT INTO cnhq_dossiers (
                    so_ho_so, ma_i, ngay_dang_ky, hinh_thuc_nop_hs, loaihinh_dn_cnhq,
                    hsgom, tra_kq_tai, hinh_thuc_tra, hinhthuc_combo, ghichu,
                    is_online_submission, online_submitted_at,
                    dn1_id, don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn, quymo,
                    dia_chi_dang_ky_kinh_doanh, dia_chi_en, email_nhan_hoa_don,
                    dn2_id, ten_don_vi_bao_phi, ma_so_dn_bao_phi, dia_chi_dkkd_don_vi_bao_phi, email_dvbp,
                    dn3_id, nguoi_lien_he, so_dien_thoai, email_nlh, cccd
                 ) VALUES (
                    :shs, :ma_i, CURDATE(), :ht_nop, :lh_dn,
                    :hsgom, :tra_tai, :ht_tra, :combo, :ghichu,
                    1, NOW(),
                    :dn1_id, :dn_vn, :dn_en, :mst, :quymo,
                    :dc_vn, :dc_en, :email_hd,
                    :dn2_id, :dvbp, :mst_bp, :dc_bp, :email_bp,
                    :dn3_id, :nlh, :sdt, :email_nlh, :cccd
                 )'
            );
            $insD->execute([
                ':shs' => $tempNo,
                ':ma_i' => $maI,
                ':ht_nop' => trim((string) $request->input('hinh_thuc_nop_hs', 'Nộp HS trực tuyến')) ?: 'Nộp HS trực tuyến',
                ':lh_dn' => trim((string) $request->input('loaihinh_dn_cnhq', 'Chứng nhận mới')) ?: 'Chứng nhận mới',
                ':hsgom' => $hsgom,
                ':tra_tai' => trim((string) $request->input('tra_kq_tai', "Trả KQ tại {$mien}")) ?: "Trả KQ tại {$mien}",
                ':ht_tra' => trim((string) $request->input('hinh_thuc_tra', 'Trả trực tiếp')) ?: 'Trả trực tiếp',
                ':combo' => $hinhthucCombo,
                ':ghichu' => $this->nullIfEmpty($request->input('ghichu')),
                ':dn1_id' => $dn1Id,
                // Luôn lấy thông tin doanh nghiệp đã phê duyệt từ tbldn1
                ':dn_vn' => $dn['don_vi_de_nghi_cnhq_vn'],
                ':dn_en' => $this->nullIfEmpty($dn['don_vi_de_nghi_cnhq_en']),
                ':mst' => $this->nullIfEmpty($dn['ma_so_dn']),
                ':quymo' => $this->nullIfEmpty($dn['quymo']),
                ':dc_vn' => $this->nullIfEmpty($dn['dia_chi_dang_ky_kinh_doanh']),
                ':dc_en' => $this->nullIfEmpty($dn['dia_chi_en']),
                ':email_hd' => $this->nullIfEmpty($dn['email_nhan_hoa_don']),
                ':dn2_id' => $this->nullableInt($request->input('dn2_id')),
                ':dvbp' => $this->nullIfEmpty($request->input('ten_don_vi_bao_phi')) ?? $dn['don_vi_de_nghi_cnhq_vn'],
                ':mst_bp' => $this->nullIfEmpty($request->input('ma_so_dn_bao_phi')) ?? $this->nullIfEmpty($dn['ma_so_dn']),
                ':dc_bp' => $this->nullIfEmpty($request->input('dia_chi_dkkd_don_vi_bao_phi')) ?? $this->nullIfEmpty($dn['dia_chi_dang_ky_kinh_doanh']),
                ':email_bp' => $this->nullIfEmpty($request->input('email_dvbp')) ?? $this->nullIfEmpty($dn['email_nhan_hoa_don']),
                ':dn3_id' => $this->nullableInt($request->input('dn3_id')),
                ':nlh' => $this->nullIfEmpty($request->input('nguoi_lien_he')),
                ':sdt' => $this->nullIfEmpty($request->input('so_dien_thoai')),
                ':email_nlh' => $this->nullIfEmpty($request->input('email_nlh')),
                ':cccd' => $this->nullIfEmpty($request->input('cccd')),
            ]);
            $dossierId = (int) $db->lastInsertId();

            $dcDg = $this->nullIfEmpty($request->input('dia_chi_danh_gia'));
            if ($dcDg !== null) {
                $db->prepare('INSERT INTO cnhq_evaluations (dossier_id, dia_chi_danh_gia) VALUES (:did, :dc)')
                    ->execute([':did' => $dossierId, ':dc' => $dcDg]);
            }

            $this->replaceAllProducts($db, $dossierId, $dn['don_vi_de_nghi_cnhq_vn'], $hinhthucCombo, $validatedProducts, 'KH đăng ký mới');

            $actorLabel = (string) ($dn['portal_username'] ?: $dn['don_vi_de_nghi_cnhq_vn']);
            $db->prepare(
                'INSERT INTO cnhq_status_history (dossier_id, from_status, to_status, action, actor_id, actor_name, reason)
                 VALUES (:did, NULL, :to, :act, NULL, :aname, :reason)'
            )->execute([
                ':did' => $dossierId,
                ':to' => 'KH đăng ký mới',
                ':act' => 'PORTAL_SUBMIT',
                ':aname' => mb_substr($actorLabel, 0, 115, 'UTF-8'),
                ':reason' => sprintf('Khách hàng nộp hồ sơ trực tuyến (%d sản phẩm) về miền %s', count($validatedProducts), $mien),
            ]);

            $this->notifyRegionalReceivers(
                $db,
                $maI,
                'ONLINE_DOSSIER_SUBMITTED',
                "Hồ sơ Online mới ({$mien}): {$tempNo}",
                "{$dn['don_vi_de_nghi_cnhq_vn']} vừa nộp hồ sơ trực tuyến ({$tempNo}, " . count($validatedProducts) . " sản phẩm). Vui lòng kiểm tra để tiếp nhận hoặc yêu cầu bổ sung.",
                $dossierId,
                $tempNo,
                $actorLabel
            );

            AuditLogService::record($request, sprintf('KH nộp hồ sơ Online %s (%d SP) tại miền %s', $tempNo, count($validatedProducts), $mien), 'cnhq_dossiers', $db);

            return ['id' => $dossierId, 'so_ho_so' => $tempNo];
        });

        Response::ok($created + ['message' => 'Đã tạo hồ sơ trực tuyến. Vui lòng tải lên đầy đủ tài liệu đính kèm (nếu có).'], null, 201);
    }

    public function update(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $this->assertPasswordChanged($dn);
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findOwnedDossier($pdo, $id, (int) $dn['id']);
        $currentStatus = $this->getDossierOnlineStatus($pdo, $id);
        if (!in_array($currentStatus, ['KH đăng ký mới', 'Chờ bổ sung hồ sơ'], true)) {
            Response::error('CONFLICT_STATE', "Hồ sơ đang ở trạng thái '{$currentStatus}', không thể chỉnh sửa trực tuyến.", 409);
        }

        $maI = strtoupper(trim((string) $request->input('ma_i', $dossier['ma_i'])));
        if (!in_array($maI, ['A', 'B', 'C'], true)) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn 1 trong 3 miền tiếp nhận (A, B, C).', 422);
        }

        $productsInput = (array) $request->input('products', []);
        if (empty($productsInput) || count($productsInput) > 200) {
            Response::error('VALIDATION_ERROR', 'Hồ sơ phải có từ 1 đến 200 sản phẩm.', 422);
        }
        $validatedProducts = $this->validateProductsPayload($productsInput);
        $resubmit = filter_var($request->input('resubmit', false), FILTER_VALIDATE_BOOLEAN);
        $targetStatus = ($resubmit || $currentStatus === 'Chờ bổ sung hồ sơ') ? 'KH đăng ký mới' : $currentStatus;

        $mien = match ($maI) {
            'B' => 'MN',
            'C' => 'MT',
            default => 'MB',
        };

        Database::transaction(function (PDO $db) use ($request, $dn, $dossier, $id, $maI, $mien, $validatedProducts, $currentStatus, $targetStatus, $resubmit): void {
            $hsgom = $this->normalizeHsgom($request->input('hsgom'));
            $hinhthucCombo = trim((string) $request->input('hinhthuc_combo', $dossier['hinhthuc_combo'] ?? 'Không Combo'));
            if (!in_array($hinhthucCombo, ['Không Combo', 'Combo 1 phần', 'Combo toàn phần'], true)) {
                $hinhthucCombo = 'Không Combo';
            }

            $db->prepare(
                'UPDATE cnhq_dossiers
                 SET ma_i = :ma_i,
                     hinh_thuc_nop_hs = :ht_nop,
                     loaihinh_dn_cnhq = :lh_dn,
                     hsgom = :hsgom,
                     tra_kq_tai = :tra_tai,
                     hinh_thuc_tra = :ht_tra,
                     hinhthuc_combo = :combo,
                     ghichu = :ghichu,
                     dn1_id = :dn1_id,
                     don_vi_de_nghi_cnhq_vn = :dn_vn,
                     don_vi_de_nghi_cnhq_en = :dn_en,
                     ma_so_dn = :mst,
                     quymo = :quymo,
                     dia_chi_dang_ky_kinh_doanh = :dc_vn,
                     dia_chi_en = :dc_en,
                     email_nhan_hoa_don = :email_hd,
                     dn2_id = :dn2_id,
                     ten_don_vi_bao_phi = :dvbp,
                     ma_so_dn_bao_phi = :mst_bp,
                     dia_chi_dkkd_don_vi_bao_phi = :dc_bp,
                     email_dvbp = :email_bp,
                     dn3_id = :dn3_id,
                     nguoi_lien_he = :nlh,
                     so_dien_thoai = :sdt,
                     email_nlh = :email_nlh,
                     cccd = :cccd,
                     online_resubmitted_at = CASE WHEN :is_resub = 1 THEN NOW() ELSE online_resubmitted_at END
                 WHERE id = :id'
            )->execute([
                ':ma_i' => $maI,
                ':ht_nop' => trim((string) $request->input('hinh_thuc_nop_hs', 'Nộp HS trực tuyến')) ?: 'Nộp HS trực tuyến',
                ':lh_dn' => trim((string) $request->input('loaihinh_dn_cnhq', 'Chứng nhận mới')) ?: 'Chứng nhận mới',
                ':hsgom' => $hsgom,
                ':tra_tai' => trim((string) $request->input('tra_kq_tai', "Trả KQ tại {$mien}")) ?: "Trả KQ tại {$mien}",
                ':ht_tra' => trim((string) $request->input('hinh_thuc_tra', 'Trả trực tiếp')) ?: 'Trả trực tiếp',
                ':combo' => $hinhthucCombo,
                ':ghichu' => $this->nullIfEmpty($request->input('ghichu')),
                ':dn1_id' => (int) $dn['id'],
                ':dn_vn' => $dn['don_vi_de_nghi_cnhq_vn'],
                ':dn_en' => $this->nullIfEmpty($dn['don_vi_de_nghi_cnhq_en']),
                ':mst' => $this->nullIfEmpty($dn['ma_so_dn']),
                ':quymo' => $this->nullIfEmpty($dn['quymo']),
                ':dc_vn' => $this->nullIfEmpty($dn['dia_chi_dang_ky_kinh_doanh']),
                ':dc_en' => $this->nullIfEmpty($dn['dia_chi_en']),
                ':email_hd' => $this->nullIfEmpty($dn['email_nhan_hoa_don']),
                ':dn2_id' => $this->nullableInt($request->input('dn2_id')),
                ':dvbp' => $this->nullIfEmpty($request->input('ten_don_vi_bao_phi')) ?? $dn['don_vi_de_nghi_cnhq_vn'],
                ':mst_bp' => $this->nullIfEmpty($request->input('ma_so_dn_bao_phi')) ?? $this->nullIfEmpty($dn['ma_so_dn']),
                ':dc_bp' => $this->nullIfEmpty($request->input('dia_chi_dkkd_don_vi_bao_phi')) ?? $this->nullIfEmpty($dn['dia_chi_dang_ky_kinh_doanh']),
                ':email_bp' => $this->nullIfEmpty($request->input('email_dvbp')) ?? $this->nullIfEmpty($dn['email_nhan_hoa_don']),
                ':dn3_id' => $this->nullableInt($request->input('dn3_id')),
                ':nlh' => $this->nullIfEmpty($request->input('nguoi_lien_he')),
                ':sdt' => $this->nullIfEmpty($request->input('so_dien_thoai')),
                ':email_nlh' => $this->nullIfEmpty($request->input('email_nlh')),
                ':cccd' => $this->nullIfEmpty($request->input('cccd')),
                ':is_resub' => ($resubmit || $currentStatus === 'Chờ bổ sung hồ sơ') ? 1 : 0,
                ':id' => $id,
            ]);

            $dcDg = $this->nullIfEmpty($request->input('dia_chi_danh_gia'));
            $db->prepare('DELETE FROM cnhq_evaluations WHERE dossier_id = :did')->execute([':did' => $id]);
            if ($dcDg !== null) {
                $db->prepare('INSERT INTO cnhq_evaluations (dossier_id, dia_chi_danh_gia) VALUES (:did, :dc)')
                    ->execute([':did' => $id, ':dc' => $dcDg]);
            }

            $db->prepare('DELETE FROM cnhq_products WHERE dossier_id = :did')->execute([':did' => $id]);
            $this->replaceAllProducts($db, $id, $dn['don_vi_de_nghi_cnhq_vn'], $hinhthucCombo, $validatedProducts, $targetStatus);

            $actorLabel = (string) ($dn['portal_username'] ?: $dn['don_vi_de_nghi_cnhq_vn']);
            $note = ($currentStatus === 'Chờ bổ sung hồ sơ' || $resubmit)
                ? 'Khách hàng đã bổ sung & gửi lại hồ sơ kiểm tra'
                : 'Khách hàng cập nhật thông tin hồ sơ online';
            $db->prepare(
                'INSERT INTO cnhq_status_history (dossier_id, from_status, to_status, action, actor_id, actor_name, reason)
                 VALUES (:did, :from, :to, :act, NULL, :aname, :reason)'
            )->execute([
                ':did' => $id,
                ':from' => $currentStatus,
                ':to' => $targetStatus,
                ':act' => $currentStatus === 'Chờ bổ sung hồ sơ' ? 'PORTAL_RESUBMIT' : 'PORTAL_UPDATE',
                ':aname' => mb_substr($actorLabel, 0, 115, 'UTF-8'),
                ':reason' => $note,
            ]);

            if ($currentStatus === 'Chờ bổ sung hồ sơ' || $resubmit) {
                $this->notifyRegionalReceivers(
                    $db,
                    $maI,
                    'ONLINE_DOSSIER_RESUBMITTED',
                    "KH đã bổ sung hồ sơ ({$mien}): {$dossier['so_ho_so']}",
                    "{$dn['don_vi_de_nghi_cnhq_vn']} đã hoàn thiện bổ sung và gửi lại hồ sơ {$dossier['so_ho_so']}.",
                    $id,
                    (string) $dossier['so_ho_so'],
                    $actorLabel
                );
            }

            AuditLogService::record($request, sprintf('KH cập nhật hồ sơ Online %s -> %s', (string) $dossier['so_ho_so'], $targetStatus), 'cnhq_dossiers', $db);
        });

        Response::ok([
            'trang_thai' => $targetStatus,
            'message' => ($currentStatus === 'Chờ bổ sung hồ sơ' || $resubmit)
                ? 'Đã gửi lại hồ sơ bổ sung tới bộ phận Tiếp nhận.'
                : 'Đã lưu cập nhật hồ sơ trực tuyến.',
        ]);
    }

    public function uploadAttachments(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $this->assertPasswordChanged($dn);
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $this->findOwnedDossier($pdo, $id, (int) $dn['id']);
        $status = $this->getDossierOnlineStatus($pdo, $id);
        if (!in_array($status, ['KH đăng ký mới', 'Chờ bổ sung hồ sơ'], true)) {
            Response::error('CONFLICT_STATE', 'Hồ sơ đã qua bước kiểm tra tiếp nhận, không thể tải thêm tệp.', 409);
        }

        $files = $this->normalizeUploadedFiles();
        if (empty($files)) {
            Response::error('UPLOAD_ERROR', 'Vui lòng chọn ít nhất 1 tệp (.jpg, .png, .pdf, .docx, .xlsx) để tải lên.', 422);
        }

        $docCat = trim((string) $request->input('doc_category', 'HoSoKemTheo')) ?: 'HoSoKemTheo';
        $saved = [];
        try {
            foreach ($files as $f) {
                $saved[] = AttachmentStorageService::storeUploadedFile(
                    $pdo,
                    $id,
                    $f['tmp_name'],
                    $f['name'],
                    $f['size'],
                    'PORTAL',
                    (int) $dn['id'],
                    $docCat
                );
            }
        } catch (\Throwable $e) {
            Response::error('ATTACHMENT_ERROR', $e->getMessage(), 422);
        }

        Response::ok([
            'uploaded' => $saved,
            'attachments_total_bytes' => AttachmentStorageService::getDossierTotalBytes($pdo, $id),
            'message' => sprintf('Đã tải lên thành công %d tệp đính kèm.', count($saved)),
        ]);
    }

    public function downloadAttachment(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $dossierId = (int) ($request->params['id'] ?? 0);
        $attId = (int) ($request->params['attId'] ?? 0);
        if ($dossierId <= 0 || $attId <= 0) {
            Response::error('INVALID_ID', 'Tham số tệp không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $this->findOwnedDossier($pdo, $dossierId, (int) $dn['id']);

        $stmt = $pdo->prepare('SELECT * FROM cnhq_dossier_attachments WHERE id = :aid AND dossier_id = :did LIMIT 1');
        $stmt->execute([':aid' => $attId, ':did' => $dossierId]);
        $att = $stmt->fetch();
        if (!$att) {
            Response::error('NOT_FOUND', 'Không tìm thấy tệp đính kèm.', 404);
        }

        try {
            $bytes = AttachmentStorageService::readAttachmentBytes($pdo, $att);
        } catch (\Throwable $e) {
            Response::error('DOWNLOAD_ERROR', $e->getMessage(), 500);
        }

        Response::download($bytes, (string) $att['original_name'], (string) ($att['mime_type'] ?: 'application/octet-stream'));
    }

    public function deleteAttachment(Request $request): void
    {
        $dn = $this->requireEnterprise($request);
        $this->assertPasswordChanged($dn);
        $dossierId = (int) ($request->params['id'] ?? 0);
        $attId = (int) ($request->params['attId'] ?? 0);
        if ($dossierId <= 0 || $attId <= 0) {
            Response::error('INVALID_ID', 'Tham số tệp không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $this->findOwnedDossier($pdo, $dossierId, (int) $dn['id']);
        $status = $this->getDossierOnlineStatus($pdo, $dossierId);
        if (!in_array($status, ['KH đăng ký mới', 'Chờ bổ sung hồ sơ'], true)) {
            Response::error('CONFLICT_STATE', 'Hồ sơ đã được tiếp nhận chính thức, không thể xóa tệp đính kèm.', 409);
        }

        $stmt = $pdo->prepare('SELECT * FROM cnhq_dossier_attachments WHERE id = :aid AND dossier_id = :did LIMIT 1');
        $stmt->execute([':aid' => $attId, ':did' => $dossierId]);
        $att = $stmt->fetch();
        if (!$att) {
            Response::error('NOT_FOUND', 'Không tìm thấy tệp đính kèm.', 404);
        }

        AttachmentStorageService::deleteAttachment($pdo, $att);
        Response::ok([
            'attachments_total_bytes' => AttachmentStorageService::getDossierTotalBytes($pdo, $dossierId),
            'message' => 'Đã xóa tệp đính kèm.',
        ]);
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    /** @return array<string, mixed> */
    private function requireEnterprise(Request $request): array
    {
        if ($request->portalEnterprise === null) {
            Response::error('PORTAL_UNAUTHENTICATED', 'Chưa đăng nhập Cổng Doanh nghiệp.', 401);
        }
        return $request->portalEnterprise;
    }

    /** @param array<string, mixed> $dn */
    private function assertPasswordChanged(array $dn): void
    {
        if (!empty($dn['portal_must_change_password'])) {
            Response::error('PASSWORD_CHANGE_REQUIRED', 'Vui lòng đổi mật khẩu mặc định trước khi nộp hoặc chỉnh sửa hồ sơ.', 403);
        }
    }

    /** @return array<string, mixed> */
    private function findOwnedDossier(PDO $pdo, int $id, int $dn1Id): array
    {
        $stmt = $pdo->prepare('SELECT * FROM cnhq_dossiers WHERE id = :id AND dn1_id = :dn1 AND is_online_submission = 1 LIMIT 1');
        $stmt->execute([':id' => $id, ':dn1' => $dn1Id]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::error('NOT_FOUND', 'Không tìm thấy hồ sơ thuộc tài khoản doanh nghiệp của bạn.', 404);
        }
        return $row;
    }

    private function getDossierOnlineStatus(PDO $pdo, int $dossierId): string
    {
        $stmt = $pdo->prepare('SELECT trang_thai FROM cnhq_products WHERE dossier_id = :did ORDER BY id ASC LIMIT 1');
        $stmt->execute([':did' => $dossierId]);
        return (string) ($stmt->fetchColumn() ?: 'KH đăng ký mới');
    }

    /**
     * @param array<int, mixed> $productsInput
     * @return array<int, array<string, mixed>>
     */
    private function validateProductsPayload(array $productsInput): array
    {
        $out = [];
        foreach ($productsInput as $idx => $item) {
            if (!is_array($item)) {
                continue;
            }
            $rowNo = $idx + 1;
            $spVn = trim((string) ($item['ten_san_pham_vn'] ?? ''));
            $kyHieu = trim((string) ($item['ky_hieu'] ?? ''));
            $pt = trim((string) ($item['phuong_thuc_chung_nhan'] ?? '3'));
            $ng = trim((string) ($item['nguon_goc_nhap_khau_sxtn'] ?? 'Nhập khẩu')) ?: 'Nhập khẩu';
            $maHs = trim((string) ($item['ma_hs'] ?? ''));
            if (preg_match('/^\d{8}$/', $maHs) === 1) {
                $maHs = substr($maHs, 0, 4) . '.' . substr($maHs, 4, 2) . '.' . substr($maHs, 6, 2);
            }

            if ($spVn === '') {
                Response::error('VALIDATION_ERROR', "Sản phẩm #{$rowNo}: Vui lòng nhập Tên sản phẩm (Tiếng Việt).", 422);
            }
            if ($kyHieu === '') {
                Response::error('VALIDATION_ERROR', "Sản phẩm #{$rowNo}: Vui lòng nhập Ký hiệu / Model.", 422);
            }
            if (!in_array($pt, ['3', '7', '1', '5'], true)) {
                Response::error('VALIDATION_ERROR', "Sản phẩm #{$rowNo}: Phương thức chứng nhận không hợp lệ.", 422);
            }
            if ($maHs !== '' && !CertificateCodeService::validateHsCode($maHs)) {
                Response::error('VALIDATION_ERROR', "Sản phẩm #{$rowNo}: Mã HS '{$maHs}' phải đúng định dạng XXXX.XX.XX.", 422);
            }

            $rawQcvn = $item['qcvn_list'] ?? ($item['quy_chuan_ky_thuat'] ?? []);
            $qcvnList = is_array($rawQcvn)
                ? array_values(array_filter(array_map(static fn ($x): string => trim((string) $x), $rawQcvn)))
                : CertificateCodeService::splitQcvn((string) $rawQcvn);

            $out[] = [
                'tensp_id' => $this->nullableInt($item['tensp_id'] ?? null),
                'ten_san_pham_vn' => $spVn,
                'ten_san_pham_en' => $this->nullIfEmpty($item['ten_san_pham_en'] ?? null),
                'ky_hieu' => $kyHieu,
                'nhanhieu' => $this->nullIfEmpty($item['nhanhieu'] ?? null),
                'thong_tin_bo_sung' => $this->nullIfEmpty($item['thong_tin_bo_sung'] ?? null),
                'ma_hs' => $this->nullIfEmpty($maHs),
                'hsx_id' => $this->nullableInt($item['hsx_id'] ?? null),
                'hang_san_xuat_vn' => $this->nullIfEmpty($item['hang_san_xuat_vn'] ?? null),
                'hang_san_xuat_en' => $this->nullIfEmpty($item['hang_san_xuat_en'] ?? null),
                'phuong_thuc_chung_nhan' => $pt,
                'nguon_goc_nhap_khau_sxtn' => $ng,
                'qcvn_list' => $qcvnList,
                'factories' => is_array($item['factories'] ?? null) ? $item['factories'] : [],
                'test_reports' => is_array($item['test_reports'] ?? null) ? $item['test_reports'] : [],
                'pt7_lot' => is_array($item['pt7_lot'] ?? null) ? $item['pt7_lot'] : null,
            ];
        }
        if (empty($out)) {
            Response::error('VALIDATION_ERROR', 'Hồ sơ phải có ít nhất 1 sản phẩm hợp lệ.', 422);
        }
        return $out;
    }

    /** @param array<int, array<string, mixed>> $products */
    private function replaceAllProducts(PDO $db, int $dossierId, string $dnVn, string $hinhthucCombo, array $products, string $status): void
    {
        $today = date('Y-m-d');
        $capTbp = $hinhthucCombo === 'Combo toàn phần' ? 0 : 1;

        $insP = $db->prepare(
            'INSERT INTO cnhq_products (
                dossier_id, stt, tensp_id, ten_san_pham_vn, ten_san_pham_en, ky_hieu, nhanhieu,
                thong_tin_bo_sung, ma_hs, hsx_id, hang_san_xuat_vn, hang_san_xuat_en,
                phuong_thuc_chung_nhan, nguon_goc_nhap_khau_sxtn, ma_loai_hinh_s,
                ma_nhom_san_pham_ppp, ma_nguon_goc_tl, quy_chuan_ky_thuat, ghi_chu_qcvn,
                trang_thai, cap_gcn, cap_tbp
             ) VALUES (
                :did, :stt, :tensp_id, :sp_vn, :sp_en, :kh, :nh,
                :ttbs, :ma_hs, :hsx_id, :hsx_vn, :hsx_en,
                :pt, :ng, :ma_s,
                :ppp, :tl, :qcvn, :gc_qcvn,
                :tt, 1, :cap_tbp
             )'
        );

        foreach ($products as $idx => $p) {
            $stt = $idx + 1;
            $qcvnList = (array) ($p['qcvn_list'] ?? []);
            $ppp = CertificateCodeService::calculatePpp($db, (string) $p['ten_san_pham_vn'], $qcvnList);
            $tl = CertificateCodeService::calculateTl((string) $p['phuong_thuc_chung_nhan'], (string) $p['nguon_goc_nhap_khau_sxtn'], $dnVn, '', false);
            $gcQcvn = CertificateCodeService::buildGhiChuQcvn($db, $qcvnList, $today);

            $insP->execute([
                ':did' => $dossierId,
                ':stt' => $stt,
                ':tensp_id' => $p['tensp_id'],
                ':sp_vn' => $p['ten_san_pham_vn'],
                ':sp_en' => $p['ten_san_pham_en'],
                ':kh' => $p['ky_hieu'],
                ':nh' => $p['nhanhieu'],
                ':ttbs' => $p['thong_tin_bo_sung'],
                ':ma_hs' => $p['ma_hs'],
                ':hsx_id' => $p['hsx_id'],
                ':hsx_vn' => $p['hang_san_xuat_vn'],
                ':hsx_en' => $p['hang_san_xuat_en'],
                ':pt' => $p['phuong_thuc_chung_nhan'],
                ':ng' => $p['nguon_goc_nhap_khau_sxtn'],
                ':ma_s' => 'A',
                ':ppp' => $ppp !== '' ? $ppp : null,
                ':tl' => $tl !== '' ? $tl : null,
                ':qcvn' => !empty($qcvnList) ? implode(', ', $qcvnList) : null,
                ':gc_qcvn' => $gcQcvn !== '' ? $gcQcvn : null,
                ':tt' => $status,
                ':cap_tbp' => $capTbp,
            ]);
            $pid = (int) $db->lastInsertId();

            $tempGcn = CertificateCodeService::generateTempGcn($pid, 'A', $ppp, $tl);
            $db->prepare('INSERT INTO cnhq_certificates (product_id, so_gcn, is_temp_gcn) VALUES (:pid, :gcn, 1)')
                ->execute([':pid' => $pid, ':gcn' => $tempGcn]);

            if (!empty($qcvnList)) {
                $findId = $db->prepare('SELECT id FROM tblqcvn WHERE LOWER(TRIM(qcvn)) = LOWER(:q) LIMIT 1');
                $insQ = $db->prepare('INSERT INTO cnhq_product_qcvns (product_id, qcvn_id, qcvn_code, sort_order) VALUES (:pid, :qid, :code, :ord)');
                $ord = 0;
                foreach ($qcvnList as $qc) {
                    $ord++;
                    $findId->execute([':q' => $qc]);
                    $qid = $findId->fetchColumn();
                    $insQ->execute([':pid' => $pid, ':qid' => $qid ? (int) $qid : null, ':code' => $qc, ':ord' => $ord]);
                }
            }

            if (!empty($p['factories'])) {
                $insF = $db->prepare(
                    'INSERT INTO cnhq_product_factories (
                        product_id, sort_order, nha_may_san_xuat, dia_chi_noi_san_xuat,
                        so_gcn_iso_pt1, ngay_cap_iso_pt1, ngay_het_han_iso_pt1, to_chuc_cap_iso_pt1, loai_chung_chi
                     ) VALUES (:pid, :ord, :nm, :dc, :iso, :nc, :nhh, :tc, :loai)'
                );
                $fOrd = 0;
                foreach ($p['factories'] as $f) {
                    if (!is_array($f)) {
                        continue;
                    }
                    $nm = $this->nullIfEmpty($f['nha_may_san_xuat'] ?? null);
                    $iso = $this->nullIfEmpty($f['so_gcn_iso_pt1'] ?? null);
                    if ($nm === null && $iso === null) {
                        continue;
                    }
                    $fOrd++;
                    $insF->execute([
                        ':pid' => $pid,
                        ':ord' => $fOrd,
                        ':nm' => $nm,
                        ':dc' => $this->nullIfEmpty($f['dia_chi_noi_san_xuat'] ?? null),
                        ':iso' => $iso,
                        ':nc' => $this->normalizeDate($f['ngay_cap_iso_pt1'] ?? ''),
                        ':nhh' => $this->normalizeDate($f['ngay_het_han_iso_pt1'] ?? ''),
                        ':tc' => $this->nullIfEmpty($f['to_chuc_cap_iso_pt1'] ?? null),
                        ':loai' => $this->nullIfEmpty($f['loai_chung_chi'] ?? null),
                    ]);
                }
            }

            if (!empty($p['test_reports'])) {
                $insT = $db->prepare(
                    'INSERT INTO cnhq_product_test_reports (
                        product_id, sort_order, ten_don_vi_do_kiem_vn, ten_don_vi_do_kiem_en,
                        nguon_goc_sp_mau, serial_mau_san_pham_do_kiem, so_ket_qua_do_kiem, ngay_cap_ket_qua_do
                     ) VALUES (:pid, :ord, :vn, :en, :ng, :ser, :so, :ngay)'
                );
                $tOrd = 0;
                foreach ($p['test_reports'] as $t) {
                    if (!is_array($t)) {
                        continue;
                    }
                    $vn = $this->nullIfEmpty($t['ten_don_vi_do_kiem_vn'] ?? null);
                    $so = $this->nullIfEmpty($t['so_ket_qua_do_kiem'] ?? null);
                    if ($vn === null && $so === null) {
                        continue;
                    }
                    $tOrd++;
                    $insT->execute([
                        ':pid' => $pid,
                        ':ord' => $tOrd,
                        ':vn' => $vn,
                        ':en' => $this->nullIfEmpty($t['ten_don_vi_do_kiem_en'] ?? null),
                        ':ng' => $this->nullIfEmpty($t['nguon_goc_sp_mau'] ?? null),
                        ':ser' => $this->nullIfEmpty($t['serial_mau_san_pham_do_kiem'] ?? null),
                        ':so' => $so,
                        ':ngay' => $this->normalizeDate($t['ngay_cap_ket_qua_do'] ?? ''),
                    ]);
                }
            }

            if ($p['phuong_thuc_chung_nhan'] === '7' && is_array($p['pt7_lot'])) {
                $lot = $p['pt7_lot'];
                $db->prepare(
                    'INSERT INTO cnhq_product_pt7_lots (
                        product_id, so_dang_ky_ktcl_pt7, ngay_xac_nhan_dang_ky_ktcl_pt7,
                        so_luong_sp_cua_lo_hang_pt7, ghi_chu_thong_tin_lo_hang_pt7
                     ) VALUES (:pid, :dk, :ngay, :qty, :gc)'
                )->execute([
                    ':pid' => $pid,
                    ':dk' => $this->nullIfEmpty($lot['so_dang_ky_ktcl_pt7'] ?? null),
                    ':ngay' => $this->normalizeDate($lot['ngay_xac_nhan_dang_ky_ktcl_pt7'] ?? ''),
                    ':qty' => $this->nullableInt($lot['so_luong_sp_cua_lo_hang_pt7'] ?? null),
                    ':gc' => $this->nullIfEmpty($lot['ghi_chu_thong_tin_lo_hang_pt7'] ?? null),
                ]);
                $lotId = (int) $db->lastInsertId();
                $docs = is_array($lot['docs'] ?? null) ? $lot['docs'] : [];
                $insDoc = $db->prepare('INSERT INTO cnhq_product_pt7_docs (pt7_lot_id, doc_type, so_chung_tu, ngay_chung_tu, sort_order) VALUES (:lid, :t, :so, :ng, :ord)');
                $dOrd = 0;
                foreach ($docs as $doc) {
                    if (!is_array($doc)) {
                        continue;
                    }
                    $so = $this->nullIfEmpty($doc['so_chung_tu'] ?? null);
                    $ng = $this->normalizeDate($doc['ngay_chung_tu'] ?? '');
                    if ($so === null && $ng === null) {
                        continue;
                    }
                    $dOrd++;
                    $insDoc->execute([
                        ':lid' => $lotId,
                        ':t' => strtoupper((string) ($doc['doc_type'] ?? 'TKHQ')) === 'HOA_DON' ? 'HOA_DON' : 'TKHQ',
                        ':so' => $so,
                        ':ng' => $ng,
                        ':ord' => $dOrd,
                    ]);
                }
            }
        }
    }

    private function notifyRegionalReceivers(
        PDO $db,
        string $maI,
        string $eventType,
        string $title,
        string $message,
        int $dossierId,
        string $soHoSo,
        string $actorName
    ): void {
        try {
            $stmt = $db->prepare(
                "SELECT DISTINCT c.id
                 FROM tblcanbo c
                 LEFT JOIN sys_user_roles ur ON ur.canbo_id = c.id
                 LEFT JOIN sys_role_permissions rp ON rp.role_id = ur.role_id
                 LEFT JOIN sys_permissions p ON p.id = rp.permission_id
                 WHERE c.trangthai = 'Enable'
                   AND (c.quyentn = 1 OR p.code = 'dossier.receive')
                   AND (c.ma_i = :ma_i OR c.level = 0 OR FIND_IN_SET(:ma_i2, REPLACE(REPLACE(COALESCE(c.abc, ''), '''', ''), ' ', '')) > 0)"
            );
            $stmt->execute([':ma_i' => $maI, ':ma_i2' => $maI]);
            $ids = array_map('intval', $stmt->fetchAll(PDO::FETCH_COLUMN));
            if (!empty($ids)) {
                NotificationService::notifyUsers(
                    $db,
                    $ids,
                    $eventType,
                    $title,
                    $message,
                    $dossierId,
                    $soHoSo,
                    "/dossiers/{$dossierId}",
                    'dossier',
                    0,
                    $actorName
                );
            }
        } catch (\Throwable) {
        }
    }

    /** @return array<int, array{tmp_name: string, name: string, size: int}> */
    private function normalizeUploadedFiles(): array
    {
        $out = [];
        foreach (['files', 'file'] as $key) {
            if (empty($_FILES[$key])) {
                continue;
            }
            $f = $_FILES[$key];
            if (is_array($f['name'] ?? null)) {
                $cnt = count($f['name']);
                for ($i = 0; $i < $cnt; $i++) {
                    if ((int) ($f['error'][$i] ?? UPLOAD_ERR_NO_FILE) === UPLOAD_ERR_OK) {
                        $out[] = [
                            'tmp_name' => (string) $f['tmp_name'][$i],
                            'name' => (string) $f['name'][$i],
                            'size' => (int) $f['size'][$i],
                        ];
                    }
                }
            } elseif ((int) ($f['error'] ?? UPLOAD_ERR_NO_FILE) === UPLOAD_ERR_OK) {
                $out[] = [
                    'tmp_name' => (string) $f['tmp_name'],
                    'name' => (string) $f['name'],
                    'size' => (int) $f['size'],
                ];
            }
        }
        return $out;
    }

    /** @param array<string, mixed> $raw @return array<int, array<string, mixed>> */
    private function parseFactoriesFromRow(array $raw): array
    {
        $split = static fn (string $v): array => trim($v) === '' ? [] : array_map('trim', explode('#*', $v));
        $nms = $split((string) ($raw['nha_may_san_xuat'] ?? ''));
        $dcs = $split((string) ($raw['dia_chi_noi_san_xuat'] ?? ''));
        $isos = $split((string) ($raw['so_gcn_iso_pt1'] ?? ''));
        $ncs = $split((string) ($raw['ngay_cap_iso_pt1'] ?? ''));
        $nhhs = $split((string) ($raw['ngay_het_han_iso_pt1'] ?? ''));
        $tccs = $split((string) ($raw['to_chuc_cap_iso_pt1'] ?? ''));
        $loais = $split((string) ($raw['loai_chung_chi'] ?? ''));
        $max = max(count($nms), count($dcs), count($isos));
        $out = [];
        for ($i = 0; $i < $max; $i++) {
            $nm = $nms[$i] ?? '';
            $iso = $isos[$i] ?? '';
            if ($nm === '' && $iso === '') {
                continue;
            }
            $out[] = [
                'nha_may_san_xuat' => $nm,
                'dia_chi_noi_san_xuat' => $dcs[$i] ?? '',
                'so_gcn_iso_pt1' => $iso,
                'ngay_cap_iso_pt1' => $this->normalizeDate($ncs[$i] ?? ''),
                'ngay_het_han_iso_pt1' => $this->normalizeDate($nhhs[$i] ?? ''),
                'to_chuc_cap_iso_pt1' => $tccs[$i] ?? '',
                'loai_chung_chi' => $loais[$i] ?? '',
            ];
        }
        return $out;
    }

    /** @param array<string, mixed> $raw @return array<int, array<string, mixed>> */
    private function parseTestReportsFromRow(array $raw): array
    {
        $split = static fn (string $v): array => trim($v) === '' ? [] : array_map('trim', explode('#*', $v));
        $sos = $split((string) ($raw['so_ket_qua_do_kiem'] ?? ''));
        $ngays = $split((string) ($raw['ngay_cap_ket_qua_do'] ?? ''));
        $vns = $split((string) ($raw['ten_don_vi_do_kiem_vn'] ?? ''));
        $ens = $split((string) ($raw['ten_don_vi_do_kiem_en'] ?? ''));
        $ngs = $split((string) ($raw['nguon_goc_sp_mau'] ?? ''));
        $sers = $split((string) ($raw['serial_mau_san_pham_do_kiem'] ?? ''));
        $max = max(count($sos), count($vns));
        $out = [];
        for ($i = 0; $i < $max; $i++) {
            $so = $sos[$i] ?? '';
            $vn = $vns[$i] ?? ($vns[0] ?? '');
            if ($so === '' && $vn === '') {
                continue;
            }
            $out[] = [
                'so_ket_qua_do_kiem' => $so,
                'ngay_cap_ket_qua_do' => $this->normalizeDate($ngays[$i] ?? ($ngays[0] ?? '')),
                'ten_don_vi_do_kiem_vn' => $vn,
                'ten_don_vi_do_kiem_en' => $ens[$i] ?? ($ens[0] ?? ''),
                'nguon_goc_sp_mau' => $ngs[$i] ?? ($ngs[0] ?? ''),
                'serial_mau_san_pham_do_kiem' => $sers[$i] ?? ($sers[0] ?? ''),
            ];
        }
        return $out;
    }

    /** @param array<string, mixed> $raw @return array<int, array<string, mixed>> */
    private function parsePt7DocsFromRow(array $raw): array
    {
        $split = static fn (string $v): array => trim($v) === '' ? [] : array_map('trim', explode('#*', $v));
        $tkSos = $split((string) ($raw['so_to_khai_hai_quan_pt7'] ?? ''));
        $tkNgays = $split((string) ($raw['ngay_to_khai_hai_quan_pt7'] ?? ''));
        $out = [];
        $max = max(count($tkSos), count($tkNgays));
        for ($i = 0; $i < $max; $i++) {
            $so = $tkSos[$i] ?? '';
            $ng = $this->normalizeDate($tkNgays[$i] ?? ($tkNgays[0] ?? ''));
            if ($so !== '' || $ng !== null) {
                $out[] = ['doc_type' => 'TKHQ', 'so_chung_tu' => $so, 'ngay_chung_tu' => $ng];
            }
        }
        return $out;
    }

    private function normalizeDate(mixed $val): ?string
    {
        $s = trim((string) ($val ?? ''));
        if ($s === '') {
            return null;
        }
        if (preg_match('/^(\d{4})-(\d{2})-(\d{2})$/', $s, $m) === 1) {
            return checkdate((int) $m[2], (int) $m[3], (int) $m[1]) ? $s : null;
        }
        if (preg_match('/^(\d{1,2})[-\/](\d{1,2})[-\/](\d{4})$/', $s, $m) === 1) {
            $d = (int) $m[1];
            $mo = (int) $m[2];
            $y = (int) $m[3];
            return checkdate($mo, $d, $y) ? sprintf('%04d-%02d-%02d', $y, $mo, $d) : null;
        }
        if (is_numeric($s) && (float) $s > 20000 && (float) $s < 2958465) {
            return XlsxService::excelSerialToYmd((float) $s);
        }
        return null;
    }

    private function normalizeHsgom(mixed $val): ?string
    {
        if (is_array($val)) {
            $clean = array_values(array_filter(array_map(static fn ($x): string => trim((string) $x), $val)));
            return empty($clean) ? null : implode(',', $clean);
        }
        return $this->nullIfEmpty($val);
    }

    private function nullableInt(mixed $val): ?int
    {
        if ($val === null || $val === '') {
            return null;
        }
        return is_numeric($val) ? (int) $val : null;
    }

    private function nullIfEmpty(mixed $val): ?string
    {
        if ($val === null) {
            return null;
        }
        $s = trim((string) $val);
        return $s === '' ? null : $s;
    }
}
