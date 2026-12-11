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
 * Giai đoạn 4: Hệ thống Báo cáo Kế toán (không nhân bản doanh thu!), Hồ sơ chưa cấp GCN (đủ PT1/3/5/7),
 * Xuất phiếu sang PCN, và Cảnh báo lủng số GCN / TBP chính xác (gap > 1).
 */
final class ReportController
{
    /**
     * Báo cáo Kế toán & Doanh thu tổng hợp theo năm (đọc 1-1 từ cnhq_fee_notices, FIX lỗi nhân bản doanh thu AUD-CALC-01).
     */
    public function accountingSummary(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');
        $year = (int) $request->input('year', (int) date('Y'));
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));

        $where = [$scope['sql'], 'fn.is_draft = 0', 'YEAR(COALESCE(fn.ngay_tbp, d.ngay_dang_ky)) = :yr'];
        $params = $scope['params'];
        $params[':yr'] = $year;

        if ($maI !== '' && in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
            $where[] = 'd.ma_i = :ma_i';
            $params[':ma_i'] = $maI;
        }
        $whereSql = implode(' AND ', $where);

        // Tổng hợp toàn năm (từ cnhq_fee_notices, tuyệt đối không JOIN cnhq_products)
        $totStmt = $pdo->prepare(
            "SELECT
                COUNT(*) AS total_notices,
                SUM(CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN 1 ELSE 0 END) AS paid_count,
                SUM(CASE WHEN fn.so_hoa_don IS NULL OR TRIM(fn.so_hoa_don) = '' THEN 1 ELSE 0 END) AS unpaid_count,
                COALESCE(SUM(fn.tong_truoc_vat), 0) AS total_subtotal,
                COALESCE(SUM(fn.tien_vat), 0) AS total_vat,
                COALESCE(SUM(fn.tong_sau_vat), 0) AS total_after_vat,
                COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN COALESCE(fn.so_tien_da_thu, fn.tong_sau_vat) ELSE 0 END), 0) AS paid_amount,
                COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NULL OR TRIM(fn.so_hoa_don) = '' THEN fn.tong_sau_vat ELSE 0 END), 0) AS unpaid_amount
             FROM cnhq_fee_notices fn
             INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
             WHERE {$whereSql}"
        );
        $totStmt->execute($params);
        $totals = $totStmt->fetch() ?: [];

        // Theo tháng
        $mStmt = $pdo->prepare(
            "SELECT
                MONTH(COALESCE(fn.ngay_tbp, d.ngay_dang_ky)) AS thang,
                COUNT(*) AS notice_count,
                SUM(CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN 1 ELSE 0 END) AS paid_count,
                COALESCE(SUM(fn.tong_truoc_vat), 0) AS subtotal,
                COALESCE(SUM(fn.tien_vat), 0) AS vat_amount,
                COALESCE(SUM(fn.tong_sau_vat), 0) AS total_after_vat,
                COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN COALESCE(fn.so_tien_da_thu, fn.tong_sau_vat) ELSE 0 END), 0) AS paid_amount
             FROM cnhq_fee_notices fn
             INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
             WHERE {$whereSql}
             GROUP BY thang
             ORDER BY thang ASC"
        );
        $mStmt->execute($params);
        $byMonth = $mStmt->fetchAll();

        // Theo miền
        $rStmt = $pdo->prepare(
            "SELECT
                d.ma_i,
                COUNT(*) AS notice_count,
                SUM(CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN 1 ELSE 0 END) AS paid_count,
                COALESCE(SUM(fn.tong_sau_vat), 0) AS total_after_vat,
                COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN COALESCE(fn.so_tien_da_thu, fn.tong_sau_vat) ELSE 0 END), 0) AS paid_amount
             FROM cnhq_fee_notices fn
             INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
             WHERE {$whereSql}
             GROUP BY d.ma_i
             ORDER BY d.ma_i ASC"
        );
        $rStmt->execute($params);
        $byRegion = $rStmt->fetchAll();

        // Tách riêng doanh thu từ Hồ sơ Combo (Combo 1 phần & Combo toàn phần)
        $comboWhere = [
            $scope['sql'],
            "d.hinhthuc_combo IN ('Combo 1 phần', 'Combo toàn phần')",
            'YEAR(COALESCE(d.combo_ngay_thu, d.ngay_dang_ky, DATE(d.created_at))) = :yr',
        ];
        $comboParams = $scope['params'];
        $comboParams[':yr'] = $year;
        if ($maI !== '' && in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
            $comboWhere[] = 'd.ma_i = :ma_i';
            $comboParams[':ma_i'] = $maI;
        }
        $comboWhereSql = implode(' AND ', $comboWhere);

        $cSumStmt = $pdo->prepare(
            "SELECT
                COUNT(*) AS combo_count,
                SUM(CASE WHEN d.hinhthuc_combo = 'Combo toàn phần' THEN 1 ELSE 0 END) AS full_count,
                SUM(CASE WHEN d.hinhthuc_combo = 'Combo 1 phần' THEN 1 ELSE 0 END) AS partial_count,
                COALESCE(SUM(COALESCE(d.combo_dg, 0)), 0) AS combo_total,
                COALESCE(SUM(CASE WHEN d.hinhthuc_combo = 'Combo toàn phần' THEN COALESCE(d.combo_dg, 0) ELSE 0 END), 0) AS full_total,
                COALESCE(SUM(CASE WHEN d.hinhthuc_combo = 'Combo 1 phần' THEN COALESCE(d.combo_dg, 0) ELSE 0 END), 0) AS partial_total
             FROM cnhq_dossiers d
             WHERE {$comboWhereSql}"
        );
        $cSumStmt->execute($comboParams);
        $comboTotals = $cSumStmt->fetch() ?: [];

        $cItemsStmt = $pdo->prepare(
            "SELECT d.id, d.so_ho_so, d.ma_i, d.ngay_dang_ky, d.don_vi_de_nghi_cnhq_vn,
                    d.hinhthuc_combo, d.combo_hd, d.combo_dg, d.combo_so_hoa_don, d.combo_ngay_thu
             FROM cnhq_dossiers d
             WHERE {$comboWhereSql}
             ORDER BY COALESCE(d.combo_ngay_thu, d.ngay_dang_ky) DESC, d.id DESC
             LIMIT 200"
        );
        $cItemsStmt->execute($comboParams);
        $comboItems = $cItemsStmt->fetchAll();

        $years = $pdo->query('SELECT DISTINCT YEAR(COALESCE(ngay_tbp, created_at)) AS y FROM cnhq_fee_notices WHERE is_draft = 0 ORDER BY y DESC')->fetchAll(PDO::FETCH_COLUMN);

        Response::ok([
            'year' => $year,
            'years' => array_values(array_unique(array_filter(array_map('intval', $years)))),
            'totals' => $totals,
            'by_month' => $byMonth,
            'by_region' => $byRegion,
            'combo_summary' => [
                'combo_count' => (int) ($comboTotals['combo_count'] ?? 0),
                'full_count' => (int) ($comboTotals['full_count'] ?? 0),
                'partial_count' => (int) ($comboTotals['partial_count'] ?? 0),
                'combo_total' => (float) ($comboTotals['combo_total'] ?? 0),
                'full_total' => (float) ($comboTotals['full_total'] ?? 0),
                'partial_total' => (float) ($comboTotals['partial_total'] ?? 0),
                'items' => $comboItems,
            ],
        ]);
    }

    public function exportInvoicesExcel(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');
        $year = (int) $request->input('year', (int) date('Y'));
        $month = (int) $request->input('month', 0);

        $where = [$scope['sql'], 'fn.is_draft = 0', "fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> ''", 'YEAR(COALESCE(fn.ngay_hoa_don, fn.ngay_tbp)) = :yr'];
        $params = $scope['params'];
        $params[':yr'] = $year;
        if ($month >= 1 && $month <= 12) {
            $where[] = 'MONTH(COALESCE(fn.ngay_hoa_don, fn.ngay_tbp)) = :mo';
            $params[':mo'] = $month;
        }

        $sql = "SELECT
                    fn.so_hoa_don, fn.ngay_hoa_don, fn.so_thong_bao_nop_tien, fn.ngay_tbp,
                    d.so_ho_so, d.ma_i,
                    COALESCE(NULLIF(d.ten_don_vi_bao_phi, ''), d.don_vi_de_nghi_cnhq_vn) AS don_vi_nop_phi,
                    COALESCE(NULLIF(d.ma_so_dn_bao_phi, ''), d.ma_so_dn) AS mst,
                    fn.tong_truoc_vat, fn.vat_rate, fn.tien_vat, fn.tong_sau_vat, fn.thanhtoan
                FROM cnhq_fee_notices fn
                INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
                WHERE " . implode(' AND ', $where) . '
                ORDER BY fn.ngay_hoa_don ASC, fn.so_hoa_don ASC';

        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $rows = [];
        $stt = 0;
        foreach ($stmt->fetchAll() as $r) {
            $stt++;
            $rows[] = [
                $stt,
                $r['so_hoa_don'],
                $r['ngay_hoa_don'],
                $r['so_thong_bao_nop_tien'],
                $r['ngay_tbp'],
                $r['so_ho_so'],
                $r['ma_i'],
                $r['don_vi_nop_phi'],
                $r['mst'],
                (float) $r['tong_truoc_vat'],
                (float) $r['vat_rate'],
                (float) $r['tien_vat'],
                (float) $r['tong_sau_vat'],
                $r['thanhtoan'],
            ];
        }

        $xlsx = ExcelExportService::buildXlsx([[
            'name' => 'BangKe_HoaDon',
            'headers' => ['STT', 'Số hóa đơn', 'Ngày hóa đơn', 'Số TBP', 'Ngày TBP', 'Số hồ sơ', 'Miền', 'Đơn vị nộp phí', 'MST', 'Trước VAT', 'Thuế suất (%)', 'Tiền VAT', 'Tổng sau VAT', 'Hình thức TT'],
            'rows' => $rows,
        ]]);

        AuditLogService::record($request, "Xuất Excel Bảng kê hóa đơn năm {$year}" . ($month ? " tháng {$month}" : ''), 'cnhq_fee_notices', $pdo);
        $suffix = $month ? "{$year}_T{$month}" : (string) $year;
        $this->streamXlsx($xlsx, "BangKe_HoaDon_{$suffix}.xlsx");
    }

    public function exportFeeTrackingExcel(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');
        $year = (int) $request->input('year', (int) date('Y'));

        $where = [$scope['sql'], 'fn.is_draft = 0', 'YEAR(COALESCE(fn.ngay_tbp, d.ngay_dang_ky)) = :yr'];
        $params = $scope['params'];
        $params[':yr'] = $year;

        $sql = "SELECT
                    fn.so_thong_bao_nop_tien, fn.ngay_tbp, d.so_ho_so, d.ma_i,
                    COALESCE(NULLIF(d.ten_don_vi_bao_phi, ''), d.don_vi_de_nghi_cnhq_vn) AS don_vi_nop_phi,
                    COALESCE(NULLIF(d.ma_so_dn_bao_phi, ''), d.ma_so_dn) AS mst,
                    fn.tong_truoc_vat, fn.tien_vat, fn.tong_sau_vat,
                    fn.so_hoa_don, fn.ngay_hoa_don, fn.thanhtoan,
                    CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN 'Đã nộp phí' ELSE 'Chưa nộp phí' END AS tinh_trang
                FROM cnhq_fee_notices fn
                INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
                WHERE " . implode(' AND ', $where) . '
                ORDER BY fn.ngay_tbp DESC, fn.id DESC';

        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $rows = [];
        $stt = 0;
        foreach ($stmt->fetchAll() as $r) {
            $stt++;
            $rows[] = [
                $stt, $r['so_thong_bao_nop_tien'], $r['ngay_tbp'], $r['so_ho_so'], $r['ma_i'],
                $r['don_vi_nop_phi'], $r['mst'], (float) $r['tong_truoc_vat'], (float) $r['tien_vat'],
                (float) $r['tong_sau_vat'], $r['tinh_trang'], $r['so_hoa_don'], $r['ngay_hoa_don'], $r['thanhtoan'],
            ];
        }

        $xlsx = ExcelExportService::buildXlsx([[
            'name' => 'TheoDoi_ThuPhi_' . $year,
            'headers' => ['STT', 'Số TBP', 'Ngày TBP', 'Số hồ sơ', 'Miền', 'Đơn vị nộp phí', 'MST', 'Trước VAT', 'Tiền VAT', 'Tổng sau VAT', 'Tình trạng', 'Số hóa đơn', 'Ngày hóa đơn', 'Thanh toán'],
            'rows' => $rows,
        ]]);

        AuditLogService::record($request, "Xuất Excel Theo dõi thu phí năm {$year}", 'cnhq_fee_notices', $pdo);
        $this->streamXlsx($xlsx, "TheoDoi_ThuPhi_{$year}.xlsx");
    }

    /**
     * Báo cáo Hồ sơ / Sản phẩm chưa cấp GCN chính thức & Chậm cấp > 7 ngày (đủ cả PT1/PT3/PT5/PT7).
     */
    public function pendingGcn(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));
        $overdueDays = max(0, (int) $request->input('overdue_days', 0));

        $where = [
            $scope['sql'],
            'p.cap_gcn = 1',
            '(c.id IS NULL OR c.is_temp_gcn = 1 OR c.ngay_cap_gcn IS NULL)',
            "p.trang_thai NOT IN ('Hoàn thành', 'Đã trả GCN', 'Không cấp GCN', 'Hủy', 'Dừng xử lý', 'HS cũ')",
        ];
        $params = $scope['params'];

        if ($maI !== '' && in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
            $where[] = 'd.ma_i = :ma_i';
            $params[':ma_i'] = $maI;
        }
        if ($overdueDays > 0) {
            $where[] = 'DATEDIFF(CURDATE(), COALESCE(d.ngay_tiep_nhan, d.ngay_dang_ky)) > :od';
            $params[':od'] = $overdueDays;
        }

        $sql = "SELECT
                    p.id AS product_id, d.id AS dossier_id, d.so_ho_so, d.ma_i,
                    d.ngay_dang_ky, d.ngay_tiep_nhan, d.deadline,
                    DATEDIFF(CURDATE(), COALESCE(d.ngay_tiep_nhan, d.ngay_dang_ky)) AS days_elapsed,
                    d.don_vi_de_nghi_cnhq_vn, d.nguoi_xu_ly, d.nguoi_tham_dinh,
                    p.ten_san_pham_vn, p.ky_hieu, p.phuong_thuc_chung_nhan, p.trang_thai
                FROM cnhq_products p
                INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
                LEFT JOIN cnhq_certificates c ON c.product_id = p.id
                WHERE " . implode(' AND ', $where) . '
                ORDER BY days_elapsed DESC, d.id DESC
                LIMIT 1000';

        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $items = $stmt->fetchAll();

        $over7Count = 0;
        $byRegion = ['A' => 0, 'B' => 0, 'C' => 0, 'Q' => 0];
        foreach ($items as &$it) {
            $it['days_elapsed'] = (int) ($it['days_elapsed'] ?? 0);
            $it['is_overdue_7'] = $it['days_elapsed'] > 7;
            if ($it['is_overdue_7']) {
                $over7Count++;
            }
            $r = (string) ($it['ma_i'] ?? 'A');
            $byRegion[$r] = ($byRegion[$r] ?? 0) + 1;
        }
        unset($it);

        Response::ok([
            'items' => $items,
            'summary' => [
                'total_pending' => count($items),
                'overdue_over_7_days' => $over7Count,
                'by_region' => $byRegion,
            ],
        ]);
    }

    /**
     * Xuất Excel Hồ sơ chưa cấp GCN gồm 3 sheet riêng biệt: Miền Bắc (MB), Miền Nam (MN), Miền Trung (MT).
     */
    public function exportPendingGcnExcel(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');

        $sql = "SELECT
                    d.so_ho_so, d.ma_i, d.ngay_dang_ky, d.ngay_tiep_nhan, d.deadline,
                    DATEDIFF(CURDATE(), COALESCE(d.ngay_tiep_nhan, d.ngay_dang_ky)) AS days_elapsed,
                    d.don_vi_de_nghi_cnhq_vn, d.nguoi_xu_ly, d.nguoi_tham_dinh,
                    p.ten_san_pham_vn, p.ky_hieu, p.phuong_thuc_chung_nhan, p.trang_thai
                FROM cnhq_products p
                INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
                LEFT JOIN cnhq_certificates c ON c.product_id = p.id
                WHERE {$scope['sql']}
                  AND p.cap_gcn = 1
                  AND (c.id IS NULL OR c.is_temp_gcn = 1 OR c.ngay_cap_gcn IS NULL)
                  AND p.trang_thai NOT IN ('Hoàn thành', 'Đã trả GCN', 'Không cấp GCN', 'Hủy', 'Dừng xử lý', 'HS cũ')
                ORDER BY days_elapsed DESC, d.id DESC";

        $stmt = $pdo->prepare($sql);
        $stmt->execute($scope['params']);

        $buckets = ['A' => [], 'B' => [], 'C' => []];
        foreach ($stmt->fetchAll() as $r) {
            $m = strtoupper((string) ($r['ma_i'] ?? 'A'));
            if (!isset($buckets[$m])) {
                $m = 'A';
            }
            $buckets[$m][] = [
                count($buckets[$m]) + 1,
                $r['so_ho_so'],
                $r['ngay_dang_ky'],
                $r['ngay_tiep_nhan'],
                $r['deadline'],
                (int) ($r['days_elapsed'] ?? 0),
                $r['don_vi_de_nghi_cnhq_vn'],
                $r['ten_san_pham_vn'],
                $r['ky_hieu'],
                'PT' . $r['phuong_thuc_chung_nhan'],
                $r['nguoi_xu_ly'],
                $r['nguoi_tham_dinh'],
                $r['trang_thai'],
            ];
        }

        $headers = ['STT', 'Số hồ sơ', 'Ngày ĐK', 'Ngày TN', 'Deadline', 'Số ngày chờ', 'Doanh nghiệp', 'Tên sản phẩm', 'Ký hiệu', 'PT', 'Người xử lý', 'Người thẩm định', 'Trạng thái'];
        $xlsx = ExcelExportService::buildXlsx([
            ['name' => 'MienBac_MB', 'headers' => $headers, 'rows' => $buckets['A']],
            ['name' => 'MienNam_MN', 'headers' => $headers, 'rows' => $buckets['B']],
            ['name' => 'MienTrung_MT', 'headers' => $headers, 'rows' => $buckets['C']],
        ]);

        AuditLogService::record($request, 'Xuất Excel Hồ sơ chưa cấp GCN (3 sheet MB/MN/MT)', 'cnhq_products', $pdo);
        $this->streamXlsx($xlsx, 'BaoCao_HS_ChuaCapGCN_' . date('Ymd') . '.xlsx');
    }

    /**
     * Xuất Excel danh sách tiếp nhận theo ngày sang PCN (lọc đúng theo miền).
     */
    public function exportPcnExcel(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');
        $fromDate = trim((string) $request->input('from_date', date('Y-m-d')));
        $toDate = trim((string) $request->input('to_date', date('Y-m-d')));
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));

        $where = [$scope['sql'], 'd.ngay_dang_ky >= :fd', 'd.ngay_dang_ky <= :td'];
        $params = $scope['params'];
        $params[':fd'] = $fromDate;
        $params[':td'] = $toDate;
        if ($maI !== '' && in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
            $where[] = 'd.ma_i = :ma_i';
            $params[':ma_i'] = $maI;
        }

        $sql = "SELECT
                    d.so_ho_so, d.ma_i, d.ngay_dang_ky, d.ngay_tiep_nhan, d.nguoi_tiep_nhan,
                    d.don_vi_de_nghi_cnhq_vn, d.ma_so_dn, d.nguoi_lien_he, d.so_dien_thoai,
                    d.loaihinh_dn_cnhq, d.hinhthuc_combo,
                    (SELECT COUNT(*) FROM cnhq_products p WHERE p.dossier_id = d.id) AS so_sp,
                    (SELECT GROUP_CONCAT(p.ky_hieu ORDER BY p.stt SEPARATOR '; ') FROM cnhq_products p WHERE p.dossier_id = d.id) AS ds_ky_hieu
                FROM cnhq_dossiers d
                WHERE " . implode(' AND ', $where) . '
                ORDER BY d.ngay_dang_ky ASC, d.id ASC';

        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $rows = [];
        $stt = 0;
        foreach ($stmt->fetchAll() as $r) {
            $stt++;
            $rows[] = [
                $stt, $r['so_ho_so'], $r['ma_i'], $r['ngay_dang_ky'], $r['ngay_tiep_nhan'],
                $r['nguoi_tiep_nhan'], $r['don_vi_de_nghi_cnhq_vn'], $r['ma_so_dn'],
                $r['nguoi_lien_he'], $r['so_dien_thoai'], $r['loaihinh_dn_cnhq'],
                $r['hinhthuc_combo'], (int) $r['so_sp'], $r['ds_ky_hieu'],
            ];
        }

        $xlsx = ExcelExportService::buildXlsx([[
            'name' => 'DS_TiepNhan_PCN',
            'headers' => ['STT', 'Số hồ sơ', 'Miền', 'Ngày ĐK', 'Ngày TN', 'Người tiếp nhận', 'Doanh nghiệp', 'MST', 'Người liên hệ', 'SĐT', 'Loại hình', 'Combo', 'Số SP', 'Danh sách ký hiệu'],
            'rows' => $rows,
        ]]);

        AuditLogService::record($request, "Xuất Excel chuyển PCN ({$fromDate} -> {$toDate})", 'cnhq_dossiers', $pdo);
        $this->streamXlsx($xlsx, "DS_TiepNhan_PCN_{$fromDate}_{$toDate}.xlsx");
    }

    /**
     * Cảnh báo lủng số GCN & số TBP chính xác (gap > 1) theo từng miền & năm.
     */
    public function sequenceGaps(Request $request): void
    {
        $pdo = Database::pdo();
        $year = (int) $request->input('year', (int) date('Y'));
        Response::ok($this->computeSequenceGaps($pdo, $year));
    }

    /**
     * Tính toán cảnh báo lủng số Hồ sơ / GCN / TBP (dùng chung cho API báo cáo & Dashboard).
     *
     * @return array<string, mixed>
     */
    public function computeSequenceGaps(PDO $pdo, int $year): array
    {
        // Lịch sử <= 2026 kiểm tra lủng số theo từng miền; từ >= 2027 kiểm tra chung toàn Trung tâm
        $isUnified = ($year >= 2027);

        // 1. Lủng Số hồ sơ (MB/MT/MN)
        $dStmt = $pdo->prepare(
            "SELECT DISTINCT
                UPPER(SUBSTRING_INDEX(so_ho_so, '/', -1)) AS mien,
                CAST(SUBSTRING_INDEX(so_ho_so, '/', 1) AS UNSIGNED) AS seq_no
             FROM cnhq_dossiers
             WHERE so_ho_so REGEXP '^[0-9]+/[0-9]{4}/(MB|MT|MN)$'
               AND CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 2), '/', -1) AS UNSIGNED) = :yr
             ORDER BY seq_no ASC"
        );
        $dStmt->execute([':yr' => $year]);
        $dossierGroups = [];
        foreach ($dStmt->fetchAll() as $r) {
            $grp = $isUnified ? 'Toàn TT' : (string) $r['mien'];
            $dossierGroups[$grp][] = (int) $r['seq_no'];
        }
        $dossierGaps = [];
        foreach ($dossierGroups as $grp => $nums) {
            $uniqueSorted = array_values(array_unique($nums));
            sort($uniqueSorted, SORT_NUMERIC);
            $dossierGaps = array_merge($dossierGaps, $this->detectGaps('HO_SO', $grp, $year, $uniqueSorted));
        }

        // 2. Lủng Số GCN (A/B/C gộp chung toàn TT từ 2027; Q giữ riêng cho TEST)
        $gStmt = $pdo->prepare(
            "SELECT DISTINCT ma_i, ma_nnnn
             FROM cnhq_certificates
             WHERE is_temp_gcn = 0 AND YEAR(ngay_cap_gcn) = :yr AND ma_i IN ('A','B','C','Q') AND ma_nnnn IS NOT NULL
             ORDER BY ma_nnnn ASC"
        );
        $gStmt->execute([':yr' => $year]);
        $gcnGroups = [];
        foreach ($gStmt->fetchAll() as $r) {
            $mi = (string) $r['ma_i'];
            $grp = $mi === 'Q' ? 'Q (TEST)' : ($isUnified ? 'Toàn TT' : $mi);
            $gcnGroups[$grp][] = (int) $r['ma_nnnn'];
        }
        $gcnGaps = [];
        foreach ($gcnGroups as $grp => $nums) {
            $uniqueSorted = array_values(array_unique($nums));
            sort($uniqueSorted, SORT_NUMERIC);
            $gcnGaps = array_merge($gcnGaps, $this->detectGaps('GCN', $grp, $year, $uniqueSorted));
        }

        // 3. Lủng Số TBP chính thức (MB/MN/MT gộp chung toàn TT từ 2027; TT giữ riêng cho TEST)
        $tStmt = $pdo->prepare(
            "SELECT DISTINCT
                UPPER(SUBSTRING_INDEX(so_thong_bao_nop_tien, 'BP-', -1)) AS suffix,
                CAST(SUBSTRING_INDEX(so_thong_bao_nop_tien, '/', 1) AS UNSIGNED) AS seq_no
             FROM cnhq_fee_notices
             WHERE is_draft = 0
               AND so_thong_bao_nop_tien REGEXP '^[0-9]+/[0-9]{4}/BP-(MB|MN|MT|TT)$'
               AND CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(so_thong_bao_nop_tien, '/', 2), '/', -1) AS UNSIGNED) = :yr
             ORDER BY seq_no ASC"
        );
        $tStmt->execute([':yr' => $year]);
        $tbpGroups = [];
        foreach ($tStmt->fetchAll() as $r) {
            $suf = (string) $r['suffix'];
            $grp = $suf === 'TT' ? 'BP-TT (TEST)' : ($isUnified ? 'BP-Toàn TT' : ('BP-' . $suf));
            $tbpGroups[$grp][] = (int) $r['seq_no'];
        }
        $tbpGaps = [];
        foreach ($tbpGroups as $grp => $nums) {
            $uniqueSorted = array_values(array_unique($nums));
            sort($uniqueSorted, SORT_NUMERIC);
            $tbpGaps = array_merge($tbpGaps, $this->detectGaps('TBP', $grp, $year, $uniqueSorted));
        }

        return [
            'year' => $year,
            'mode' => $isUnified ? 'unified_center' : 'per_region',
            'dossier_gaps' => $dossierGaps,
            'gcn_gaps' => $gcnGaps,
            'tbp_gaps' => $tbpGaps,
            'total_gaps' => count($dossierGaps) + count($gcnGaps) + count($tbpGaps),
        ];
    }

    /**
     * @param array<int, int> $sortedNums
     * @return array<int, array<string, mixed>>
     */
    private function detectGaps(string $kind, string $group, int $year, array $sortedNums): array
    {
        $gaps = [];
        $count = count($sortedNums);
        for ($i = 1; $i < $count; $i++) {
            $prev = $sortedNums[$i - 1];
            $curr = $sortedNums[$i];
            if ($curr - $prev > 1) {
                $missingFrom = $prev + 1;
                $missingTo = $curr - 1;
                $gaps[] = [
                    'kind' => $kind,
                    'group' => $group,
                    'year' => $year,
                    'prev_no' => $prev,
                    'next_no' => $curr,
                    'missing_from' => $missingFrom,
                    'missing_to' => $missingTo,
                    'missing_count' => $curr - $prev - 1,
                ];
            }
        }
        return $gaps;
    }

    private function streamXlsx(string $binary, string $filename): void
    {
        http_response_code(200);
        header('Content-Type: application/vnd.openxmlformats-officedocument.spreadsheetml.sheet');
        header('Content-Disposition: attachment; filename="' . $filename . '"');
        header('Content-Length: ' . strlen($binary));
        echo $binary;
        exit;
    }
}
