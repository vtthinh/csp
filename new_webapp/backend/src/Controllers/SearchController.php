<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Policies\PolicyGuard;
use App\Services\AuditLogService;
use App\Services\ExcelExportService;
use PDO;

/**
 * Tra cứu hồ sơ nâng cao & Xuất Excel 55 trường (thay thế frmTraCuuHs.vb).
 * - Tôn trọng tuyệt đối Data Scope (PolicyGuard: ALL/MULTI_REGION/REGION/OWN).
 * - Lọc QCVN chính xác qua bảng chuẩn hóa cnhq_product_qcvns (khắc phục lỗi FIND_IN_SET khoảng trắng).
 * - Xuất Excel .xlsx áp dụng đúng bộ lọc hiện hành (khắc phục crash ActiveFilterString).
 */
final class SearchController
{
    public function dossiers(Request $request): void
    {
        $pdo = Database::pdo();
        [$whereSql, $params] = $this->buildFilters($request);

        $page = max(1, (int) $request->input('page', 1));
        $perPage = max(10, min(100, (int) $request->input('per_page', 30)));
        $offset = ($page - 1) * $perPage;

        $countSql = "SELECT COUNT(*)
                     FROM cnhq_products p
                     INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
                     LEFT JOIN cnhq_certificates c ON c.product_id = p.id
                     WHERE {$whereSql}";
        $cStmt = $pdo->prepare($countSql);
        $cStmt->execute($params);
        $total = (int) $cStmt->fetchColumn();

        $sql = "SELECT
                    p.id AS product_id, d.id AS dossier_id, d.so_ho_so, d.ma_i,
                    d.ngay_dang_ky, d.ngay_tiep_nhan, d.don_vi_de_nghi_cnhq_vn, d.ma_so_dn,
                    p.stt, p.ten_san_pham_vn, p.ky_hieu, p.nhanhieu, p.ma_hs,
                    p.phuong_thuc_chung_nhan, p.nguon_goc_nhap_khau_sxtn, p.quy_chuan_ky_thuat,
                    p.hang_san_xuat_vn, p.trang_thai,
                    d.nguoi_xu_ly, d.nguoi_tham_dinh,
                    c.so_gcn, c.is_temp_gcn, c.ngay_cap_gcn, c.ngay_het_han_gcn, c.so_serial_phoi_gcn,
                    fn.so_thong_bao_nop_tien
                FROM cnhq_products p
                INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
                LEFT JOIN cnhq_certificates c ON c.product_id = p.id
                LEFT JOIN cnhq_fee_notices fn ON fn.batch_id = p.batch_id
                WHERE {$whereSql}
                ORDER BY d.ngay_dang_ky DESC, d.id DESC, p.stt ASC
                LIMIT :lim OFFSET :off";

        $stmt = $pdo->prepare($sql);
        foreach ($params as $k => $v) {
            $stmt->bindValue($k, $v);
        }
        $stmt->bindValue(':lim', $perPage, PDO::PARAM_INT);
        $stmt->bindValue(':off', $offset, PDO::PARAM_INT);
        $stmt->execute();

        $qcvnOptions = $pdo->query('SELECT qcvn FROM tblqcvn ORDER BY qcvn ASC')->fetchAll(PDO::FETCH_COLUMN);

        Response::ok([
            'items' => $stmt->fetchAll(),
            'qcvn_options' => $qcvnOptions,
        ], [
            'page' => $page,
            'per_page' => $perPage,
            'total' => $total,
        ]);
    }

    /**
     * Xuất Excel 55 trường chuẩn (.xlsx) tôn trọng đúng bộ lọc & Data Scope hiện tại.
     */
    public function export55Fields(Request $request): void
    {
        $pdo = Database::pdo();
        [$whereSql, $params] = $this->buildFilters($request);

        $sql = "SELECT
                    d.so_ho_so, d.ngay_dang_ky, d.nguoi_tiep_nhan,
                    d.don_vi_de_nghi_cnhq_vn, d.don_vi_de_nghi_cnhq_en, d.ma_so_dn,
                    d.dia_chi_dang_ky_kinh_doanh, d.dia_chi_en, d.email_nhan_hoa_don,
                    d.ten_don_vi_bao_phi, d.ma_so_dn_bao_phi, d.dia_chi_dkkd_don_vi_bao_phi, d.email_dvbp,
                    d.nguoi_lien_he, d.so_dien_thoai, d.nguoi_xu_ly, d.nguoi_tham_dinh,
                    p.ten_san_pham_vn, p.ten_san_pham_en, p.ky_hieu, p.nhanhieu, p.thong_tin_bo_sung, p.ma_hs,
                    p.hang_san_xuat_vn, p.hang_san_xuat_en,
                    (SELECT GROUP_CONCAT(f.nha_may_san_xuat ORDER BY f.sort_order SEPARATOR '; ') FROM cnhq_product_factories f WHERE f.product_id = p.id) AS nha_may_san_xuat,
                    (SELECT GROUP_CONCAT(f.dia_chi_noi_san_xuat ORDER BY f.sort_order SEPARATOR '; ') FROM cnhq_product_factories f WHERE f.product_id = p.id) AS dia_chi_noi_san_xuat,
                    p.phuong_thuc_chung_nhan,
                    (SELECT GROUP_CONCAT(f.so_gcn_iso_pt1 ORDER BY f.sort_order SEPARATOR '; ') FROM cnhq_product_factories f WHERE f.product_id = p.id) AS so_gcn_iso_pt1,
                    (SELECT GROUP_CONCAT(COALESCE(DATE_FORMAT(f.ngay_cap_iso_pt1,'%Y-%m-%d'), f.raw_ngay_cap_iso) ORDER BY f.sort_order SEPARATOR '; ') FROM cnhq_product_factories f WHERE f.product_id = p.id) AS ngay_cap_iso_pt1,
                    (SELECT GROUP_CONCAT(COALESCE(DATE_FORMAT(f.ngay_het_han_iso_pt1,'%Y-%m-%d'), f.raw_ngay_het_han_iso) ORDER BY f.sort_order SEPARATOR '; ') FROM cnhq_product_factories f WHERE f.product_id = p.id) AS ngay_het_han_iso_pt1,
                    (SELECT GROUP_CONCAT(f.to_chuc_cap_iso_pt1 ORDER BY f.sort_order SEPARATOR '; ') FROM cnhq_product_factories f WHERE f.product_id = p.id) AS to_chuc_cap_iso_pt1,
                    (SELECT GROUP_CONCAT(f.loai_chung_chi ORDER BY f.sort_order SEPARATOR '; ') FROM cnhq_product_factories f WHERE f.product_id = p.id) AS loai_chung_chi,
                    lot.so_dang_ky_ktcl_pt7, lot.ngay_xac_nhan_dang_ky_ktcl_pt7,
                    (SELECT GROUP_CONCAT(doc.so_chung_tu ORDER BY doc.sort_order SEPARATOR '; ') FROM cnhq_product_pt7_docs doc WHERE doc.pt7_lot_id = lot.id AND doc.doc_type = 'TKHQ') AS so_tkhq_pt7,
                    (SELECT GROUP_CONCAT(COALESCE(DATE_FORMAT(doc.ngay_chung_tu,'%Y-%m-%d'), doc.raw_ngay_chung_tu) ORDER BY doc.sort_order SEPARATOR '; ') FROM cnhq_product_pt7_docs doc WHERE doc.pt7_lot_id = lot.id AND doc.doc_type = 'TKHQ') AS ngay_tkhq_pt7,
                    lot.so_luong_sp_cua_lo_hang_pt7, lot.ghi_chu_thong_tin_lo_hang_pt7,
                    (SELECT GROUP_CONCAT(doc.so_chung_tu ORDER BY doc.sort_order SEPARATOR '; ') FROM cnhq_product_pt7_docs doc WHERE doc.pt7_lot_id = lot.id AND doc.doc_type = 'HOA_DON') AS so_hd_pt7,
                    (SELECT GROUP_CONCAT(COALESCE(DATE_FORMAT(doc.ngay_chung_tu,'%Y-%m-%d'), doc.raw_ngay_chung_tu) ORDER BY doc.sort_order SEPARATOR '; ') FROM cnhq_product_pt7_docs doc WHERE doc.pt7_lot_id = lot.id AND doc.doc_type = 'HOA_DON') AS ngay_hd_pt7,
                    p.ma_nhom_san_pham_ppp, p.ma_nguon_goc_tl, p.nguon_goc_nhap_khau_sxtn,
                    (SELECT GROUP_CONCAT(t.nguon_goc_sp_mau ORDER BY t.sort_order SEPARATOR '; ') FROM cnhq_product_test_reports t WHERE t.product_id = p.id) AS nguon_goc_sp_mau,
                    (SELECT GROUP_CONCAT(t.so_ket_qua_do_kiem ORDER BY t.sort_order SEPARATOR '; ') FROM cnhq_product_test_reports t WHERE t.product_id = p.id) AS so_ket_qua_do_kiem,
                    (SELECT GROUP_CONCAT(COALESCE(DATE_FORMAT(t.ngay_cap_ket_qua_do,'%Y-%m-%d'), t.raw_ngay_cap_kqdk) ORDER BY t.sort_order SEPARATOR '; ') FROM cnhq_product_test_reports t WHERE t.product_id = p.id) AS ngay_cap_ket_qua_do,
                    (SELECT GROUP_CONCAT(t.ten_don_vi_do_kiem_vn ORDER BY t.sort_order SEPARATOR '; ') FROM cnhq_product_test_reports t WHERE t.product_id = p.id) AS ten_dvdk_vn,
                    (SELECT GROUP_CONCAT(t.ten_don_vi_do_kiem_en ORDER BY t.sort_order SEPARATOR '; ') FROM cnhq_product_test_reports t WHERE t.product_id = p.id) AS ten_dvdk_en,
                    (SELECT GROUP_CONCAT(t.serial_mau_san_pham_do_kiem ORDER BY t.sort_order SEPARATOR '; ') FROM cnhq_product_test_reports t WHERE t.product_id = p.id) AS serial_mau,
                    c.so_gcn, fn.so_thong_bao_nop_tien, c.ngay_cap_gcn, c.ngay_het_han_gcn,
                    p.quy_chuan_ky_thuat, p.ghi_chu_qcvn, c.so_serial_phoi_gcn, c.ngay_an_thong_tin,
                    c.ghi_chu_ve_hieu_luc_gcn, c.gcn_thay_the, p.trang_thai
                FROM cnhq_products p
                INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
                LEFT JOIN cnhq_product_pt7_lots lot ON lot.product_id = p.id
                LEFT JOIN cnhq_certificates c ON c.product_id = p.id
                LEFT JOIN cnhq_fee_notices fn ON fn.batch_id = p.batch_id
                WHERE {$whereSql}
                ORDER BY d.ngay_dang_ky DESC, d.id DESC, p.stt ASC
                LIMIT 5000";

        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $rows = $stmt->fetchAll();

        $headers = [
            'Số hồ sơ', 'Ngày đăng ký', 'Người tiếp nhận',
            'Đơn vị đề nghị CNHQ (VN)', 'Đơn vị đề nghị CNHQ (EN)', 'MST DN đề nghị',
            'Địa chỉ ĐKKD (VN)', 'Địa chỉ ĐKKD (EN)', 'Email nhận hóa đơn',
            'Đơn vị báo phí', 'MST ĐVBP', 'Địa chỉ ĐVBP', 'Email ĐVBP',
            'Người liên hệ', 'Số điện thoại', 'Người xử lý', 'Người thẩm định',
            'Tên sản phẩm (VN)', 'Tên sản phẩm (EN)', 'Ký hiệu', 'Nhãn hiệu', 'Thông tin bổ sung', 'Mã HS',
            'Hãng sản xuất (VN)', 'Hãng sản xuất (EN)',
            'Nhà máy sản xuất', 'Địa chỉ nơi sản xuất', 'Phương thức CN',
            'Số GCN ISO', 'Ngày cấp ISO', 'Ngày hết hạn ISO', 'Tổ chức cấp ISO', 'Loại chứng chỉ',
            'Số ĐK KTCL (PT7)', 'Ngày XN ĐK KTCL', 'Số TKHQ (PT7)', 'Ngày TKHQ (PT7)',
            'Số lượng lô hàng', 'Ghi chú lô hàng', 'Số hóa đơn PT7', 'Ngày hóa đơn PT7',
            'Mã PPP', 'Mã TL', 'Nguồn gốc NK/SXTN',
            'Nguồn gốc SP mẫu', 'Số KQĐK', 'Ngày cấp KQĐK', 'Đơn vị đo kiểm (VN)', 'Đơn vị đo kiểm (EN)', 'Serial mẫu ĐK',
            'Số GCN', 'Số TBP', 'Ngày cấp GCN', 'Ngày hết hạn GCN',
            'Quy chuẩn kỹ thuật', 'Ghi chú QCVN', 'Serial phôi GCN', 'Ngày ẩn thông tin',
            'Ghi chú hiệu lực GCN', 'GCN thay thế', 'Trạng thái',
        ];

        $sheetRows = [];
        foreach ($rows as $r) {
            $sheetRows[] = array_values($r);
        }

        $xlsx = ExcelExportService::buildXlsx([
            ['name' => 'TraCuu_55Truong', 'headers' => $headers, 'rows' => $sheetRows],
        ]);

        AuditLogService::record($request, sprintf('Xuất Excel 55 trường (%d dòng sản phẩm)', count($sheetRows)), 'cnhq_products', $pdo);

        http_response_code(200);
        header('Content-Type: application/vnd.openxmlformats-officedocument.spreadsheetml.sheet');
        header('Content-Disposition: attachment; filename="CNHQ_TraCuu_55Truong_' . date('Ymd_His') . '.xlsx"');
        header('Content-Length: ' . strlen($xlsx));
        echo $xlsx;
        exit;
    }

    /**
     * @return array{0: string, 1: array<string, mixed>}
     */
    private function buildFilters(Request $request): array
    {
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');
        $where = [$scope['sql']];
        $params = $scope['params'];

        $soHoSo = trim((string) $request->input('so_ho_so', ''));
        $soGcn = trim((string) $request->input('so_gcn', ''));
        $dn = trim((string) $request->input('don_vi', ''));
        $kyHieu = trim((string) $request->input('ky_hieu', ''));
        $tenSp = trim((string) $request->input('ten_san_pham', ''));
        $maHs = trim((string) $request->input('ma_hs', ''));
        $qcvn = trim((string) $request->input('qcvn', ''));
        $pt = trim((string) $request->input('pt', ''));
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));
        $trangThai = trim((string) $request->input('trang_thai', ''));
        $fromDate = trim((string) $request->input('from_date', ''));
        $toDate = trim((string) $request->input('to_date', ''));
        $gcnOnly = filter_var($request->input('gcn_only', false), FILTER_VALIDATE_BOOLEAN);

        if ($soHoSo !== '') {
            $where[] = 'd.so_ho_so LIKE :s_shs';
            $params[':s_shs'] = '%' . $soHoSo . '%';
        }
        if ($soGcn !== '') {
            $where[] = 'c.so_gcn LIKE :s_gcn';
            $params[':s_gcn'] = '%' . $soGcn . '%';
        }
        if ($dn !== '') {
            $where[] = '(d.don_vi_de_nghi_cnhq_vn LIKE :s_dn1 OR d.ma_so_dn LIKE :s_dn2)';
            $params[':s_dn1'] = '%' . $dn . '%';
            $params[':s_dn2'] = '%' . $dn . '%';
        }
        if ($kyHieu !== '') {
            $where[] = 'p.ky_hieu LIKE :s_kh';
            $params[':s_kh'] = '%' . $kyHieu . '%';
        }
        if ($tenSp !== '') {
            $where[] = 'p.ten_san_pham_vn LIKE :s_sp';
            $params[':s_sp'] = '%' . $tenSp . '%';
        }
        if ($maHs !== '') {
            $where[] = 'p.ma_hs LIKE :s_hs';
            $params[':s_hs'] = '%' . $maHs . '%';
        }
        if ($qcvn !== '') {
            // Tra cứu chính xác qua bảng chuẩn hóa 1-N cnhq_product_qcvns (fix lỗi FIND_IN_SET khoảng trắng)
            $where[] = 'EXISTS (SELECT 1 FROM cnhq_product_qcvns pq WHERE pq.product_id = p.id AND pq.qcvn_code = :s_qcvn)';
            $params[':s_qcvn'] = $qcvn;
        }
        if ($pt !== '' && in_array($pt, ['1', '3', '5', '7'], true)) {
            $where[] = 'p.phuong_thuc_chung_nhan = :s_pt';
            $params[':s_pt'] = $pt;
        }
        if ($maI !== '' && in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
            $where[] = 'd.ma_i = :s_mai';
            $params[':s_mai'] = $maI;
        }
        if ($trangThai !== '') {
            $where[] = 'p.trang_thai = :s_tt';
            $params[':s_tt'] = $trangThai;
        }
        if ($gcnOnly) {
            $where[] = 'c.is_temp_gcn = 0 AND c.ngay_cap_gcn IS NOT NULL';
        }
        if ($fromDate !== '') {
            $col = $gcnOnly ? 'c.ngay_cap_gcn' : 'd.ngay_dang_ky';
            $where[] = "{$col} >= :s_from";
            $params[':s_from'] = $fromDate;
        }
        if ($toDate !== '') {
            $col = $gcnOnly ? 'c.ngay_cap_gcn' : 'd.ngay_dang_ky';
            $where[] = "{$col} <= :s_to";
            $params[':s_to'] = $toDate;
        }

        return [implode(' AND ', $where), $params];
    }
}
