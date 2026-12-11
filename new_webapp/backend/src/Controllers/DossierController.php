<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Policies\PolicyGuard;
use App\Services\AuditLogService;
use App\Services\AttachmentStorageService;
use App\Services\CertificateCodeService;
use App\Services\CommentLogService;
use App\Services\CounterService;
use App\Services\DocxTemplateService;
use App\Services\FeeCalculatorService;
use App\Services\MailerService;
use App\Services\NotificationService;
use App\Services\QrCodeService;
use App\Services\XlsxService;
use PDO;

/**
 * Controller trung tâm Giai đoạn 2:
 * - Danh sách hồ sơ, đếm theo trạng thái, lọc theo PolicyGuard (Data Scope)
 * - Tiếp nhận hồ sơ mới (cấp số nguyên tử CounterService FOR UPDATE) & Import Excel (dry_run + commit)
 * - Chi tiết hồ sơ 1-N (cnhq_dossiers + cnhq_products + qcvns + factories + pt7 + test_reports + comments + history)
 * - Cập nhật hồ sơ chung, tiếp nhận chính thức, Combo, thêm/sửa/copy/xóa SP, tính lại PPP/TL, xuất Phiếu nhận .docx
 */
final class DossierController
{
    /** @var array<int, string> */
    private const TERMINAL_STATUSES = ['Hoàn thành', 'Đã trả GCN', 'Không cấp GCN', 'HS cũ', 'Kết thúc xử lý', 'Hủy'];

    public function statusCounts(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');

        $sql = "SELECT p.trang_thai, COUNT(DISTINCT d.id) AS total_dossiers, COUNT(p.id) AS total_products
                FROM cnhq_dossiers d
                INNER JOIN cnhq_products p ON p.dossier_id = d.id
                WHERE {$scope['sql']}
                GROUP BY p.trang_thai
                ORDER BY total_dossiers DESC";

        $stmt = $pdo->prepare($sql);
        $stmt->execute($scope['params']);
        $rows = $stmt->fetchAll();

        $totalDossiersStmt = $pdo->prepare("SELECT COUNT(*) FROM cnhq_dossiers d WHERE {$scope['sql']}");
        $totalDossiersStmt->execute($scope['params']);
        $totalAll = (int) $totalDossiersStmt->fetchColumn();

        Response::ok([
            'total_all' => $totalAll,
            'by_status' => $rows,
        ]);
    }

    public function index(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');

        $q = trim((string) $request->input('q', ''));
        $trangThai = trim((string) $request->input('trang_thai', ''));
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));
        $pt = trim((string) $request->input('pt', ''));
        $overdueOnly = filter_var($request->input('overdue_only', false), FILTER_VALIDATE_BOOLEAN);
        $dueSoonOnly = filter_var($request->input('due_soon', false), FILTER_VALIDATE_BOOLEAN);
        $dateFrom = trim((string) $request->input('date_from', ''));
        $dateTo = trim((string) $request->input('date_to', ''));
        $assigned = strtolower(trim((string) $request->input('assigned', '')));
        $showCompleted = filter_var($request->input('show_completed', true), FILTER_VALIDATE_BOOLEAN);
        $page = max(1, (int) $request->input('page', 1));
        $perPage = max(10, min(100, (int) $request->input('per_page', 25)));
        $offset = ($page - 1) * $perPage;

        $where = [$scope['sql']];
        $params = $scope['params'];

        if ($q !== '') {
            $where[] = '(d.so_ho_so LIKE :q1 OR d.don_vi_de_nghi_cnhq_vn LIKE :q2 OR d.ma_so_dn LIKE :q3 OR d.nguoi_xu_ly LIKE :q4 OR EXISTS (SELECT 1 FROM cnhq_products p2 LEFT JOIN cnhq_certificates c2 ON c2.product_id = p2.id WHERE p2.dossier_id = d.id AND (p2.ky_hieu LIKE :q5 OR p2.ten_san_pham_vn LIKE :q6 OR c2.so_gcn LIKE :q7)))';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
            $params[':q3'] = $like;
            $params[':q4'] = $like;
            $params[':q5'] = $like;
            $params[':q6'] = $like;
            $params[':q7'] = $like;
        }
        if ($maI !== '' && in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
            $where[] = 'd.ma_i = :f_ma_i';
            $params[':f_ma_i'] = $maI;
        }
        if ($trangThai !== '') {
            // Hỗ trợ nhiều trạng thái phân tách bằng dấu phẩy (bấm từ Dashboard pipeline)
            $stList = array_values(array_filter(array_map('trim', explode(',', $trangThai)), static fn (string $s): bool => $s !== ''));
            $stPh = [];
            foreach ($stList as $i => $stv) {
                $k = ':f_tt_' . $i;
                $stPh[] = $k;
                $params[$k] = $stv;
            }
            if (!empty($stPh)) {
                $where[] = 'EXISTS (SELECT 1 FROM cnhq_products ps WHERE ps.dossier_id = d.id AND ps.trang_thai IN (' . implode(',', $stPh) . '))';
            }
        } elseif (!$showCompleted) {
            $in = [];
            foreach (self::TERMINAL_STATUSES as $idx => $st) {
                $k = ':term_' . $idx;
                $in[] = $k;
                $params[$k] = $st;
            }
            $where[] = 'EXISTS (SELECT 1 FROM cnhq_products ps WHERE ps.dossier_id = d.id AND ps.trang_thai NOT IN (' . implode(',', $in) . '))';
        }
        if ($pt !== '' && in_array($pt, ['1', '3', '5', '7'], true)) {
            $where[] = 'EXISTS (SELECT 1 FROM cnhq_products pp WHERE pp.dossier_id = d.id AND pp.phuong_thuc_chung_nhan = :f_pt)';
            $params[':f_pt'] = $pt;
        }
        if ($overdueOnly) {
            $where[] = 'd.deadline IS NOT NULL AND d.deadline < CURDATE() AND EXISTS (SELECT 1 FROM cnhq_products po WHERE po.dossier_id = d.id AND po.trang_thai NOT IN (\'Hoàn thành\',\'Đã trả GCN\',\'Hủy\',\'Dừng xử lý\',\'Đã nộp phí\',\'Chờ nộp phí\',\'Cấp GCN, cấp TBP\',\'Cấp GCN, không cấp TBP\',\'Không cấp GCN, cấp TBP\',\'Không cấp GCN, không cấp TBP\',\'Đã phê duyệt\',\'Không cấp GCN\',\'HS cũ\',\'Kết thúc xử lý\'))';
        }
        if ($dueSoonOnly) {
            $where[] = 'd.deadline IS NOT NULL AND d.deadline >= CURDATE() AND d.deadline <= DATE_ADD(CURDATE(), INTERVAL 2 DAY) AND EXISTS (SELECT 1 FROM cnhq_products pd WHERE pd.dossier_id = d.id AND pd.trang_thai NOT IN (\'Hoàn thành\',\'Đã trả GCN\',\'Hủy\',\'Dừng xử lý\',\'Đã nộp phí\',\'Chờ nộp phí\',\'Cấp GCN, cấp TBP\',\'Cấp GCN, không cấp TBP\',\'Không cấp GCN, cấp TBP\',\'Không cấp GCN, không cấp TBP\',\'Đã phê duyệt\',\'Không cấp GCN\',\'HS cũ\',\'Kết thúc xử lý\'))';
        }
        if ($dateFrom !== '' && $this->isValidDate($dateFrom)) {
            $where[] = 'COALESCE(d.ngay_dang_ky, DATE(d.created_at)) >= :f_date_from';
            $params[':f_date_from'] = $dateFrom;
        }
        if ($dateTo !== '' && $this->isValidDate($dateTo)) {
            $where[] = 'COALESCE(d.ngay_dang_ky, DATE(d.created_at)) <= :f_date_to';
            $params[':f_date_to'] = $dateTo;
        }
        if ($assigned === 'nxl') {
            $where[] = 'd.nguoi_xu_ly_id = :f_me_nxl';
            $params[':f_me_nxl'] = (int) (($request->user ?? [])['id'] ?? 0);
        } elseif ($assigned === 'ntd') {
            $where[] = 'd.nguoi_tham_dinh_id = :f_me_ntd';
            $params[':f_me_ntd'] = (int) (($request->user ?? [])['id'] ?? 0);
        }

        $whereSql = implode(' AND ', $where);

        $countStmt = $pdo->prepare("SELECT COUNT(*) FROM cnhq_dossiers d WHERE {$whereSql}");
        $countStmt->execute($params);
        $total = (int) $countStmt->fetchColumn();

        $hasOnlineSchema = false;
        try {
            $chkCol = $pdo->query("SHOW COLUMNS FROM cnhq_dossiers LIKE 'is_online_submission'");
            $hasOnlineSchema = $chkCol !== false && $chkCol->fetch() !== false;
        } catch (\Throwable) {
            $hasOnlineSchema = false;
        }
        $onlineSelect = $hasOnlineSchema
            ? 'd.is_online_submission, d.online_return_reason,
               (SELECT COUNT(*) FROM cnhq_dossier_attachments a WHERE a.dossier_id = d.id) AS attachment_count,'
            : '0 AS is_online_submission, NULL AS online_return_reason, 0 AS attachment_count,';

        $sql = "SELECT
                    d.id, d.so_ho_so, d.so_tbg, d.ma_i, d.ngay_dang_ky, d.ngay_tiep_nhan,
                    d.don_vi_de_nghi_cnhq_vn, d.ma_so_dn, d.hinhthuc_combo,
                    d.combo_hd, d.combo_dg, d.combo_so_hoa_don, d.combo_ngay_thu, d.loaihinh_dn_cnhq,
                    d.nguoi_tiep_nhan, d.nguoi_xu_ly_id, d.nguoi_xu_ly, d.nguoi_tham_dinh_id, d.nguoi_tham_dinh,
                    d.deadline, d.deadline_new, d.created_at, d.updated_at,
                    {$onlineSelect}
                    (SELECT COUNT(*) FROM cnhq_products p WHERE p.dossier_id = d.id) AS product_count,
                    (SELECT GROUP_CONCAT(DISTINCT p.trang_thai SEPARATOR ' | ') FROM cnhq_products p WHERE p.dossier_id = d.id) AS trang_thai_summary,
                    (SELECT GROUP_CONCAT(DISTINCT p.phuong_thuc_chung_nhan ORDER BY p.phuong_thuc_chung_nhan SEPARATOR ', ') FROM cnhq_products p WHERE p.dossier_id = d.id) AS methods_summary,
                    (SELECT GROUP_CONCAT(p.ky_hieu ORDER BY p.stt SEPARATOR '; ') FROM cnhq_products p WHERE p.dossier_id = d.id) AS ky_hieu_summary,
                    (SELECT GROUP_CONCAT(DISTINCT p.ten_san_pham_vn SEPARATOR '; ') FROM cnhq_products p WHERE p.dossier_id = d.id) AS ten_sp_summary,
                    (SELECT GROUP_CONCAT(DISTINCT fn.so_thong_bao_nop_tien SEPARATOR ', ') FROM cnhq_fee_notices fn WHERE fn.dossier_id = d.id AND fn.so_thong_bao_nop_tien IS NOT NULL) AS so_tbp_summary,
                    (SELECT COUNT(*) FROM cnhq_certificates c INNER JOIN cnhq_products p ON p.id = c.product_id WHERE p.dossier_id = d.id AND c.is_temp_gcn = 0) AS official_gcn_count,
                    (SELECT MIN(b.is_read) FROM cnhq_approval_batches b WHERE b.dossier_id = d.id) AS min_is_read
                FROM cnhq_dossiers d
                WHERE {$whereSql}
                ORDER BY d.id DESC
                LIMIT :lim OFFSET :off";

        $stmt = $pdo->prepare($sql);
        foreach ($params as $k => $v) {
            $stmt->bindValue($k, $v);
        }
        $stmt->bindValue(':lim', $perPage, PDO::PARAM_INT);
        $stmt->bindValue(':off', $offset, PDO::PARAM_INT);
        $stmt->execute();
        $items = $stmt->fetchAll();

        $today = date('Y-m-d');
        $warnDate = date('Y-m-d', strtotime('+2 days'));
        foreach ($items as &$it) {
            $it['id'] = (int) $it['id'];
            $it['product_count'] = (int) $it['product_count'];
            $it['official_gcn_count'] = (int) $it['official_gcn_count'];
            $it['is_unread'] = ($it['min_is_read'] !== null && (int) $it['min_is_read'] === 0);

            $statusStr = (string) ($it['trang_thai_summary'] ?? '');
            $isFinished = $this->isFinishedSummary($statusStr);
            $dl = $it['deadline'] ? (string) $it['deadline'] : null;

            if ($dl === null || $isFinished) {
                $it['deadline_state'] = 'normal';
            } elseif ($dl < $today) {
                $it['deadline_state'] = 'overdue';
            } elseif ($dl <= $warnDate) {
                $it['deadline_state'] = 'due_soon';
            } else {
                $it['deadline_state'] = 'on_track';
            }
        }
        unset($it);

        Response::ok([
            'items' => $items,
        ], [
            'page' => $page,
            'per_page' => $perPage,
            'total' => $total,
        ]);
    }

    public function intakeOptions(Request $request): void
    {
        $pdo = Database::pdo();

        $dn1 = $pdo->query(
            'SELECT id, don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn,
                    dia_chi_dang_ky_kinh_doanh, dia_chi_en, email_nhan_hoa_don, duyet, maquanly
             FROM tbldn1 ORDER BY don_vi_de_nghi_cnhq_vn ASC'
        )->fetchAll();

        $products = $pdo->query(
            'SELECT id, ten_san_pham_vn, ten_san_pham_en, ma_s, qcvn, duyet
             FROM tbltensp ORDER BY ten_san_pham_vn ASC'
        )->fetchAll();

        $qcvns = $pdo->query('SELECT id, qcvn, dongia, dongia2 FROM tblqcvn ORDER BY qcvn ASC')->fetchAll();
        $hsx = $pdo->query('SELECT id, hang_san_xuat_vn, hang_san_xuat_en, duyet FROM tblhsx1 ORDER BY hang_san_xuat_vn ASC')->fetchAll();
        $isos = $pdo->query(
            'SELECT id, so_gcn_iso_pt1, ngay_cap_iso_pt1, ngay_het_han_iso_pt1,
                    DATEDIFF(ngay_het_han_iso_pt1, CURDATE()) AS so_ngay_con_lai,
                    to_chuc_cap_iso_pt1, nha_may_san_xuat, dia_chi_noi_san_xuat, loai_chung_chi, duyet
             FROM tblchungchi ORDER BY so_gcn_iso_pt1 ASC'
        )->fetchAll();
        $labs = $pdo->query('SELECT id, ten_don_vi_do_kiem_vn, ten_don_vi_do_kiem_en, duyet FROM tbldvdk ORDER BY ten_don_vi_do_kiem_vn ASC')->fetchAll();
        $ttbs = $pdo->query('SELECT id, ttbs FROM tblttbs ORDER BY id ASC')->fetchAll();

        Response::ok([
            'enterprises' => $dn1,
            'products' => $products,
            'qcvns' => $qcvns,
            'manufacturers' => $hsx,
            'iso_certificates' => $isos,
            'labs' => $labs,
            'ttbs_templates' => $ttbs,
            'hsgom_options' => DocxTemplateService::HSGOM_OPTIONS,
        ]);
    }

    /**
     * Tiếp nhận hồ sơ mới: cấp số hồ sơ nguyên tử bằng CounterService (FOR UPDATE), tách nhiều ký hiệu theo ';'.
     */
    public function store(Request $request): void
    {
        $user = $request->user ?? [];
        $dnVn = trim((string) $request->input('don_vi_de_nghi_cnhq_vn', ''));
        $tenSpVn = trim((string) $request->input('ten_san_pham_vn', ''));
        $rawKyHieu = trim((string) $request->input('ds_ky_hieu', ''));
        $nguonGoc = trim((string) $request->input('nguon_goc_nhap_khau_sxtn', ''));
        $pt = trim((string) $request->input('phuong_thuc_chung_nhan', '3'));
        $ngayDk = trim((string) $request->input('ngay_dang_ky', date('Y-m-d')));

        if ($dnVn === '' || $tenSpVn === '' || $rawKyHieu === '' || $nguonGoc === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập đầy đủ Doanh nghiệp, Tên sản phẩm, Ký hiệu và Nguồn gốc.', 422);
        }
        if (!in_array($pt, ['1', '3', '5', '7'], true)) {
            Response::error('VALIDATION_ERROR', 'Phương thức chứng nhận không hợp lệ.', 422);
        }
        if (!$this->isValidDate($ngayDk)) {
            Response::error('VALIDATION_ERROR', 'Ngày đăng ký phải đúng định dạng YYYY-MM-DD.', 422);
        }

        $kyHieus = array_values(array_filter(array_map('trim', explode(';', $rawKyHieu)), static fn (string $k): bool => $k !== ''));
        if (empty($kyHieus)) {
            Response::error('VALIDATION_ERROR', 'Danh sách ký hiệu sản phẩm không được để trống.', 422);
        }

        $qcvnInput = $request->input('qcvn_list', []);
        $qcvnList = is_array($qcvnInput)
            ? array_values(array_filter(array_map(static fn ($x): string => trim((string) $x), $qcvnInput)))
            : CertificateCodeService::splitQcvn((string) $qcvnInput);

        $hinhthucCombo = trim((string) $request->input('hinhthuc_combo', 'Không Combo'));
        if (!in_array($hinhthucCombo, ['Không Combo', 'Combo 1 phần', 'Combo toàn phần'], true)) {
            $hinhthucCombo = 'Không Combo';
        }
        $comboPay = $this->parseOptionalComboFields($request, $hinhthucCombo);
        $capTbp = $hinhthucCombo === 'Combo toàn phần' ? 0 : 1;

        $maI = strtoupper(trim((string) $request->input('ma_i', (string) ($user['ma_i'] ?? 'A'))));
        if (!in_array($maI, ['A', 'B', 'C'], true)) {
            $maI = 'A';
        }
        $mien = match ($maI) {
            'B' => 'MN',
            'C' => 'MT',
            default => 'MB',
        };
        $year = (int) substr($ngayDk, 0, 4);
        $actorName = (string) ($user['hoten'] ?? '');
        $actorId = (int) ($user['id'] ?? 0);

        $created = Database::transaction(function (PDO $db) use (
            $request, $dnVn, $tenSpVn, $kyHieus, $nguonGoc, $pt, $ngayDk, $qcvnList,
            $hinhthucCombo, $comboPay, $capTbp, $maI, $mien, $year, $actorName, $actorId
        ): array {
            $counter = new CounterService($db);
            $soHoSo = $counter->nextDossierNumber($mien, $year);
            $soTbg = str_replace("{$year}/", "{$year}/BG-", $soHoSo);
            $qrcode = md5($soHoSo . $actorName);

            $insDossier = $db->prepare(
                'INSERT INTO cnhq_dossiers (
                    so_ho_so, so_tbg, ma_i, ngay_dang_ky, nguoi_tiep_nhan_id, nguoi_tiep_nhan,
                    hinh_thuc_nop_hs, loaihinh_dn_cnhq, tra_kq_tai, hinh_thuc_tra,
                    hinhthuc_combo, combo_hd, combo_dg, combo_so_hoa_don, combo_ngay_thu, qrcode, ghichu,
                    dn1_id, don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn,
                    dia_chi_dang_ky_kinh_doanh, dia_chi_en, email_nhan_hoa_don,
                    dn2_id, ten_don_vi_bao_phi, ma_so_dn_bao_phi, dia_chi_dkkd_don_vi_bao_phi, email_dvbp,
                    dn3_id, nguoi_lien_he, so_dien_thoai, email_nlh, cccd
                 ) VALUES (
                    :shs, :tbg, :ma_i, :ngay_dk, :ntn_id, :ntn,
                    :ht_nop, :lh_dn, :tra_tai, :ht_tra,
                    :combo, :c_hd, :c_dg, :c_shd, :c_nt, :qr, :ghichu,
                    :dn1_id, :dn_vn, :dn_en, :mst,
                    :dc_vn, :dc_en, :email_hd,
                    :dn2_id, :dvbp, :mst_bp, :dc_bp, :email_bp,
                    :dn3_id, :nlh, :sdt, :email_nlh, :cccd
                 )'
            );
            $insDossier->execute([
                ':shs' => $soHoSo,
                ':tbg' => $soTbg,
                ':ma_i' => $maI,
                ':ngay_dk' => $ngayDk,
                ':ntn_id' => $actorId > 0 ? $actorId : null,
                ':ntn' => $actorName,
                ':ht_nop' => trim((string) $request->input('hinh_thuc_nop_hs', 'Nộp HS trực tiếp')),
                ':lh_dn' => trim((string) $request->input('loaihinh_dn_cnhq', 'Chứng nhận mới')),
                ':tra_tai' => trim((string) $request->input('tra_kq_tai', "Trả KQ tại {$mien}")),
                ':ht_tra' => trim((string) $request->input('hinh_thuc_tra', 'Trả trực tiếp')),
                ':combo' => $hinhthucCombo,
                ':c_hd' => $comboPay['combo_hd'],
                ':c_dg' => $comboPay['combo_dg'],
                ':c_shd' => $comboPay['combo_so_hoa_don'],
                ':c_nt' => $comboPay['combo_ngay_thu'],
                ':qr' => $qrcode,
                ':ghichu' => $this->nullIfEmpty($request->input('ghichu')),
                ':dn1_id' => $this->nullableInt($request->input('dn1_id')),
                ':dn_vn' => $dnVn,
                ':dn_en' => $this->nullIfEmpty($request->input('don_vi_de_nghi_cnhq_en')),
                ':mst' => $this->nullIfEmpty($request->input('ma_so_dn')),
                ':dc_vn' => $this->nullIfEmpty($request->input('dia_chi_dang_ky_kinh_doanh')),
                ':dc_en' => $this->nullIfEmpty($request->input('dia_chi_en')),
                ':email_hd' => $this->nullIfEmpty($request->input('email_nhan_hoa_don')),
                ':dn2_id' => $this->nullableInt($request->input('dn2_id')),
                ':dvbp' => $this->nullIfEmpty($request->input('ten_don_vi_bao_phi')),
                ':mst_bp' => $this->nullIfEmpty($request->input('ma_so_dn_bao_phi')),
                ':dc_bp' => $this->nullIfEmpty($request->input('dia_chi_dkkd_don_vi_bao_phi')),
                ':email_bp' => $this->nullIfEmpty($request->input('email_dvbp')),
                ':dn3_id' => $this->nullableInt($request->input('dn3_id')),
                ':nlh' => $this->nullIfEmpty($request->input('nguoi_lien_he')),
                ':sdt' => $this->nullIfEmpty($request->input('so_dien_thoai')),
                ':email_nlh' => $this->nullIfEmpty($request->input('email_nlh')),
                ':cccd' => $this->nullIfEmpty($request->input('cccd')),
            ]);
            $dossierId = (int) $db->lastInsertId();

            // Địa chỉ đánh giá (nếu có) -> cnhq_evaluations
            $dcDg = $this->nullIfEmpty($request->input('dia_chi_danh_gia'));
            if ($dcDg !== null) {
                $db->prepare('INSERT INTO cnhq_evaluations (dossier_id, dia_chi_danh_gia) VALUES (:did, :dc)')
                    ->execute([':did' => $dossierId, ':dc' => $dcDg]);
            }

            $maS = strtoupper(trim((string) $request->input('ma_loai_hinh_s', 'A'))) ?: 'A';
            $ppp = CertificateCodeService::calculatePpp($db, $tenSpVn, $qcvnList);
            $tl = CertificateCodeService::calculateTl($pt, $nguonGoc, $dnVn, '', false);
            $ghiChuQcvn = CertificateCodeService::buildGhiChuQcvn($db, $qcvnList, $ngayDk);

            $productIds = [];
            $stt = 0;
            foreach ($kyHieus as $kh) {
                $stt++;
                $pid = $this->insertProductWithChildren($db, $dossierId, $stt, [
                    'tensp_id' => $this->nullableInt($request->input('tensp_id')),
                    'ten_san_pham_vn' => $tenSpVn,
                    'ten_san_pham_en' => $this->nullIfEmpty($request->input('ten_san_pham_en')),
                    'ky_hieu' => $kh,
                    'nhanhieu' => $this->nullIfEmpty($request->input('nhanhieu')),
                    'thong_tin_bo_sung' => $this->nullIfEmpty($request->input('thong_tin_bo_sung')),
                    'ma_hs' => $this->nullIfEmpty($request->input('ma_hs')),
                    'phuong_thuc_chung_nhan' => $pt,
                    'nguon_goc_nhap_khau_sxtn' => $nguonGoc,
                    'ma_loai_hinh_s' => $maS,
                    'ma_nhom_san_pham_ppp' => $ppp,
                    'ma_nguon_goc_tl' => $tl,
                    'qcvn_list' => $qcvnList,
                    'ghi_chu_qcvn' => $ghiChuQcvn,
                    'cap_tbp' => $capTbp,
                    'last_edit_by_id' => $actorId,
                    'last_edit' => $actorName,
                    'pt7_lot' => $pt === '7' ? [
                        'so_dang_ky_ktcl_pt7' => $this->nullIfEmpty($request->input('so_dang_ky_ktcl_pt7')),
                        'ngay_xac_nhan_dang_ky_ktcl_pt7' => $this->nullableDate($request->input('ngay_xac_nhan_dang_ky_ktcl_pt7')),
                        'so_luong_sp_cua_lo_hang_pt7' => $this->nullableInt($request->input('so_luong_sp_cua_lo_hang_pt7')),
                        'ghi_chu_thong_tin_lo_hang_pt7' => $this->nullIfEmpty($request->input('ghi_chu_thong_tin_lo_hang_pt7')),
                        'docs' => $this->extractSinglePt7Doc($request),
                    ] : null,
                ]);
                $productIds[] = $pid;
            }

            // Lịch sử trạng thái chuẩn hóa
            $this->recordStatusHistory($db, $dossierId, null, null, null, 'Đăng ký mới', 'CREATE', $actorId, $actorName, sprintf('Tiếp nhận hồ sơ gồm %d ký hiệu sản phẩm.', count($productIds)));
            AuditLogService::record($request, sprintf('Đăng ký mới hồ sơ %s (%d sản phẩm)', $soHoSo, count($productIds)), 'cnhq_dossiers', $db);

            return [
                'id' => $dossierId,
                'so_ho_so' => $soHoSo,
                'product_count' => count($productIds),
            ];
        });

        Response::ok($created, null, 201);
    }

    /**
     * Tải file Excel (.xlsx) mẫu để nhập hàng loạt hồ sơ CNHQ.
     */
    public function importExcelTemplate(Request $request): void
    {
        $headers = [
            'nhom_ho_so',
            'don_vi_de_nghi_cnhq_vn',
            'ma_so_dn',
            'ten_san_pham_vn',
            'ten_san_pham_en',
            'ky_hieu',
            'nhanhieu',
            'ma_hs',
            'phuong_thuc_chung_nhan',
            'nguon_goc_nhap_khau_sxtn',
            'quy_chuan_ky_thuat',
            'ngay_dang_ky',
            'ma_loai_hinh_s',
            'hang_san_xuat_vn',
            'nha_may_san_xuat',
            'dia_chi_noi_san_xuat',
            'loai_chung_chi',
            'so_gcn_iso_pt1',
            'ngay_cap_iso_pt1',
            'ngay_het_han_iso_pt1',
            'to_chuc_cap_iso_pt1',
            'so_ket_qua_do_kiem',
            'ngay_cap_ket_qua_do',
            'ten_don_vi_do_kiem_vn',
            'hinh_thuc_nop_hs',
            'loaihinh_dn_cnhq',
            'hinhthuc_combo',
            'nguoi_lien_he',
            'so_dien_thoai',
            'thong_tin_bo_sung',
            'so_dang_ky_ktcl_pt7',
            'ngay_xac_nhan_dang_ky_ktcl_pt7',
            'so_luong_sp_cua_lo_hang_pt7',
            'so_to_khai_hai_quan_pt7',
            'ngay_to_khai_hai_quan_pt7',
        ];

        $sampleRow = [
            'HS1',
            'Công ty TNHH Ví Dụ Việt Nam',
            '0101234567',
            'Thiết bị thu phát sóng vô tuyến cự ly ngắn',
            'Short Range Device',
            'MODEL-A1',
            'ACME',
            '8517.62.59',
            '3',
            'Nhập khẩu',
            'QCVN 54:2020/BTTTT, QCVN 112:2017/BTTTT',
            date('Y-m-d'),
            'A',
            'ACME Corp',
            'Nhà máy ACME Thâm Quyến',
            'Shenzhen, China',
            'ISO 9001:2015',
            'ISO-2025-001',
            '2025-01-15',
            '2028-01-14',
            'SGS',
            'KQ-2026-001',
            date('Y-m-d'),
            'Trung tâm Đo kiểm và Sửa chữa Thiết bị Viễn thông MobiFone',
            'Nộp HS trực tiếp',
            'Chứng nhận mới',
            'Không Combo',
            'Nguyễn Văn A',
            '0901234567',
            'Hoạt động trên băng tần 2.4GHz',
            '',
            '',
            '',
            '',
            '',
        ];

        $binary = XlsxService::buildXlsx($headers, [$sampleRow], 'Mau_Import_CNHQ');
        Response::download($binary, 'Mau_Import_Ho_So_CNHQ.xlsx', 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet');
    }

    /**
     * Upload file Excel (.xlsx) hoặc CSV/TSV để trích xuất thành danh sách dòng xem trước trước khi Dry-Run/Import.
     */
    public function parseImportFile(Request $request): void
    {
        $file = $_FILES['file'] ?? null;
        if (!is_array($file) || ($file['error'] ?? UPLOAD_ERR_NO_FILE) !== UPLOAD_ERR_OK) {
            Response::error('UPLOAD_ERROR', 'Vui lòng chọn file Excel (.xlsx) hoặc CSV hợp lệ để tải lên.', 422);
        }

        $tmpPath = (string) ($file['tmp_name'] ?? '');
        $origName = (string) ($file['name'] ?? 'upload');
        $size = (int) ($file['size'] ?? 0);
        if ($tmpPath === '' || !is_uploaded_file($tmpPath) && !is_file($tmpPath)) {
            Response::error('UPLOAD_ERROR', 'Không đọc được tệp tạm sau khi tải lên.', 422);
        }
        if ($size <= 0 || $size > 10 * 1024 * 1024) {
            Response::error('VALIDATION_ERROR', 'Dung lượng file phải lớn hơn 0 và không vượt quá 10 MB.', 422);
        }

        $ext = strtolower(pathinfo($origName, PATHINFO_EXTENSION));
        try {
            if ($ext === 'xlsx') {
                $parsed = XlsxService::parseXlsx($tmpPath);
            } elseif ($ext === 'xls') {
                Response::error(
                    'UNSUPPORTED_XLS',
                    'Định dạng Excel 97-2003 (.xls) cũ chưa hỗ trợ trực tiếp. Vui lòng mở file trong Excel rồi chọn Save As -> Excel Workbook (.xlsx).',
                    422
                );
            } elseif (in_array($ext, ['csv', 'tsv', 'txt'], true)) {
                $rawText = (string) file_get_contents($tmpPath);
                $parsed = $this->parseDelimitedTextServer($rawText);
            } else {
                Response::error('UNSUPPORTED_FILE', 'Chỉ hỗ trợ file Excel (.xlsx) hoặc (.csv, .tsv, .txt).', 422);
            }
        } catch (\Throwable $e) {
            Response::error('EXCEL_PARSE_ERROR', $e->getMessage(), 422);
        }

        $rows = $parsed['rows'] ?? [];
        if (empty($rows)) {
            Response::error('EMPTY_FILE', 'Không tìm thấy dòng dữ liệu nào bên dưới dòng tiêu đề trong file vừa chọn.', 422);
        }
        if (count($rows) > 500) {
            Response::error('VALIDATION_ERROR', sprintf('File có %d dòng, vượt quá giới hạn 500 dòng mỗi lần nạp.', count($rows)), 422);
        }

        Response::ok([
            'filename' => $origName,
            'headers' => $parsed['headers'] ?? [],
            'rows' => $rows,
            'total_rows' => count($rows),
        ]);
    }

    /**
     * Import hàng loạt từ dữ liệu Excel đã parse JSON trên Frontend (hỗ trợ cả file mẫu Web & file Excel VB.NET).
     * - dry_run = true: kiểm tra hợp lệ từng dòng đối chiếu danh mục (tbldn1, tbldn2, tbltensp, tblhsx1, tbldvdk) không ghi DB.
     * - dry_run = false: chỉ ghi DB khi 0 lỗi (transaction nguyên tử).
     */
    public function importExcel(Request $request): void
    {
        $rows = (array) $request->input('rows', []);
        $dryRun = filter_var($request->input('dry_run', true), FILTER_VALIDATE_BOOLEAN);
        $groupMode = trim((string) $request->input('group_mode', 'by_enterprise'));
        if (!in_array($groupMode, ['by_enterprise', 'single_dossier', 'per_row'], true)) {
            $groupMode = 'by_enterprise';
        }

        if (empty($rows) || count($rows) > 500) {
            Response::error('VALIDATION_ERROR', 'Danh sách import phải có từ 1 đến 500 dòng.', 422);
        }

        $pdo = Database::pdo();
        $dnMap = [];
        foreach ($pdo->query('SELECT id, don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn, dia_chi_dang_ky_kinh_doanh, dia_chi_en, email_nhan_hoa_don, duyet FROM tbldn1') as $r) {
            $dnMap[mb_strtolower(trim((string) $r['don_vi_de_nghi_cnhq_vn']), 'UTF-8')] = $r;
        }
        $spMap = [];
        foreach ($pdo->query('SELECT id, ten_san_pham_vn, ten_san_pham_en, ma_s, qcvn, duyet FROM tbltensp') as $r) {
            $spMap[mb_strtolower(trim((string) $r['ten_san_pham_vn']), 'UTF-8')] = $r;
        }
        $hsxMap = [];
        foreach ($pdo->query('SELECT id, hang_san_xuat_vn, hang_san_xuat_en FROM tblhsx1') as $r) {
            $hsxMap[mb_strtolower(trim((string) $r['hang_san_xuat_vn']), 'UTF-8')] = $r;
        }
        $dvdkMap = [];
        foreach ($pdo->query('SELECT id, ten_don_vi_do_kiem_vn, ten_don_vi_do_kiem_en FROM tbldvdk') as $r) {
            $dvdkMap[mb_strtolower(trim((string) $r['ten_don_vi_do_kiem_vn']), 'UTF-8')] = $r;
        }
        $ccMap = [];
        foreach ($pdo->query('SELECT id, so_gcn_iso_pt1, nha_may_san_xuat, dia_chi_noi_san_xuat, ngay_cap_iso_pt1, ngay_het_han_iso_pt1, to_chuc_cap_iso_pt1, loai_chung_chi FROM tblchungchi') as $r) {
            $ccKey = mb_strtolower(trim((string) ($r['so_gcn_iso_pt1'] ?? '')), 'UTF-8');
            if ($ccKey !== '') {
                $ccMap[$ccKey] = $r;
            }
        }

        $errors = [];
        $warnings = [];
        $validGroups = [];

        foreach ($rows as $idx => $raw) {
            if (!is_array($raw)) {
                continue;
            }
            $rowNo = $idx + 2; // Excel row index (row 1 là header)
            $dnVn = trim((string) ($raw['don_vi_de_nghi_cnhq_vn'] ?? ''));
            $spVn = trim((string) ($raw['ten_san_pham_vn'] ?? ''));
            $kyHieu = trim((string) ($raw['ky_hieu'] ?? ''));

            $ptRaw = trim((string) ($raw['phuong_thuc_chung_nhan'] ?? '3'));
            $pt = preg_replace('/^(?:pt|phương\s*thức)\s*/iu', '', $ptRaw) ?? $ptRaw;
            $pt = trim($pt) ?: '3';

            $nguonGoc = trim((string) ($raw['nguon_goc_nhap_khau_sxtn'] ?? '')) ?: 'Nhập khẩu';
            $rawNgayDk = trim((string) ($raw['ngay_dang_ky'] ?? ''));
            $ngayDk = $rawNgayDk === '' ? date('Y-m-d') : $this->normalizeImportDate($rawNgayDk);

            $maHs = trim((string) ($raw['ma_hs'] ?? ''));
            if (preg_match('/^\d{8}$/', $maHs) === 1) {
                $maHs = substr($maHs, 0, 4) . '.' . substr($maHs, 4, 2) . '.' . substr($maHs, 6, 2);
            }

            $rowErrors = [];
            if ($dnVn === '') {
                $rowErrors[] = 'Thiếu tên doanh nghiệp đề nghị CNHQ';
            }
            if ($spVn === '') {
                $rowErrors[] = 'Thiếu tên sản phẩm (VN)';
            }
            if ($kyHieu === '') {
                $rowErrors[] = 'Thiếu ký hiệu sản phẩm';
            }
            if (!in_array($pt, ['3', '7', '1', '5'], true)) {
                $rowErrors[] = "Phương thức '{$ptRaw}' không hợp lệ (chấp nhận 3 hoặc 7)";
            }
            if ($ngayDk === null || !$this->isValidDate($ngayDk)) {
                $rowErrors[] = "Ngày đăng ký '{$rawNgayDk}' sai định dạng (hỗ trợ YYYY-MM-DD hoặc DD/MM/YYYY)";
            }
            if ($maHs !== '' && !CertificateCodeService::validateHsCode($maHs)) {
                $rowErrors[] = "Mã HS '{$maHs}' sai định dạng XXXX.XX.XX";
            }

            // Chuẩn hóa các trường ngày phụ nếu có trong file Excel
            $pt7NgayDkKtcl = $this->normalizeImportDate(trim((string) ($raw['ngay_xac_nhan_dang_ky_ktcl_pt7'] ?? '')));
            if (trim((string) ($raw['ngay_xac_nhan_dang_ky_ktcl_pt7'] ?? '')) !== '' && $pt7NgayDkKtcl === null) {
                $rowErrors[] = "Ngày ĐK KTCL PT7 '" . $raw['ngay_xac_nhan_dang_ky_ktcl_pt7'] . "' không đúng định dạng ngày";
            }

            $dnMatch = $dnMap[mb_strtolower($dnVn, 'UTF-8')] ?? null;
            if ($dnVn !== '' && !$dnMatch) {
                $warnings[] = "Dòng {$rowNo}: Doanh nghiệp '{$dnVn}' chưa có trong Danh mục Doanh nghiệp.";
            } elseif ($dnMatch && $dnMatch['duyet'] !== 'Đã duyệt') {
                $warnings[] = "Dòng {$rowNo}: Doanh nghiệp '{$dnVn}' đang ở trạng thái 'Chưa duyệt'.";
            }

            $spMatch = $spMap[mb_strtolower($spVn, 'UTF-8')] ?? null;
            if ($spVn !== '' && !$spMatch) {
                $warnings[] = "Dòng {$rowNo}: Tên sản phẩm '{$spVn}' chưa có trong Danh mục Tên sản phẩm.";
            }

            $hsxVn = trim((string) ($raw['hang_san_xuat_vn'] ?? ''));
            $hsxMatch = $hsxVn !== '' ? ($hsxMap[mb_strtolower($hsxVn, 'UTF-8')] ?? null) : null;
            if ($hsxVn !== '' && !$hsxMatch) {
                $warnings[] = "Dòng {$rowNo}: Hãng sản xuất '{$hsxVn}' chưa có trong Danh mục Hãng sản xuất.";
            }

            $factories = $this->parseImportFactories($raw, $ccMap);
            $testReports = $this->parseImportTestReports($raw, $dvdkMap, $warnings, $rowNo);
            $pt7Docs = $this->parseImportPt7Docs($raw);

            if (!empty($rowErrors)) {
                $errors[] = ['row' => $rowNo, 'messages' => $rowErrors];
            } else {
                $explicitGrp = trim((string) ($raw['nhom_ho_so'] ?? ''));
                if ($explicitGrp !== '') {
                    $grpKey = 'GRP:' . $explicitGrp;
                } elseif ($groupMode === 'single_dossier') {
                    $grpKey = 'SINGLE_DOSSIER';
                } elseif ($groupMode === 'per_row') {
                    $grpKey = 'ROW_' . $rowNo;
                } else {
                    $grpKey = 'DN:' . mb_strtolower($dnVn, 'UTF-8');
                }

                $validGroups[$grpKey][] = [
                    'raw' => $raw,
                    'dn_match' => $dnMatch,
                    'sp_match' => $spMatch,
                    'hsx_match' => $hsxMatch,
                    'dn_vn' => $dnVn,
                    'sp_vn' => $spVn,
                    'ky_hieu' => $kyHieu,
                    'pt' => $pt,
                    'nguon_goc' => $nguonGoc,
                    'ngay_dk' => (string) $ngayDk,
                    'ma_hs' => $maHs,
                    'factories' => $factories,
                    'test_reports' => $testReports,
                    'pt7_ngay_dk_ktcl' => $pt7NgayDkKtcl,
                    'pt7_docs' => $pt7Docs,
                ];
            }
        }

        if ($dryRun || !empty($errors)) {
            Response::ok([
                'dry_run' => true,
                'can_import' => empty($errors),
                'total_rows' => count($rows),
                'dossiers_to_create' => count($validGroups),
                'errors' => $errors,
                'warnings' => $warnings,
            ]);
        }

        $user = $request->user ?? [];
        $maI = strtoupper(trim((string) ($user['ma_i'] ?? 'A')));
        $mien = match ($maI) {
            'B' => 'MN',
            'C' => 'MT',
            default => 'MB',
        };
        $actorId = (int) ($user['id'] ?? 0);
        $actorName = (string) ($user['hoten'] ?? '');

        $createdNumbers = Database::transaction(function (PDO $db) use ($request, $validGroups, $maI, $mien, $actorId, $actorName): array {
            $counter = new CounterService($db);
            $soHoSoCreated = [];

            foreach ($validGroups as $items) {
                $first = $items[0];
                $raw0 = $first['raw'];
                $dnMatch = $first['dn_match'];
                $year = (int) substr($first['ngay_dk'], 0, 4);
                $soHoSo = $counter->nextDossierNumber($mien, $year);
                $soTbg = str_replace("{$year}/", "{$year}/BG-", $soHoSo);

                $insD = $db->prepare(
                    'INSERT INTO cnhq_dossiers (
                        so_ho_so, so_tbg, ma_i, ngay_dang_ky, nguoi_tiep_nhan_id, nguoi_tiep_nhan,
                        hinh_thuc_nop_hs, loaihinh_dn_cnhq, tra_kq_tai, hinh_thuc_tra, hinhthuc_combo, qrcode,
                        dn1_id, don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn,
                        dia_chi_dang_ky_kinh_doanh, dia_chi_en, email_nhan_hoa_don,
                        ten_don_vi_bao_phi, ma_so_dn_bao_phi, nguoi_lien_he, so_dien_thoai
                     ) VALUES (
                        :shs, :tbg, :ma_i, :ngay_dk, :ntn_id, :ntn,
                        :ht_nop, :lh_dn, :tra_tai, :ht_tra, :combo, :qr,
                        :dn1_id, :dn_vn, :dn_en, :mst,
                        :dc_vn, :dc_en, :email_hd,
                        :dvbp, :mst_bp, :nlh, :sdt
                     )'
                );
                $insD->execute([
                    ':shs' => $soHoSo,
                    ':tbg' => $soTbg,
                    ':ma_i' => $maI,
                    ':ngay_dk' => $first['ngay_dk'],
                    ':ntn_id' => $actorId > 0 ? $actorId : null,
                    ':ntn' => $actorName,
                    ':ht_nop' => trim((string) ($raw0['hinh_thuc_nop_hs'] ?? 'Nộp HS trực tiếp')),
                    ':lh_dn' => trim((string) ($raw0['loaihinh_dn_cnhq'] ?? 'Chứng nhận mới')),
                    ':tra_tai' => trim((string) ($raw0['tra_kq_tai'] ?? "Trả KQ tại {$mien}")),
                    ':ht_tra' => trim((string) ($raw0['hinh_thuc_tra'] ?? 'Trả trực tiếp')),
                    ':combo' => trim((string) ($raw0['hinhthuc_combo'] ?? 'Không Combo')),
                    ':qr' => md5($soHoSo . $actorName),
                    ':dn1_id' => $dnMatch ? (int) $dnMatch['id'] : null,
                    ':dn_vn' => $first['dn_vn'],
                    ':dn_en' => $this->nullIfEmpty($raw0['don_vi_de_nghi_cnhq_en'] ?? ($dnMatch['don_vi_de_nghi_cnhq_en'] ?? null)),
                    ':mst' => $this->nullIfEmpty($raw0['ma_so_dn'] ?? ($dnMatch['ma_so_dn'] ?? null)),
                    ':dc_vn' => $this->nullIfEmpty($raw0['dia_chi_dang_ky_kinh_doanh'] ?? ($dnMatch['dia_chi_dang_ky_kinh_doanh'] ?? null)),
                    ':dc_en' => $this->nullIfEmpty($raw0['dia_chi_en'] ?? ($dnMatch['dia_chi_en'] ?? null)),
                    ':email_hd' => $this->nullIfEmpty($raw0['email_nhan_hoa_don'] ?? ($dnMatch['email_nhan_hoa_don'] ?? null)),
                    ':dvbp' => $this->nullIfEmpty($raw0['ten_don_vi_bao_phi'] ?? $first['dn_vn']),
                    ':mst_bp' => $this->nullIfEmpty($raw0['ma_so_dn_bao_phi'] ?? ($dnMatch['ma_so_dn'] ?? null)),
                    ':nlh' => $this->nullIfEmpty($raw0['nguoi_lien_he'] ?? null),
                    ':sdt' => $this->nullIfEmpty($raw0['so_dien_thoai'] ?? null),
                ]);
                $dossierId = (int) $db->lastInsertId();

                $stt = 0;
                foreach ($items as $item) {
                    $stt++;
                    $raw = $item['raw'];
                    $spMatch = $item['sp_match'];
                    $hsxMatch = $item['hsx_match'] ?? null;
                    $qcvnList = CertificateCodeService::splitQcvn((string) ($raw['quy_chuan_ky_thuat'] ?? ($spMatch['qcvn'] ?? '')));
                    $rawMaS = trim((string) ($raw['ma_loai_hinh_s'] ?? ($spMatch['ma_s'] ?? 'A')));
                    if (mb_strtolower($rawMaS, 'UTF-8') === 'bắt buộc') {
                        $rawMaS = 'A';
                    } elseif (mb_strtolower($rawMaS, 'UTF-8') === 'tự nguyện') {
                        $rawMaS = 'B';
                    }
                    $maS = strtoupper($rawMaS) ?: 'A';
                    $ppp = CertificateCodeService::calculatePpp($db, $item['sp_vn'], $qcvnList);
                    $tl = CertificateCodeService::calculateTl($item['pt'], $item['nguon_goc'], $item['dn_vn'], '', false);
                    $ghiChuQcvn = $this->nullIfEmpty($raw['ghi_chu_qcvn'] ?? null)
                        ?? CertificateCodeService::buildGhiChuQcvn($db, $qcvnList, $item['ngay_dk']);

                    $this->insertProductWithChildren($db, $dossierId, $stt, [
                        'tensp_id' => $spMatch ? (int) $spMatch['id'] : null,
                        'ten_san_pham_vn' => $item['sp_vn'],
                        'ten_san_pham_en' => $this->nullIfEmpty($raw['ten_san_pham_en'] ?? ($spMatch['ten_san_pham_en'] ?? null)),
                        'ky_hieu' => $item['ky_hieu'],
                        'nhanhieu' => $this->nullIfEmpty($raw['nhanhieu'] ?? null),
                        'thong_tin_bo_sung' => $this->nullIfEmpty($raw['thong_tin_bo_sung'] ?? null),
                        'ma_hs' => $this->nullIfEmpty($item['ma_hs']),
                        'hsx_id' => $hsxMatch ? (int) $hsxMatch['id'] : null,
                        'hang_san_xuat_vn' => $this->nullIfEmpty($raw['hang_san_xuat_vn'] ?? ($hsxMatch['hang_san_xuat_vn'] ?? null)),
                        'hang_san_xuat_en' => $this->nullIfEmpty($raw['hang_san_xuat_en'] ?? ($hsxMatch['hang_san_xuat_en'] ?? null)),
                        'phuong_thuc_chung_nhan' => $item['pt'],
                        'nguon_goc_nhap_khau_sxtn' => $item['nguon_goc'],
                        'ma_loai_hinh_s' => $maS,
                        'ma_nhom_san_pham_ppp' => $ppp,
                        'ma_nguon_goc_tl' => $tl,
                        'qcvn_list' => $qcvnList,
                        'ghi_chu_qcvn' => $ghiChuQcvn,
                        'cap_tbp' => trim((string) ($raw0['hinhthuc_combo'] ?? 'Không Combo')) === 'Combo toàn phần' ? 0 : 1,
                        'last_edit_by_id' => $actorId,
                        'last_edit' => $actorName,
                        'factories' => $item['factories'] ?? [],
                        'test_reports' => $item['test_reports'] ?? [],
                        'pt7_lot' => $item['pt'] === '7' ? [
                            'so_dang_ky_ktcl_pt7' => $this->nullIfEmpty($raw['so_dang_ky_ktcl_pt7'] ?? null),
                            'ngay_xac_nhan_dang_ky_ktcl_pt7' => $item['pt7_ngay_dk_ktcl'] ?? null,
                            'so_luong_sp_cua_lo_hang_pt7' => $this->nullableInt($raw['so_luong_sp_cua_lo_hang_pt7'] ?? null),
                            'ghi_chu_thong_tin_lo_hang_pt7' => $this->nullIfEmpty($raw['ghi_chu_thong_tin_lo_hang_pt7'] ?? null),
                            'docs' => $item['pt7_docs'] ?? [],
                        ] : null,
                    ]);
                }

                $this->recordStatusHistory($db, $dossierId, null, null, null, 'Đăng ký mới', 'IMPORT_EXCEL', $actorId, $actorName, "Import Excel ({$stt} sản phẩm)");
                $soHoSoCreated[] = $soHoSo;
            }

            AuditLogService::record($request, sprintf('Import Excel thành công %d hồ sơ: %s', count($soHoSoCreated), implode(', ', array_slice($soHoSoCreated, 0, 10))), 'cnhq_dossiers', $db);
            return $soHoSoCreated;
        });

        Response::ok([
            'dry_run' => false,
            'created_count' => count($createdNumbers),
            'created_dossiers' => $createdNumbers,
            'message' => sprintf('Đã import thành công %d hồ sơ mới.', count($createdNumbers)),
        ], null, 201);
    }

    public function show(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        // Tự động chuyển các trạng thái bắt đầu bằng "Chờ ..." -> "Đang ..." & set is_read = 1 khi đúng vai trò phụ trách mở HS
        $this->autoTransitionWaitingOnAccess($pdo, $dossier, $request->user ?? []);

        // 1. Products
        $pStmt = $pdo->prepare('SELECT * FROM cnhq_products WHERE dossier_id = :did ORDER BY stt ASC, id ASC');
        $pStmt->execute([':did' => $id]);
        $products = $pStmt->fetchAll();

        $productIds = array_map(static fn (array $r): int => (int) $r['id'], $products);
        $qcvnByProd = [];
        $facByProd = [];
        $pt7ByProd = [];
        $pt7DocsByLot = [];
        $testByProd = [];
        $certByProd = [];

        if (!empty($productIds)) {
            $in = implode(',', array_fill(0, count($productIds), '?'));

            $sQ = $pdo->prepare("SELECT * FROM cnhq_product_qcvns WHERE product_id IN ({$in}) ORDER BY sort_order ASC, id ASC");
            $sQ->execute($productIds);
            foreach ($sQ->fetchAll() as $r) {
                $qcvnByProd[(int) $r['product_id']][] = $r;
            }

            $sF = $pdo->prepare("SELECT * FROM cnhq_product_factories WHERE product_id IN ({$in}) ORDER BY sort_order ASC, id ASC");
            $sF->execute($productIds);
            foreach ($sF->fetchAll() as $r) {
                $facByProd[(int) $r['product_id']][] = $r;
            }

            $sL = $pdo->prepare("SELECT * FROM cnhq_product_pt7_lots WHERE product_id IN ({$in})");
            $sL->execute($productIds);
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

            $sT = $pdo->prepare("SELECT * FROM cnhq_product_test_reports WHERE product_id IN ({$in}) ORDER BY sort_order ASC, id ASC");
            $sT->execute($productIds);
            foreach ($sT->fetchAll() as $r) {
                $testByProd[(int) $r['product_id']][] = $r;
            }

            $sC = $pdo->prepare("SELECT * FROM cnhq_certificates WHERE product_id IN ({$in})");
            $sC->execute($productIds);
            foreach ($sC->fetchAll() as $r) {
                $certByProd[(int) $r['product_id']] = $r;
            }
        }

        foreach ($products as &$p) {
            $pid = (int) $p['id'];
            $p['id'] = $pid;
            $p['cap_gcn'] = (bool) $p['cap_gcn'];
            $p['cap_tbp'] = (bool) $p['cap_tbp'];
            $p['qcvns'] = $qcvnByProd[$pid] ?? [];
            $p['factories'] = $facByProd[$pid] ?? [];
            $lot = $pt7ByProd[$pid] ?? null;
            if ($lot !== null) {
                $lot['docs'] = $pt7DocsByLot[(int) $lot['id']] ?? [];
            }
            $p['pt7_lot'] = $lot;
            $p['test_reports'] = $testByProd[$pid] ?? [];
            $p['certificate'] = $certByProd[$pid] ?? null;
        }
        unset($p);

        // 2. Batches, Evaluations, Fee Notices, Comments, Status History
        $batchesStmt = $pdo->prepare('SELECT * FROM cnhq_approval_batches WHERE dossier_id = :did ORDER BY id DESC');
        $batchesStmt->execute([':did' => $id]);

        $evalStmt = $pdo->prepare('SELECT * FROM cnhq_evaluations WHERE dossier_id = :did ORDER BY id DESC');
        $evalStmt->execute([':did' => $id]);

        $feeStmt = $pdo->prepare('SELECT * FROM cnhq_fee_notices WHERE dossier_id = :did ORDER BY id DESC');
        $feeStmt->execute([':did' => $id]);

        $cmtStmt = $pdo->prepare(
            'SELECT id, dossier_id, so_ho_so, idtn, nguoi_y_kien, trang_thai_xl, y_kien, ghi_chu, created
             FROM cnhq_comments
             WHERE dossier_id = :did
             ORDER BY id DESC'
        );
        $cmtStmt->execute([':did' => $id]);
        $allComments = $cmtStmt->fetchAll();

        $commentsInternal = [];
        $commentsExternal = [];
        foreach ($allComments as $c) {
            if ((int) $c['trang_thai_xl'] === 1) {
                $commentsExternal[] = $c;
            } else {
                $commentsInternal[] = $c;
            }
        }

        $histStmt = $pdo->prepare('SELECT * FROM cnhq_status_history WHERE dossier_id = :did ORDER BY id DESC LIMIT 200');
        $histStmt->execute([':did' => $id]);

        $quymoOptions = [];
        try {
            $quymoOptions = $pdo->query('SELECT id, quymo, dongia FROM tblpt5 ORDER BY id ASC')->fetchAll();
            if (empty($dossier['quymo']) && !empty($dossier['dn1_id'])) {
                $qmStmt = $pdo->prepare('SELECT quymo FROM tbldn1 WHERE id = :id LIMIT 1');
                $qmStmt->execute([':id' => (int) $dossier['dn1_id']]);
                $epQm = trim((string) ($qmStmt->fetchColumn() ?: ''));
                if ($epQm !== '') {
                    $dossier['quymo'] = $epQm;
                }
            }
        } catch (\Throwable) {
        }

        $editCheck = $this->evaluateEditDetailAccess($dossier, $products, $request->user ?? []);

        $attachments = [];
        $attachmentsTotalBytes = 0;
        $maxAttachBytes = 150 * 1024 * 1024;
        try {
            $attStmt = $pdo->prepare(
                'SELECT id, original_name, file_ext, mime_type, file_size, storage_driver, uploaded_by_type, doc_category, created_at
                 FROM cnhq_dossier_attachments
                 WHERE dossier_id = :did
                 ORDER BY id ASC'
            );
            $attStmt->execute([':did' => $id]);
            $attachments = $attStmt->fetchAll();
            foreach ($attachments as &$att) {
                $att['id'] = (int) $att['id'];
                $att['file_size'] = (int) $att['file_size'];
                $attachmentsTotalBytes += $att['file_size'];
            }
            unset($att);
            $maxAttachBytes = AttachmentStorageService::loadConfig($pdo)['max_total_bytes'];
        } catch (\Throwable) {
        }

        Response::ok([
            'dossier' => $dossier,
            'products' => $products,
            'batches' => $batchesStmt->fetchAll(),
            'evaluations' => $evalStmt->fetchAll(),
            'fee_notices' => $feeStmt->fetchAll(),
            'comments_internal' => $commentsInternal,
            'comments_external' => $commentsExternal,
            'history' => $histStmt->fetchAll(),
            'attachments' => $attachments,
            'attachments_total_bytes' => $attachmentsTotalBytes,
            'attachments_max_bytes' => $maxAttachBytes,
            'hsgom_options' => DocxTemplateService::HSGOM_OPTIONS,
            'quymo_options' => $quymoOptions,
            'can_edit_detail' => $editCheck['allowed'],
            'edit_lock_reason' => $editCheck['reason'],
        ]);
    }

    /**
     * Cập nhật thông tin chung hồ sơ (cnhq_dossiers) — tự động nhất quán 100% cho toàn bộ sản phẩm trong hồ sơ.
     */
    public function update(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);
        $this->assertCanEditDossierDetail($pdo, $dossier, $request->user ?? []);

        $dnVn = trim((string) $request->input('don_vi_de_nghi_cnhq_vn', (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? '')));
        if ($dnVn === '') {
            Response::error('VALIDATION_ERROR', 'Tên doanh nghiệp đề nghị CNHQ là bắt buộc.', 422);
        }

        $hsgomVal = $request->input('hsgom', $dossier['hsgom'] ?? '');
        if (is_array($hsgomVal)) {
            $hsgomStr = implode(',', array_values(array_filter(array_map('trim', $hsgomVal))));
        } else {
            $hsgomStr = trim((string) $hsgomVal);
        }

        $actorName = (string) ($request->user['hoten'] ?? '');
        $actorId = (int) ($request->user['id'] ?? 0);
        $currentCombo = (string) ($dossier['hinhthuc_combo'] ?? 'Không Combo');
        $comboPay = $this->parseOptionalComboFields($request, $currentCombo, $dossier);

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $dnVn, $hsgomStr, $comboPay, $actorName, $actorId): void {
            $stmt = $db->prepare(
                'UPDATE cnhq_dossiers SET
                    hinh_thuc_nop_hs = :ht_nop,
                    loaihinh_dn_cnhq = :lh_dn,
                    hsgom = :hsgom,
                    tra_kq_tai = :tra_tai,
                    hinh_thuc_tra = :ht_tra,
                    combo_hd = :c_hd,
                    combo_dg = :c_dg,
                    combo_so_hoa_don = :c_shd,
                    combo_ngay_thu = :c_nt,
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
                    cccd = :cccd
                 WHERE id = :id'
            );
            $stmt->execute([
                ':ht_nop' => trim((string) $request->input('hinh_thuc_nop_hs', (string) ($dossier['hinh_thuc_nop_hs'] ?? 'Trực tiếp'))),
                ':lh_dn' => $this->nullIfEmpty($request->input('loaihinh_dn_cnhq', $dossier['loaihinh_dn_cnhq'] ?? null)),
                ':hsgom' => $hsgomStr !== '' ? $hsgomStr : null,
                ':tra_tai' => $this->nullIfEmpty($request->input('tra_kq_tai', $dossier['tra_kq_tai'] ?? null)),
                ':ht_tra' => $this->nullIfEmpty($request->input('hinh_thuc_tra', $dossier['hinh_thuc_tra'] ?? null)),
                ':c_hd' => $comboPay['combo_hd'],
                ':c_dg' => $comboPay['combo_dg'],
                ':c_shd' => $comboPay['combo_so_hoa_don'],
                ':c_nt' => $comboPay['combo_ngay_thu'],
                ':ghichu' => $this->nullIfEmpty($request->input('ghichu', $dossier['ghichu'] ?? null)),
                ':dn1_id' => $this->nullableInt($request->input('dn1_id', $dossier['dn1_id'] ?? null)),
                ':dn_vn' => $dnVn,
                ':dn_en' => $this->nullIfEmpty($request->input('don_vi_de_nghi_cnhq_en', $dossier['don_vi_de_nghi_cnhq_en'] ?? null)),
                ':mst' => $this->nullIfEmpty($request->input('ma_so_dn', $dossier['ma_so_dn'] ?? null)),
                ':quymo' => $this->nullIfEmpty($request->input('quymo', $dossier['quymo'] ?? null)),
                ':dc_vn' => $this->nullIfEmpty($request->input('dia_chi_dang_ky_kinh_doanh', $dossier['dia_chi_dang_ky_kinh_doanh'] ?? null)),
                ':dc_en' => $this->nullIfEmpty($request->input('dia_chi_en', $dossier['dia_chi_en'] ?? null)),
                ':email_hd' => $this->nullIfEmpty($request->input('email_nhan_hoa_don', $dossier['email_nhan_hoa_don'] ?? null)),
                ':dn2_id' => $this->nullableInt($request->input('dn2_id', $dossier['dn2_id'] ?? null)),
                ':dvbp' => $this->nullIfEmpty($request->input('ten_don_vi_bao_phi', $dossier['ten_don_vi_bao_phi'] ?? null)),
                ':mst_bp' => $this->nullIfEmpty($request->input('ma_so_dn_bao_phi', $dossier['ma_so_dn_bao_phi'] ?? null)),
                ':dc_bp' => $this->nullIfEmpty($request->input('dia_chi_dkkd_don_vi_bao_phi', $dossier['dia_chi_dkkd_don_vi_bao_phi'] ?? null)),
                ':email_bp' => $this->nullIfEmpty($request->input('email_dvbp', $dossier['email_dvbp'] ?? null)),
                ':dn3_id' => $this->nullableInt($request->input('dn3_id', $dossier['dn3_id'] ?? null)),
                ':nlh' => $this->nullIfEmpty($request->input('nguoi_lien_he', $dossier['nguoi_lien_he'] ?? null)),
                ':sdt' => $this->nullIfEmpty($request->input('so_dien_thoai', $dossier['so_dien_thoai'] ?? null)),
                ':email_nlh' => $this->nullIfEmpty($request->input('email_nlh', $dossier['email_nlh'] ?? null)),
                ':cccd' => $this->nullIfEmpty($request->input('cccd', $dossier['cccd'] ?? null)),
                ':id' => $id,
            ]);

            $dn1IdFinal = $this->nullableInt($request->input('dn1_id', $dossier['dn1_id'] ?? null));
            $quymoFinal = $this->nullIfEmpty($request->input('quymo', $dossier['quymo'] ?? null));
            if ($dn1IdFinal !== null && $quymoFinal !== null) {
                try {
                    $db->prepare('UPDATE tbldn1 SET quymo = :qm WHERE id = :did')
                        ->execute([':did' => $dn1IdFinal, ':qm' => $quymoFinal]);
                } catch (\Throwable) {
                }
            }

            // Cập nhật last_edit của các sản phẩm đang xử lý trong hồ sơ
            $db->prepare('UPDATE cnhq_products SET last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did')
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);

            AuditLogService::record($request, sprintf('Cập nhật thông tin chung hồ sơ %s', (string) $dossier['so_ho_so']), 'cnhq_dossiers', $db);
        });

        Response::ok(['message' => 'Đã lưu thông tin chung hồ sơ thành công.']);
    }

    public function destroy(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $stStmt = $pdo->prepare('SELECT DISTINCT trang_thai FROM cnhq_products WHERE dossier_id = :did');
        $stStmt->execute([':did' => $id]);
        $statuses = $stStmt->fetchAll(PDO::FETCH_COLUMN);
        foreach ($statuses as $st) {
            PolicyGuard::assertWorkflowTransition((string) $st, ['Đăng ký mới'], 'Xóa hồ sơ');
        }

        Database::transaction(static function (PDO $db) use ($request, $id, $dossier): void {
            // cnhq_comments & cnhq_sampling_items tự xóa theo ON DELETE CASCADE của cnhq_dossiers
            $db->prepare('DELETE FROM cnhq_dossiers WHERE id = :id')->execute([':id' => $id]);
            AuditLogService::record($request, sprintf('Xóa hồ sơ đăng ký mới: %s', (string) $dossier['so_ho_so']), 'cnhq_dossiers', $db);
        });

        Response::ok(['message' => 'Đã xóa hồ sơ đăng ký mới.']);
    }

    public function receive(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $stStmt = $pdo->prepare('SELECT DISTINCT trang_thai FROM cnhq_products WHERE dossier_id = :did');
        $stStmt->execute([':did' => $id]);
        $statuses = $stStmt->fetchAll(PDO::FETCH_COLUMN);
        if (empty($statuses)) {
            Response::error('EMPTY_DOSSIER', 'Hồ sơ chưa có sản phẩm nào.', 422);
        }
        foreach ($statuses as $st) {
            PolicyGuard::assertWorkflowTransition((string) $st, ['Đăng ký mới', 'KH đăng ký mới', 'Chờ bổ sung hồ sơ'], 'Tiếp nhận chính thức');
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');
        $wasOnline = ((int) ($dossier['is_online_submission'] ?? 0) === 1) || str_starts_with((string) ($dossier['so_ho_so'] ?? ''), 'ONL-');
        $prevStatus = (string) ($statuses[0] ?? 'Đăng ký mới');

        $newCombo = trim((string) $request->input('hinhthuc_combo', (string) ($dossier['hinhthuc_combo'] ?? 'Không Combo')));
        if (!in_array($newCombo, ['Không Combo', 'Combo 1 phần', 'Combo toàn phần'], true)) {
            $newCombo = (string) ($dossier['hinhthuc_combo'] ?? 'Không Combo');
        }
        $comboPay = $this->parseOptionalComboFields($request, $newCombo, $dossier);
        $capTbp = $newCombo === 'Combo toàn phần' ? 0 : 1;

        $receiveResult = Database::transaction(function (PDO $db) use ($request, $id, $dossier, $actorId, $actorName, $wasOnline, $prevStatus, $newCombo, $comboPay, $capTbp): array {
            $officialNo = (string) $dossier['so_ho_so'];
            if ($wasOnline && str_starts_with($officialNo, 'ONL-')) {
                $maI = strtoupper(trim((string) ($dossier['ma_i'] ?? 'A')));
                $mien = match ($maI) {
                    'B' => 'MN',
                    'C' => 'MT',
                    default => 'MB',
                };
                $year = (int) date('Y');
                $counter = new CounterService($db);
                $officialNo = $counter->nextDossierNumber($mien, $year);
                $soTbg = str_replace("{$year}/", "{$year}/BG-", $officialNo);
                $qrcode = md5($officialNo . $actorName);

                $db->prepare(
                    'UPDATE cnhq_dossiers
                     SET so_ho_so = :shs,
                         so_tbg = :tbg,
                         qrcode = :qr,
                         ngay_dang_ky = COALESCE(ngay_dang_ky, CURDATE()),
                         ngay_tiep_nhan = CURDATE(),
                         nguoi_tiep_nhan_id = :ntn_id,
                         nguoi_tiep_nhan = :ntn,
                         hinhthuc_combo = :combo,
                         combo_hd = :c_hd,
                         combo_dg = :c_dg,
                         combo_so_hoa_don = :c_shd,
                         combo_ngay_thu = :c_nt,
                         online_return_reason = NULL
                     WHERE id = :id'
                )->execute([
                    ':shs' => $officialNo,
                    ':tbg' => $soTbg,
                    ':qr' => $qrcode,
                    ':ntn_id' => $actorId > 0 ? $actorId : null,
                    ':ntn' => $actorName,
                    ':combo' => $newCombo,
                    ':c_hd' => $comboPay['combo_hd'],
                    ':c_dg' => $comboPay['combo_dg'],
                    ':c_shd' => $comboPay['combo_so_hoa_don'],
                    ':c_nt' => $comboPay['combo_ngay_thu'],
                    ':id' => $id,
                ]);
                $db->prepare('UPDATE cnhq_comments SET so_ho_so = :shs WHERE dossier_id = :did')
                    ->execute([':shs' => $officialNo, ':did' => $id]);
            } else {
                $db->prepare(
                    'UPDATE cnhq_dossiers
                     SET ngay_tiep_nhan = CURDATE(),
                         hinhthuc_combo = :combo,
                         combo_hd = :c_hd,
                         combo_dg = :c_dg,
                         combo_so_hoa_don = :c_shd,
                         combo_ngay_thu = :c_nt
                     WHERE id = :id'
                )->execute([
                    ':combo' => $newCombo,
                    ':c_hd' => $comboPay['combo_hd'],
                    ':c_dg' => $comboPay['combo_dg'],
                    ':c_shd' => $comboPay['combo_so_hoa_don'],
                    ':c_nt' => $comboPay['combo_ngay_thu'],
                    ':id' => $id,
                ]);
            }

            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Chờ phân công', cap_tbp = :tbp, last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did")
                ->execute([':tbp' => $capTbp, ':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);

            $this->recordStatusHistory($db, $id, null, null, $prevStatus, 'Chờ phân công', 'RECEIVE', $actorId, $actorName, $wasOnline ? "Tiếp nhận hồ sơ Online & cấp số chính thức {$officialNo}" : 'Xác nhận tiếp nhận hồ sơ chính thức');
            AuditLogService::record($request, sprintf('Tiếp nhận chính thức hồ sơ %s -> Chờ phân công', $officialNo), 'cnhq_dossiers', $db);
            $leaders = NotificationService::findRegionLeaders($db, (string) ($dossier['ma_i'] ?? 'A'), false);
            NotificationService::notifyUsers(
                $db,
                $leaders,
                'DOSSIER_RECEIVED',
                "Hồ sơ mới chờ phân công: {$officialNo}",
                "{$actorName} đã tiếp nhận chính thức hồ sơ {$officialNo} ({$dossier['don_vi_de_nghi_cnhq_vn']}).",
                $id,
                $officialNo,
                "/dossiers/{$id}",
                'dossier',
                $actorId,
                $actorName
            );

            return ['so_ho_so' => $officialNo];
        });

        if ($wasOnline && !empty($receiveResult['so_ho_so'])) {
            AttachmentStorageService::relocateDossierAttachments($pdo, $id, (string) $receiveResult['so_ho_so']);
        }

        $emailNote = '';
        if ($wasOnline && !empty($dossier['dn1_id'])) {
            $email = $this->resolveEnterpriseNotifyEmail($pdo, $dossier);
            if ($email !== '') {
                $shsEsc = htmlspecialchars($receiveResult['so_ho_so'], ENT_QUOTES, 'UTF-8');
                $dnEsc = htmlspecialchars((string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''), ENT_QUOTES, 'UTF-8');
                $resMail = MailerService::sendFromSettings(
                    $pdo,
                    $email,
                    "[TQC - CNHQ] Hồ sơ trực tuyến đã được tiếp nhận chính thức ({$receiveResult['so_ho_so']})",
                    "<div style='font-family:Arial,sans-serif;line-height:1.6;color:#1e293b;'>"
                    . "<p>Kính gửi Quý doanh nghiệp <strong>{$dnEsc}</strong>,</p>"
                    . "<p>Hồ sơ đăng ký trực tuyến của Quý doanh nghiệp đã được bộ phận Tiếp nhận kiểm tra đầy đủ và cấp số hồ sơ chính thức: <strong>{$shsEsc}</strong>.</p>"
                    . "<p>Trân trọng,<br/>Trung tâm Đo lường Chất lượng Viễn thông (TQC)</p></div>"
                );
                if ($resMail['sent']) {
                    $emailNote = " Đã gửi email thông báo tới {$email}.";
                }
            }
        }

        Response::ok([
            'so_ho_so' => $receiveResult['so_ho_so'],
            'message' => "Đã tiếp nhận chính thức hồ sơ {$receiveResult['so_ho_so']} (chuyển sang Chờ phân công).{$emailNote}",
        ]);
    }

    /**
     * Người tiếp nhận trả lại hồ sơ Online cho Khách hàng bổ sung ("Chờ bổ sung hồ sơ") + gửi email thông báo.
     */
    public function returnOnlineToCustomer(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $reason = trim((string) $request->input('reason', ''));
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }
        if ($reason === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng ghi rõ nội dung/lý do cần khách hàng bổ sung hồ sơ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $stStmt = $pdo->prepare('SELECT DISTINCT trang_thai FROM cnhq_products WHERE dossier_id = :did');
        $stStmt->execute([':did' => $id]);
        $statuses = $stStmt->fetchAll(PDO::FETCH_COLUMN);
        if (empty($statuses)) {
            Response::error('EMPTY_DOSSIER', 'Hồ sơ chưa có sản phẩm nào.', 422);
        }
        foreach ($statuses as $st) {
            PolicyGuard::assertWorkflowTransition((string) $st, ['KH đăng ký mới', 'Đăng ký mới'], 'Trả lại khách hàng bổ sung hồ sơ');
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');
        $prevStatus = (string) ($statuses[0] ?? 'KH đăng ký mới');

        Database::transaction(function (PDO $db) use ($request, $id, $dossier, $reason, $actorId, $actorName, $prevStatus): void {
            $db->prepare('UPDATE cnhq_dossiers SET online_return_reason = :r, online_returned_at = NOW() WHERE id = :id')
                ->execute([':r' => $reason, ':id' => $id]);
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Chờ bổ sung hồ sơ', last_edit_by_id = :uid, last_edit = :uname WHERE dossier_id = :did")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':did' => $id]);

            $pIds = $db->prepare('SELECT id FROM cnhq_products WHERE dossier_id = :did');
            $pIds->execute([':did' => $id]);
            $pidList = array_map('intval', $pIds->fetchAll(PDO::FETCH_COLUMN));
            if (!empty($pidList)) {
                CommentLogService::recordForProducts(
                    $db,
                    $id,
                    (string) $dossier['so_ho_so'],
                    $pidList,
                    'Yêu cầu bổ sung hồ sơ: ' . $reason,
                    $actorName,
                    null,
                    1
                );
            }

            $this->recordStatusHistory($db, $id, null, null, $prevStatus, 'Chờ bổ sung hồ sơ', 'RETURN_ONLINE_SUPPLEMENT', $actorId, $actorName, $reason);
            AuditLogService::record($request, sprintf('Trả lại hồ sơ Online %s cho KH bổ sung: %s', (string) $dossier['so_ho_so'], $reason), 'cnhq_dossiers', $db);
        });

        $email = $this->resolveEnterpriseNotifyEmail($pdo, $dossier);
        $emailResult = ['sent' => false, 'error' => 'Không tìm thấy email của doanh nghiệp.'];
        if ($email !== '') {
            $portalUrl = '';
            try {
                $portalUrl = trim((string) ($pdo->query("SELECT setting_value FROM cnhq_settings WHERE setting_key = 'portal_public_url' LIMIT 1")->fetchColumn() ?: ''));
            } catch (\Throwable) {
            }
            if ($portalUrl === '') {
                $scheme = (!empty($_SERVER['HTTPS']) && $_SERVER['HTTPS'] !== 'off') ? 'https' : 'http';
                $host = (string) ($_SERVER['HTTP_HOST'] ?? 'localhost');
                $portalUrl = "{$scheme}://{$host}/portal/dossiers/{$id}";
            }

            $shsEsc = htmlspecialchars((string) $dossier['so_ho_so'], ENT_QUOTES, 'UTF-8');
            $dnEsc = htmlspecialchars((string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''), ENT_QUOTES, 'UTF-8');
            $reasonEsc = nl2br(htmlspecialchars($reason, ENT_QUOTES, 'UTF-8'));
            $urlEsc = htmlspecialchars($portalUrl, ENT_QUOTES, 'UTF-8');

            $emailResult = MailerService::sendFromSettings(
                $pdo,
                $email,
                "[TQC - CNHQ] Thông báo bổ sung hồ sơ trực tuyến ({$dossier['so_ho_so']})",
                "<div style='font-family:Arial,sans-serif;line-height:1.6;color:#1e293b;'>"
                . "<h3 style='color:#b45309;'>Yêu cầu bổ sung hồ sơ Chứng nhận Hợp quy trực tuyến</h3>"
                . "<p>Kính gửi Quý doanh nghiệp <strong>{$dnEsc}</strong>,</p>"
                . "<p>Hồ sơ trực tuyến mã <strong>{$shsEsc}</strong> đã được kiểm tra nhưng chưa đủ điều kiện tiếp nhận chính thức. Nội dung cần bổ sung / chỉnh sửa:</p>"
                . "<div style='background:#fffbeb;border:1px solid #fcd34d;padding:12px;border-radius:6px;margin:12px 0;'>{$reasonEsc}</div>"
                . "<p>Quý doanh nghiệp vui lòng truy cập Cổng Khách hàng tại <a href='{$urlEsc}'>{$urlEsc}</a> để chỉnh sửa / tải bổ sung tài liệu và gửi lại.</p>"
                . "<p>Trân trọng,<br/>Trung tâm Đo lường Chất lượng Viễn thông (TQC)</p></div>"
            );
        }

        Response::ok([
            'email_sent' => $emailResult['sent'],
            'email_error' => $emailResult['error'],
            'message' => $emailResult['sent']
                ? "Đã trả lại hồ sơ 'Chờ bổ sung hồ sơ' và gửi email thông báo tới {$email}."
                : "Đã trả lại hồ sơ 'Chờ bổ sung hồ sơ'" . ($emailResult['error'] ? " (chưa gửi được email tự động: {$emailResult['error']})." : '.'),
        ]);
    }

    public function downloadAttachment(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $attId = (int) ($request->params['attId'] ?? 0);
        if ($dossierId <= 0 || $attId <= 0) {
            Response::error('INVALID_ID', 'Tham số tệp không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);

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

    /** @param array<string, mixed> $dossier */
    private function resolveEnterpriseNotifyEmail(PDO $pdo, array $dossier): string
    {
        if (!empty($dossier['dn1_id'])) {
            try {
                $stmt = $pdo->prepare('SELECT portal_email, email_nhan_hoa_don, portal_username FROM tbldn1 WHERE id = :id LIMIT 1');
                $stmt->execute([':id' => (int) $dossier['dn1_id']]);
                $r = $stmt->fetch();
                if (is_array($r)) {
                    foreach ([(string) ($r['portal_email'] ?? ''), (string) ($r['email_nhan_hoa_don'] ?? ''), (string) ($r['portal_username'] ?? '')] as $cand) {
                        $c = trim($cand);
                        if ($c !== '' && filter_var($c, FILTER_VALIDATE_EMAIL)) {
                            return $c;
                        }
                    }
                }
            } catch (\Throwable) {
            }
        }
        $fallback = trim((string) ($dossier['email_nhan_hoa_don'] ?? ($dossier['email_nlh'] ?? '')));
        return filter_var($fallback, FILTER_VALIDATE_EMAIL) ? $fallback : '';
    }

    public function setCombo(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $hinhthuc = trim((string) $request->input('hinhthuc_combo', ''));
        if ($id <= 0 || !in_array($hinhthuc, ['Không Combo', 'Combo 1 phần', 'Combo toàn phần'], true)) {
            Response::error('VALIDATION_ERROR', 'Hình thức Combo không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        // Cho phép sửa Combo từ lúc tiếp nhận đến đang xử lý/trả lại (Admin được sửa ở mọi trạng thái chưa kết thúc miễn chưa có TBP chính thức)
        $stStmt = $pdo->prepare('SELECT DISTINCT trang_thai FROM cnhq_products WHERE dossier_id = :did');
        $stStmt->execute([':did' => $id]);
        $statuses = $stStmt->fetchAll(PDO::FETCH_COLUMN);
        if (empty($statuses)) {
            Response::error('EMPTY_DOSSIER', 'Hồ sơ chưa có sản phẩm.', 422);
        }
        $roles = (array) ($request->user['roles'] ?? []);
        $isAdmin = in_array('SUPER_ADMIN', $roles, true);
        $allowedComboStatuses = [
            'Đăng ký mới',
            'KH đăng ký mới',
            'Chờ bổ sung hồ sơ',
            'Chờ phân công',
            'Chờ xử lý',
            'Đang xử lý',
            'Thẩm định chưa nhất trí',
            'Thẩm định không nhất trí',
        ];
        foreach ($statuses as $st) {
            $stStr = (string) $st;
            if ($isAdmin) {
                if (in_array($stStr, self::TERMINAL_STATUSES, true)) {
                    Response::error(
                        'INVALID_STATE_TRANSITION',
                        sprintf('Hồ sơ đã kết thúc ("%s"), không thể thay đổi hình thức Combo.', $stStr),
                        409
                    );
                }
            } elseif (!in_array($stStr, $allowedComboStatuses, true)) {
                Response::error(
                    'INVALID_STATE_TRANSITION',
                    sprintf('Không thể thay đổi hình thức Combo khi hồ sơ đang ở trạng thái "%s".', $stStr),
                    409
                );
            }
        }

        // Chặn đổi Combo nếu đã có Thông báo phí chính thức
        $chk = $pdo->prepare('SELECT COUNT(*) FROM cnhq_fee_notices WHERE dossier_id = :did AND is_draft = 0');
        $chk->execute([':did' => $id]);
        if ((int) $chk->fetchColumn() > 0) {
            Response::error('OFFICIAL_TBP_EXISTS', 'Hồ sơ đã ban hành Thông báo phí chính thức, không thể thay đổi hình thức Combo.', 409);
        }

        $comboPay = $this->parseOptionalComboFields($request, $hinhthuc, $dossier);
        $capTbp = $hinhthuc === 'Combo toàn phần' ? 0 : 1;
        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');
        $oldCombo = (string) ($dossier['hinhthuc_combo'] ?? 'Không Combo');

        Database::transaction(static function (PDO $db) use ($request, $id, $dossier, $hinhthuc, $comboPay, $oldCombo, $capTbp, $actorId, $actorName): void {
            $db->prepare(
                'UPDATE cnhq_dossiers
                 SET hinhthuc_combo = :ht,
                     combo_hd = :c_hd,
                     combo_dg = :c_dg,
                     combo_so_hoa_don = :c_shd,
                     combo_ngay_thu = :c_nt
                 WHERE id = :id'
            )->execute([
                ':ht' => $hinhthuc,
                ':c_hd' => $comboPay['combo_hd'],
                ':c_dg' => $comboPay['combo_dg'],
                ':c_shd' => $comboPay['combo_so_hoa_don'],
                ':c_nt' => $comboPay['combo_ngay_thu'],
                ':id' => $id,
            ]);
            $db->prepare('UPDATE cnhq_products SET cap_tbp = :tbp WHERE dossier_id = :did')
                ->execute([':tbp' => $capTbp, ':did' => $id]);

            AuditLogService::record($request, sprintf('Cập nhật hình thức Combo hồ sơ %s: %s -> %s (cap_tbp=%d)', (string) $dossier['so_ho_so'], $oldCombo, $hinhthuc, $capTbp), 'cnhq_dossiers', $db);
            $recipients = array_merge(
                [$dossier['nguoi_xu_ly_id'] ?? null, $dossier['nguoi_tham_dinh_id'] ?? null],
                NotificationService::findRegionLeaders($db, (string) ($dossier['ma_i'] ?? 'A'), true)
            );
            NotificationService::notifyUsers(
                $db,
                $recipients,
                'COMBO_CHANGED',
                "Thay đổi hình thức Combo: {$dossier['so_ho_so']}",
                "{$actorName} đã đổi hình thức Combo từ \"{$oldCombo}\" sang \"{$hinhthuc}\".",
                $id,
                (string) $dossier['so_ho_so'],
                "/dossiers/{$id}",
                'dossier',
                $actorId,
                $actorName
            );
        });

        Response::ok(['hinhthuc_combo' => $hinhthuc, 'cap_tbp' => (bool) $capTbp, 'message' => 'Đã cập nhật hình thức Combo.']);
    }

    public function storeProduct(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        if ($dossierId <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $this->assertCanEditDossierDetail($pdo, $dossier, $request->user ?? []);

        $tenSpVn = trim((string) $request->input('ten_san_pham_vn', ''));
        $rawKyHieu = trim((string) $request->input('ds_ky_hieu', (string) $request->input('ky_hieu', '')));
        $pt = trim((string) $request->input('phuong_thuc_chung_nhan', '3'));
        $nguonGoc = trim((string) $request->input('nguon_goc_nhap_khau_sxtn', 'Nhập khẩu'));

        if ($tenSpVn === '' || $rawKyHieu === '') {
            Response::error('VALIDATION_ERROR', 'Tên sản phẩm và Ký hiệu là bắt buộc.', 422);
        }

        $kyHieus = array_values(array_filter(array_map('trim', explode(';', $rawKyHieu)), static fn (string $x): bool => $x !== ''));
        $qcvnInput = $request->input('qcvn_list', []);
        $qcvnList = is_array($qcvnInput)
            ? array_values(array_filter(array_map(static fn ($x): string => trim((string) $x), $qcvnInput)))
            : CertificateCodeService::splitQcvn((string) $qcvnInput);

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');
        $capTbp = ((string) ($dossier['hinhthuc_combo'] ?? 'Không Combo') === 'Combo toàn phần') ? 0 : 1;

        $added = Database::transaction(function (PDO $db) use (
            $request, $dossierId, $dossier, $tenSpVn, $kyHieus, $pt, $nguonGoc, $qcvnList, $actorId, $actorName, $capTbp
        ): int {
            $maxStmt = $db->prepare('SELECT COALESCE(MAX(stt), 0) FROM cnhq_products WHERE dossier_id = :did FOR UPDATE');
            $maxStmt->execute([':did' => $dossierId]);
            $stt = (int) $maxStmt->fetchColumn();

            $maS = strtoupper(trim((string) $request->input('ma_loai_hinh_s', 'A'))) ?: 'A';
            $ppp = CertificateCodeService::calculatePpp($db, $tenSpVn, $qcvnList);
            $tl = CertificateCodeService::calculateTl($pt, $nguonGoc, (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''), '', false);
            $ghiChuQcvn = CertificateCodeService::buildGhiChuQcvn($db, $qcvnList, $dossier['ngay_dang_ky'] ? (string) $dossier['ngay_dang_ky'] : null);

            foreach ($kyHieus as $kh) {
                $stt++;
                $this->insertProductWithChildren($db, $dossierId, $stt, [
                    'tensp_id' => $this->nullableInt($request->input('tensp_id')),
                    'ten_san_pham_vn' => $tenSpVn,
                    'ten_san_pham_en' => $this->nullIfEmpty($request->input('ten_san_pham_en')),
                    'ky_hieu' => $kh,
                    'nhanhieu' => $this->nullIfEmpty($request->input('nhanhieu')),
                    'thong_tin_bo_sung' => $this->nullIfEmpty($request->input('thong_tin_bo_sung')),
                    'ma_hs' => $this->nullIfEmpty($request->input('ma_hs')),
                    'phuong_thuc_chung_nhan' => $pt,
                    'nguon_goc_nhap_khau_sxtn' => $nguonGoc,
                    'ma_loai_hinh_s' => $maS,
                    'ma_nhom_san_pham_ppp' => $ppp,
                    'ma_nguon_goc_tl' => $tl,
                    'qcvn_list' => $qcvnList,
                    'ghi_chu_qcvn' => $ghiChuQcvn,
                    'cap_tbp' => $capTbp,
                    'last_edit_by_id' => $actorId,
                    'last_edit' => $actorName,
                    'pt7_lot' => $pt === '7' ? [
                        'so_dang_ky_ktcl_pt7' => $this->nullIfEmpty($request->input('so_dang_ky_ktcl_pt7')),
                        'ngay_xac_nhan_dang_ky_ktcl_pt7' => $this->nullableDate($request->input('ngay_xac_nhan_dang_ky_ktcl_pt7')),
                        'so_luong_sp_cua_lo_hang_pt7' => $this->nullableInt($request->input('so_luong_sp_cua_lo_hang_pt7')),
                        'ghi_chu_thong_tin_lo_hang_pt7' => $this->nullIfEmpty($request->input('ghi_chu_thong_tin_lo_hang_pt7')),
                        'docs' => $this->extractSinglePt7Doc($request),
                    ] : null,
                ]);
            }

            AuditLogService::record($request, sprintf('Thêm %d sản phẩm vào hồ sơ %s', count($kyHieus), (string) $dossier['so_ho_so']), 'cnhq_products', $db);
            return count($kyHieus);
        });

        Response::ok(['added' => $added, 'message' => "Đã thêm {$added} sản phẩm vào hồ sơ."], null, 201);
    }

    /**
     * Cập nhật chi tiết 1 sản phẩm + toàn bộ 4 bảng con 1-N (QCVN, Nhà máy/ISO, PT7 Lots/Docs, KQĐK).
     */
    public function updateProduct(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $productId = (int) ($request->params['productId'] ?? 0);
        if ($dossierId <= 0 || $productId <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ hoặc sản phẩm không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $this->assertCanEditDossierDetail($pdo, $dossier, $request->user ?? [], $productId);

        $pStmt = $pdo->prepare('SELECT * FROM cnhq_products WHERE id = :pid AND dossier_id = :did LIMIT 1');
        $pStmt->execute([':pid' => $productId, ':did' => $dossierId]);
        $existing = $pStmt->fetch();
        if (!$existing) {
            Response::error('NOT_FOUND', 'Không tìm thấy sản phẩm trong hồ sơ.', 404);
        }

        $maHs = trim((string) $request->input('ma_hs', (string) ($existing['ma_hs'] ?? '')));
        if (!CertificateCodeService::validateHsCode($maHs)) {
            Response::error('INVALID_HS_CODE', 'Mã HS phải đúng định dạng XXXX.XX.XX (VD: 8517.62.59).', 422);
        }

        $tenSpVn = trim((string) $request->input('ten_san_pham_vn', (string) ($existing['ten_san_pham_vn'] ?? '')));
        $kyHieu = trim((string) $request->input('ky_hieu', (string) ($existing['ky_hieu'] ?? '')));
        $pt = trim((string) $request->input('phuong_thuc_chung_nhan', (string) ($existing['phuong_thuc_chung_nhan'] ?? '3')));
        $nguonGoc = trim((string) $request->input('nguon_goc_nhap_khau_sxtn', (string) ($existing['nguon_goc_nhap_khau_sxtn'] ?? '')));
        $hsxVn = trim((string) $request->input('hang_san_xuat_vn', (string) ($existing['hang_san_xuat_vn'] ?? '')));

        if ($tenSpVn === '' || $kyHieu === '') {
            Response::error('VALIDATION_ERROR', 'Tên sản phẩm và Ký hiệu không được bỏ trống.', 422);
        }

        $qcvnInput = $request->input('qcvn_list');
        if (is_array($qcvnInput)) {
            $qcvnList = array_values(array_filter(array_map(static fn ($x): string => trim((string) $x), $qcvnInput)));
        } else {
            $qcvnList = CertificateCodeService::splitQcvn((string) $request->input('quy_chuan_ky_thuat', (string) ($existing['quy_chuan_ky_thuat'] ?? '')));
        }

        $factories = $request->input('factories');
        $testReports = $request->input('test_reports');
        $pt7Lot = $request->input('pt7_lot');

        $applyFactoriesAll = filter_var($request->input('apply_factories_all', false), FILTER_VALIDATE_BOOLEAN);
        $applyHsxAll = filter_var($request->input('apply_hsx_all', false), FILTER_VALIDATE_BOOLEAN);
        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use (
            $request, $dossierId, $productId, $dossier, $existing, $tenSpVn, $kyHieu, $pt,
            $nguonGoc, $hsxVn, $maHs, $qcvnList, $factories, $testReports, $pt7Lot,
            $applyFactoriesAll, $applyHsxAll, $actorId, $actorName
        ): void {
            $hasFactory = is_array($factories)
                ? count(array_filter($factories, static fn ($f): bool => trim((string) ($f['nha_may_san_xuat'] ?? '')) !== '')) > 0
                : ((int) $db->query("SELECT COUNT(*) FROM cnhq_product_factories WHERE product_id = {$productId} AND nha_may_san_xuat IS NOT NULL AND nha_may_san_xuat <> ''")->fetchColumn() > 0);

            $maS = strtoupper(trim((string) $request->input('ma_loai_hinh_s', (string) ($existing['ma_loai_hinh_s'] ?? 'A')))) ?: 'A';
            $ppp = trim((string) $request->input('ma_nhom_san_pham_ppp', ''));
            if ($ppp === '') {
                $ppp = CertificateCodeService::calculatePpp($db, $tenSpVn, $qcvnList);
            }
            $tl = trim((string) $request->input('ma_nguon_goc_tl', ''));
            if ($tl === '') {
                $tl = CertificateCodeService::calculateTl($pt, $nguonGoc, (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''), $hsxVn, $hasFactory);
            }

            $ghiChuQcvn = $request->input('ghi_chu_qcvn');
            if ($ghiChuQcvn === null) {
                $ghiChuQcvn = CertificateCodeService::buildGhiChuQcvn($db, $qcvnList, $dossier['ngay_dang_ky'] ? (string) $dossier['ngay_dang_ky'] : null);
            }

            $upd = $db->prepare(
                'UPDATE cnhq_products SET
                    tensp_id = :tensp_id,
                    ten_san_pham_vn = :sp_vn,
                    ten_san_pham_en = :sp_en,
                    ky_hieu = :kh,
                    nhanhieu = :nh,
                    thong_tin_bo_sung = :ttbs,
                    ma_hs = :ma_hs,
                    hsx_id = :hsx_id,
                    hang_san_xuat_vn = :hsx_vn,
                    hang_san_xuat_en = :hsx_en,
                    phuong_thuc_chung_nhan = :pt,
                    nguon_goc_nhap_khau_sxtn = :ng,
                    ma_loai_hinh_s = :ma_s,
                    ma_nhom_san_pham_ppp = :ppp,
                    ma_nguon_goc_tl = :tl,
                    quy_chuan_ky_thuat = :qcvn,
                    ghi_chu_qcvn = :gc_qcvn,
                    cap_gcn = :cap_gcn,
                    cap_tbp = :cap_tbp,
                    last_edit_by_id = :uid,
                    last_edit = :uname
                 WHERE id = :pid AND dossier_id = :did'
            );
            $upd->execute([
                ':tensp_id' => $this->nullableInt($request->input('tensp_id', $existing['tensp_id'])),
                ':sp_vn' => $tenSpVn,
                ':sp_en' => $this->nullIfEmpty($request->input('ten_san_pham_en', $existing['ten_san_pham_en'])),
                ':kh' => $kyHieu,
                ':nh' => $this->nullIfEmpty($request->input('nhanhieu', $existing['nhanhieu'])),
                ':ttbs' => $this->nullIfEmpty($request->input('thong_tin_bo_sung', $existing['thong_tin_bo_sung'])),
                ':ma_hs' => $maHs !== '' ? $maHs : null,
                ':hsx_id' => $this->nullableInt($request->input('hsx_id', $existing['hsx_id'])),
                ':hsx_vn' => $hsxVn !== '' ? $hsxVn : null,
                ':hsx_en' => $this->nullIfEmpty($request->input('hang_san_xuat_en', $existing['hang_san_xuat_en'])),
                ':pt' => $pt,
                ':ng' => $nguonGoc !== '' ? $nguonGoc : null,
                ':ma_s' => $maS,
                ':ppp' => $ppp !== '' ? $ppp : null,
                ':tl' => $tl !== '' ? $tl : null,
                ':qcvn' => !empty($qcvnList) ? implode(', ', $qcvnList) : null,
                ':gc_qcvn' => $this->nullIfEmpty($ghiChuQcvn),
                ':cap_gcn' => $request->input('cap_gcn', (bool) $existing['cap_gcn']) ? 1 : 0,
                ':cap_tbp' => $request->input('cap_tbp', (bool) $existing['cap_tbp']) ? 1 : 0,
                ':uid' => $actorId > 0 ? $actorId : null,
                ':uname' => $actorName,
                ':pid' => $productId,
                ':did' => $dossierId,
            ]);

            // Sync 1-N QCVN
            $this->replaceProductQcvns($db, $productId, $qcvnList);

            // Sync 1-N Nhà máy & ISO (chỉ thay thế nếu payload có gửi mảng factories)
            if (is_array($factories)) {
                $this->replaceProductFactories($db, $productId, $factories);
                if ($applyFactoriesAll) {
                    $otherStmt = $db->prepare('SELECT id FROM cnhq_products WHERE dossier_id = :did AND id <> :pid');
                    $otherStmt->execute([':did' => $dossierId, ':pid' => $productId]);
                    foreach ($otherStmt->fetchAll(PDO::FETCH_COLUMN) as $otherPid) {
                        $this->replaceProductFactories($db, (int) $otherPid, $factories);
                    }
                }
            }

            // Áp dụng Hãng SX & Nguồn gốc cho tất cả SP khác trong hồ sơ nếu NXL tick chọn
            if ($applyHsxAll) {
                $db->prepare(
                    'UPDATE cnhq_products
                     SET hsx_id = :hsx_id, hang_san_xuat_vn = :hsx_vn, hang_san_xuat_en = :hsx_en,
                         nguon_goc_nhap_khau_sxtn = :ng, last_edit_by_id = :uid, last_edit = :uname
                     WHERE dossier_id = :did AND id <> :pid'
                )->execute([
                    ':hsx_id' => $this->nullableInt($request->input('hsx_id', $existing['hsx_id'])),
                    ':hsx_vn' => $hsxVn !== '' ? $hsxVn : null,
                    ':hsx_en' => $this->nullIfEmpty($request->input('hang_san_xuat_en', $existing['hang_san_xuat_en'])),
                    ':ng' => $nguonGoc !== '' ? $nguonGoc : null,
                    ':uid' => $actorId > 0 ? $actorId : null,
                    ':uname' => $actorName,
                    ':did' => $dossierId,
                    ':pid' => $productId,
                ]);
            }

            // Sync 1-N Kết quả đo kiểm
            if (is_array($testReports)) {
                $this->replaceProductTestReports($db, $productId, $testReports);
            }

            // Sync PT7 Lot + Docs (TKHQ & Hóa đơn)
            if (is_array($pt7Lot)) {
                $this->replaceProductPt7($db, $productId, $pt7Lot);
            }

            // Tự động cập nhật số GCN tạm nếu chưa cấp GCN chính thức
            $certStmt = $db->prepare('SELECT id, is_temp_gcn FROM cnhq_certificates WHERE product_id = :pid LIMIT 1');
            $certStmt->execute([':pid' => $productId]);
            $cert = $certStmt->fetch();
            if ($cert && (int) $cert['is_temp_gcn'] === 1) {
                $newTemp = CertificateCodeService::generateTempGcn($productId, $maS, $ppp, $tl);
                $db->prepare('UPDATE cnhq_certificates SET so_gcn = :gcn WHERE id = :cid')
                    ->execute([':gcn' => $newTemp, ':cid' => (int) $cert['id']]);
            }

            AuditLogService::record($request, sprintf('Cập nhật SP #%d (%s) của hồ sơ %s', $productId, $kyHieu, (string) $dossier['so_ho_so']), 'cnhq_products', $db);
        });

        Response::ok(['message' => 'Đã lưu chi tiết sản phẩm và các bảng thông số kỹ thuật.']);
    }

    /**
     * Nhân bản sạch sản phẩm sang các ký hiệu mới (không copy số GCN/idpheduyet/KQĐK riêng, cấp STT nguyên tử).
     */
    public function copyProduct(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $productId = (int) ($request->params['productId'] ?? 0);
        $rawKyHieu = trim((string) $request->input('ds_ky_hieu', ''));

        if ($dossierId <= 0 || $productId <= 0 || $rawKyHieu === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập ít nhất 1 ký hiệu mới (cách nhau bằng dấu ";").', 422);
        }

        $kyHieus = array_values(array_filter(array_map('trim', explode(';', $rawKyHieu)), static fn (string $k): bool => $k !== ''));
        if (empty($kyHieus)) {
            Response::error('VALIDATION_ERROR', 'Danh sách ký hiệu mới không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $this->assertCanEditDossierDetail($pdo, $dossier, $request->user ?? [], $productId);

        $srcStmt = $pdo->prepare('SELECT * FROM cnhq_products WHERE id = :pid AND dossier_id = :did LIMIT 1');
        $srcStmt->execute([':pid' => $productId, ':did' => $dossierId]);
        $src = $srcStmt->fetch();
        if (!$src) {
            Response::error('NOT_FOUND', 'Không tìm thấy sản phẩm gốc để nhân bản.', 404);
        }

        $qcvns = $pdo->prepare('SELECT qcvn_code FROM cnhq_product_qcvns WHERE product_id = :pid ORDER BY sort_order ASC');
        $qcvns->execute([':pid' => $productId]);
        $qcvnList = $qcvns->fetchAll(PDO::FETCH_COLUMN);

        $facStmt = $pdo->prepare('SELECT * FROM cnhq_product_factories WHERE product_id = :pid ORDER BY sort_order ASC');
        $facStmt->execute([':pid' => $productId]);
        $srcFactories = $facStmt->fetchAll();

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        $copied = Database::transaction(function (PDO $db) use ($request, $dossierId, $dossier, $src, $kyHieus, $qcvnList, $srcFactories, $actorId, $actorName): int {
            $maxStmt = $db->prepare('SELECT COALESCE(MAX(stt), 0) FROM cnhq_products WHERE dossier_id = :did FOR UPDATE');
            $maxStmt->execute([':did' => $dossierId]);
            $stt = (int) $maxStmt->fetchColumn();

            foreach ($kyHieus as $kh) {
                $stt++;
                $newPid = $this->insertProductWithChildren($db, $dossierId, $stt, [
                    'tensp_id' => $src['tensp_id'] !== null ? (int) $src['tensp_id'] : null,
                    'ten_san_pham_vn' => (string) $src['ten_san_pham_vn'],
                    'ten_san_pham_en' => $src['ten_san_pham_en'],
                    'ky_hieu' => $kh,
                    'nhanhieu' => $src['nhanhieu'],
                    'thong_tin_bo_sung' => $src['thong_tin_bo_sung'],
                    'ma_hs' => $src['ma_hs'],
                    'hsx_id' => $src['hsx_id'] !== null ? (int) $src['hsx_id'] : null,
                    'hang_san_xuat_vn' => $src['hang_san_xuat_vn'],
                    'hang_san_xuat_en' => $src['hang_san_xuat_en'],
                    'phuong_thuc_chung_nhan' => (string) $src['phuong_thuc_chung_nhan'],
                    'nguon_goc_nhap_khau_sxtn' => $src['nguon_goc_nhap_khau_sxtn'],
                    'ma_loai_hinh_s' => (string) $src['ma_loai_hinh_s'],
                    'ma_nhom_san_pham_ppp' => $src['ma_nhom_san_pham_ppp'],
                    'ma_nguon_goc_tl' => $src['ma_nguon_goc_tl'],
                    'qcvn_list' => $qcvnList,
                    'ghi_chu_qcvn' => $src['ghi_chu_qcvn'],
                    'cap_tbp' => (int) $src['cap_tbp'],
                    'trang_thai' => in_array((string) $src['trang_thai'], ['Đăng ký mới', 'Chờ phân công', 'Chờ xử lý'], true) ? (string) $src['trang_thai'] : 'Đang xử lý',
                    'last_edit_by_id' => $actorId,
                    'last_edit' => $actorName,
                    'pt7_lot' => null,
                ]);
                if (!empty($srcFactories)) {
                    $this->replaceProductFactories($db, $newPid, $srcFactories);
                }
            }

            AuditLogService::record($request, sprintf('Nhân bản SP %s sang %d ký hiệu mới trong HS %s', (string) $src['ky_hieu'], count($kyHieus), (string) $dossier['so_ho_so']), 'cnhq_products', $db);
            return count($kyHieus);
        });

        Response::ok(['copied' => $copied, 'message' => "Đã nhân bản sang {$copied} ký hiệu sản phẩm mới."], null, 201);
    }

    public function destroyProduct(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $productId = (int) ($request->params['productId'] ?? 0);
        if ($dossierId <= 0 || $productId <= 0) {
            Response::error('INVALID_ID', 'ID không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $this->assertCanEditDossierDetail($pdo, $dossier, $request->user ?? [], $productId);

        // Cấm xóa sản phẩm đã cấp số GCN chính thức
        $chkCert = $pdo->prepare('SELECT is_temp_gcn, so_gcn FROM cnhq_certificates WHERE product_id = :pid LIMIT 1');
        $chkCert->execute([':pid' => $productId]);
        $cert = $chkCert->fetch();
        if ($cert && (int) $cert['is_temp_gcn'] === 0) {
            Response::error('OFFICIAL_GCN_LOCKED', 'Không thể xóa sản phẩm đã được cấp số GCN chính thức (' . (string) $cert['so_gcn'] . ').', 409);
        }

        $cntStmt = $pdo->prepare('SELECT COUNT(*) FROM cnhq_products WHERE dossier_id = :did');
        $cntStmt->execute([':did' => $dossierId]);
        if ((int) $cntStmt->fetchColumn() <= 1) {
            Response::error('LAST_PRODUCT', 'Hồ sơ phải còn ít nhất 1 sản phẩm. Nếu muốn xóa toàn bộ hồ sơ, hãy dùng nút Xóa hồ sơ.', 422);
        }

        Database::transaction(static function (PDO $db) use ($request, $dossierId, $productId, $dossier): void {
            $db->prepare('DELETE FROM cnhq_products WHERE id = :pid AND dossier_id = :did')
                ->execute([':pid' => $productId, ':did' => $dossierId]);
            AuditLogService::record($request, sprintf('Xóa sản phẩm #%d khỏi hồ sơ %s', $productId, (string) $dossier['so_ho_so']), 'cnhq_products', $db);
        });

        Response::ok(['message' => 'Đã xóa sản phẩm khỏi hồ sơ.']);
    }

    public function recalculateCodes(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        if ($dossierId <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $this->assertCanEditDossierDetail($pdo, $dossier, $request->user ?? []);

        $updatedCount = Database::transaction(static function (PDO $db) use ($request, $dossierId, $dossier): int {
            $stmt = $db->prepare('SELECT * FROM cnhq_products WHERE dossier_id = :did');
            $stmt->execute([':did' => $dossierId]);
            $products = $stmt->fetchAll();

            $count = 0;
            foreach ($products as $p) {
                $pid = (int) $p['id'];
                $qStmt = $db->prepare('SELECT qcvn_code FROM cnhq_product_qcvns WHERE product_id = :pid');
                $qStmt->execute([':pid' => $pid]);
                $qList = $qStmt->fetchAll(PDO::FETCH_COLUMN);
                if (empty($qList)) {
                    $qList = CertificateCodeService::splitQcvn((string) ($p['quy_chuan_ky_thuat'] ?? ''));
                }

                $fStmt = $db->prepare("SELECT COUNT(*) FROM cnhq_product_factories WHERE product_id = :pid AND nha_may_san_xuat IS NOT NULL AND nha_may_san_xuat <> ''");
                $fStmt->execute([':pid' => $pid]);
                $hasFactory = (int) $fStmt->fetchColumn() > 0;

                $ppp = CertificateCodeService::calculatePpp($db, (string) ($p['ten_san_pham_vn'] ?? ''), $qList);
                $tl = CertificateCodeService::calculateTl(
                    (string) ($p['phuong_thuc_chung_nhan'] ?? ''),
                    (string) ($p['nguon_goc_nhap_khau_sxtn'] ?? ''),
                    (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
                    (string) ($p['hang_san_xuat_vn'] ?? ''),
                    $hasFactory
                );

                $db->prepare('UPDATE cnhq_products SET ma_nhom_san_pham_ppp = :ppp, ma_nguon_goc_tl = :tl WHERE id = :pid')
                    ->execute([':ppp' => $ppp !== '' ? $ppp : null, ':tl' => $tl !== '' ? $tl : null, ':pid' => $pid]);

                $cStmt = $db->prepare('SELECT id, is_temp_gcn FROM cnhq_certificates WHERE product_id = :pid LIMIT 1');
                $cStmt->execute([':pid' => $pid]);
                $cert = $cStmt->fetch();
                if ($cert && (int) $cert['is_temp_gcn'] === 1) {
                    $newTemp = CertificateCodeService::generateTempGcn($pid, (string) ($p['ma_loai_hinh_s'] ?? 'A'), $ppp, $tl);
                    $db->prepare('UPDATE cnhq_certificates SET so_gcn = :gcn WHERE id = :cid')
                        ->execute([':gcn' => $newTemp, ':cid' => (int) $cert['id']]);
                }
                $count++;
            }

            AuditLogService::record($request, sprintf('Tính lại mã PPP & TL cho %d sản phẩm của hồ sơ %s', $count, (string) $dossier['so_ho_so']), 'cnhq_products', $db);
            return $count;
        });

        Response::ok(['updated' => $updatedCount, 'message' => "Đã tính lại mã PPP & TL chuẩn cho {$updatedCount} sản phẩm."]);
    }

    /**
     * Xuất file Word (.docx) Phiếu tiếp nhận hồ sơ.
     */
    public function exportReceipt(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        if ($id <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);

        $pStmt = $pdo->prepare('SELECT * FROM cnhq_products WHERE dossier_id = :did ORDER BY stt ASC, id ASC');
        $pStmt->execute([':did' => $id]);
        $products = $pStmt->fetchAll();

        $binary = DocxTemplateService::generateReceiptDocx($dossier, $products);
        $safeName = preg_replace('/[^A-Za-z0-9_-]/', '_', (string) $dossier['so_ho_so']) ?: ('HS_' . $id);

        AuditLogService::record($request, sprintf('Xuất Phiếu tiếp nhận (.docx) cho hồ sơ %s', (string) $dossier['so_ho_so']), 'cnhq_dossiers', $pdo);

        http_response_code(200);
        header('Content-Type: application/vnd.openxmlformats-officedocument.wordprocessingml.document');
        header('Content-Disposition: attachment; filename="Phieu_Tiep_Nhan_' . $safeName . '.docx"');
        header('Content-Length: ' . strlen($binary));
        echo $binary;
        exit;
    }

    /**
     * Sinh ảnh QR bo tròn có logo TQC cho Phiếu tiếp nhận (type=receipt) hoặc các Giấy chứng nhận của hồ sơ (type=gcn).
     */
    public function qrCodes(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $type = strtolower(trim((string) $request->input('type', 'receipt')));
        if ($dossierId <= 0 || !in_array($type, ['receipt', 'gcn'], true)) {
            Response::error('VALIDATION_ERROR', 'Tham số loại QR không hợp lệ (receipt | gcn).', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);

        if ($type === 'receipt') {
            $qrHash = trim((string) ($dossier['qrcode'] ?? ''));
            if ($qrHash === '') {
                $qrHash = md5((string) $dossier['so_ho_so'] . (string) ($dossier['nguoi_tiep_nhan'] ?? ''));
            }
            $qrUrl = str_starts_with($qrHash, 'http') ? $qrHash : ('https://hoso-cnhq.tqc.gov.vn?id=' . $qrHash);
            $jpeg = QrCodeService::generateWithLogo($qrUrl, 380);
            Response::ok([
                'type' => 'receipt',
                'so_ho_so' => (string) $dossier['so_ho_so'],
                'don_vi' => (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
                'qr_value' => $qrHash,
                'qr_url' => $qrUrl,
                'image_data_url' => $jpeg !== null ? ('data:image/jpeg;base64,' . base64_encode($jpeg)) : null,
            ]);
        }

        $settings = FeeCalculatorService::loadBillingSettings($pdo);
        $qrApi = (string) ($settings['qr_api_endpoint'] ?? '');
        $stmt = $pdo->prepare(
            "SELECT p.id AS product_id, p.stt, p.ten_san_pham_vn, p.ky_hieu,
                    c.so_gcn, c.is_temp_gcn, c.ngay_cap_gcn, c.ngay_het_han_gcn
             FROM cnhq_products p
             INNER JOIN cnhq_certificates c ON c.product_id = p.id
             WHERE p.dossier_id = :did
               AND c.is_temp_gcn = 0
               AND c.so_gcn IS NOT NULL AND c.so_gcn <> ''
             ORDER BY p.stt ASC, p.id ASC"
        );
        $stmt->execute([':did' => $dossierId]);
        $rows = $stmt->fetchAll();

        $items = [];
        foreach ($rows as $r) {
            $soGcn = trim((string) $r['so_gcn']);
            $qrUrl = QrCodeService::fetchQrUrl($soGcn, $qrApi);
            $jpeg = QrCodeService::generateWithLogo($qrUrl, 360);
            $items[] = [
                'product_id' => (int) $r['product_id'],
                'stt' => (int) $r['stt'],
                'ten_san_pham_vn' => (string) ($r['ten_san_pham_vn'] ?? ''),
                'ky_hieu' => (string) ($r['ky_hieu'] ?? ''),
                'so_gcn' => $soGcn,
                'ngay_cap_gcn' => $r['ngay_cap_gcn'],
                'ngay_het_han_gcn' => $r['ngay_het_han_gcn'],
                'qr_url' => $qrUrl,
                'image_data_url' => $jpeg !== null ? ('data:image/jpeg;base64,' . base64_encode($jpeg)) : null,
            ];
        }

        Response::ok([
            'type' => 'gcn',
            'so_ho_so' => (string) $dossier['so_ho_so'],
            'don_vi' => (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
            'items' => $items,
        ]);
    }

    // ===== Ý kiến xử lý nội bộ (trang_thai_xl=0) & Trao đổi DN (trang_thai_xl=1) =====
    public function storeComment(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $type = (int) $request->input('trang_thai_xl', 0) === 1 ? 1 : 0;
        $content = trim((string) $request->input('y_kien', ''));
        $note = trim((string) $request->input('ghi_chu', ''));

        if ($dossierId <= 0 || $content === '') {
            Response::error('VALIDATION_ERROR', 'Nội dung ý kiến không được để trống.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $cfg = $this->getCommentGlobalFlags($pdo);
        if (!$cfg['them_y_kien'] && !$this->isSuperAdmin($request)) {
            Response::error('FORBIDDEN', 'Hệ thống đang tạm tắt quyền thêm ý kiến trong cấu hình chung.', 403);
        }

        // Lấy idtn đầu tiên của hồ sơ (tương thích tblykienxl.idtn)
        $firstProdStmt = $pdo->prepare('SELECT COALESCE(legacy_cnhq_id, id) FROM cnhq_products WHERE dossier_id = :did ORDER BY stt ASC LIMIT 1');
        $firstProdStmt->execute([':did' => $dossierId]);
        $idtn = (int) ($firstProdStmt->fetchColumn() ?: 0);

        $actorName = (string) ($request->user['hoten'] ?? '');
        $ins = $pdo->prepare(
            'INSERT INTO cnhq_comments (dossier_id, so_ho_so, idtn, nguoi_y_kien, trang_thai_xl, y_kien, ghi_chu)
             VALUES (:did, :shs, :idtn, :nguoi, :xl, :yk, :gc)'
        );
        $ins->execute([
            ':did' => $dossierId,
            ':shs' => (string) $dossier['so_ho_so'],
            ':idtn' => $idtn,
            ':nguoi' => $actorName,
            ':xl' => $type,
            ':yk' => $content,
            ':gc' => $note !== '' ? $note : null,
        ]);

        $newId = (int) $pdo->lastInsertId();
        AuditLogService::record($request, sprintf('Thêm %s cho hồ sơ %s', $type === 1 ? 'trao đổi DN' : 'ý kiến nội bộ', (string) $dossier['so_ho_so']), 'cnhq_comments', $pdo);
        Response::ok(['id' => $newId, 'message' => 'Đã ghi nhận ý kiến.'], null, 201);
    }

    public function updateComment(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $commentId = (int) ($request->params['commentId'] ?? 0);
        $content = trim((string) $request->input('y_kien', ''));
        if ($dossierId <= 0 || $commentId <= 0 || $content === '') {
            Response::error('VALIDATION_ERROR', 'Nội dung ý kiến không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $cfg = $this->getCommentGlobalFlags($pdo);
        if (!$cfg['sua_y_kien'] && !$this->isSuperAdmin($request)) {
            Response::error('FORBIDDEN', 'Hệ thống đang khóa quyền sửa ý kiến trong cấu hình chung.', 403);
        }

        $stmt = $pdo->prepare('SELECT * FROM cnhq_comments WHERE id = :cid AND dossier_id = :did LIMIT 1');
        $stmt->execute([':cid' => $commentId, ':did' => $dossierId]);
        $cmt = $stmt->fetch();
        if (!$cmt) {
            Response::error('NOT_FOUND', 'Không tìm thấy ý kiến.', 404);
        }

        if (!$this->isSuperAdmin($request) && (string) $cmt['nguoi_y_kien'] !== (string) ($request->user['hoten'] ?? '')) {
            Response::error('FORBIDDEN', 'Bạn chỉ có thể sửa ý kiến do chính mình tạo.', 403);
        }

        $pdo->prepare('UPDATE cnhq_comments SET y_kien = :yk, ghi_chu = :gc WHERE id = :id')
            ->execute([':yk' => $content, ':gc' => $this->nullIfEmpty($request->input('ghi_chu', $cmt['ghi_chu'])), ':id' => $commentId]);

        AuditLogService::record($request, sprintf('Sửa ý kiến #%d của hồ sơ %s', $commentId, (string) $dossier['so_ho_so']), 'cnhq_comments', $pdo);
        Response::ok(['message' => 'Đã cập nhật ý kiến.']);
    }

    public function destroyComment(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $commentId = (int) ($request->params['commentId'] ?? 0);
        if ($dossierId <= 0 || $commentId <= 0) {
            Response::error('INVALID_ID', 'ID ý kiến không hợp lệ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $cfg = $this->getCommentGlobalFlags($pdo);
        if (!$cfg['xoa_y_kien'] && !$this->isSuperAdmin($request)) {
            Response::error('FORBIDDEN', 'Hệ thống đang khóa quyền xóa ý kiến trong cấu hình chung.', 403);
        }

        $stmt = $pdo->prepare('SELECT nguoi_y_kien FROM cnhq_comments WHERE id = :cid AND dossier_id = :did LIMIT 1');
        $stmt->execute([':cid' => $commentId, ':did' => $dossierId]);
        $author = $stmt->fetchColumn();
        if ($author === false) {
            Response::error('NOT_FOUND', 'Không tìm thấy ý kiến.', 404);
        }

        if (!$this->isSuperAdmin($request) && (string) $author !== (string) ($request->user['hoten'] ?? '')) {
            Response::error('FORBIDDEN', 'Bạn chỉ có thể xóa ý kiến do chính mình tạo.', 403);
        }

        $pdo->prepare('DELETE FROM cnhq_comments WHERE id = :cid')->execute([':cid' => $commentId]);
        AuditLogService::record($request, sprintf('Xóa ý kiến #%d của hồ sơ %s', $commentId, (string) $dossier['so_ho_so']), 'cnhq_comments', $pdo);
        Response::ok(['message' => 'Đã xóa ý kiến.']);
    }

    // =========================================================================
    // HELPER METHODS
    // =========================================================================

    /**
     * @param array<string, mixed> $user
     * @return array<string, mixed>
     */
    private function findAuthorizedDossier(PDO $pdo, int $dossierId, array $user): array
    {
        $stmt = $pdo->prepare('SELECT * FROM cnhq_dossiers WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $dossierId]);
        $dossier = $stmt->fetch();
        if (!$dossier) {
            Response::error('NOT_FOUND', 'Không tìm thấy hồ sơ.', 404);
        }
        if (!PolicyGuard::canAccessDossier($user, $dossier)) {
            Response::error('FORBIDDEN', 'Bạn không có quyền xem/thao tác hồ sơ thuộc phạm vi đơn vị hoặc cán bộ khác.', 403);
        }
        return $dossier;
    }

    /** @param array<string, mixed> $data */
    private function insertProductWithChildren(PDO $db, int $dossierId, int $stt, array $data): int
    {
        $qcvnList = (array) ($data['qcvn_list'] ?? []);
        $stmt = $db->prepare(
            'INSERT INTO cnhq_products (
                dossier_id, stt, tensp_id, ten_san_pham_vn, ten_san_pham_en, ky_hieu, nhanhieu,
                thong_tin_bo_sung, ma_hs, hsx_id, hang_san_xuat_vn, hang_san_xuat_en,
                phuong_thuc_chung_nhan, nguon_goc_nhap_khau_sxtn, ma_loai_hinh_s,
                ma_nhom_san_pham_ppp, ma_nguon_goc_tl, quy_chuan_ky_thuat, ghi_chu_qcvn,
                trang_thai, cap_gcn, cap_tbp, last_edit_by_id, last_edit
             ) VALUES (
                :did, :stt, :tensp_id, :sp_vn, :sp_en, :kh, :nh,
                :ttbs, :ma_hs, :hsx_id, :hsx_vn, :hsx_en,
                :pt, :ng, :ma_s,
                :ppp, :tl, :qcvn, :gc_qcvn,
                :tt, 1, :cap_tbp, :uid, :uname
             )'
        );
        $stmt->execute([
            ':did' => $dossierId,
            ':stt' => $stt,
            ':tensp_id' => $data['tensp_id'] ?? null,
            ':sp_vn' => $data['ten_san_pham_vn'],
            ':sp_en' => $data['ten_san_pham_en'] ?? null,
            ':kh' => $data['ky_hieu'],
            ':nh' => $data['nhanhieu'] ?? null,
            ':ttbs' => $data['thong_tin_bo_sung'] ?? null,
            ':ma_hs' => $data['ma_hs'] ?? null,
            ':hsx_id' => $data['hsx_id'] ?? null,
            ':hsx_vn' => $data['hang_san_xuat_vn'] ?? null,
            ':hsx_en' => $data['hang_san_xuat_en'] ?? null,
            ':pt' => $data['phuong_thuc_chung_nhan'],
            ':ng' => $data['nguon_goc_nhap_khau_sxtn'] ?? null,
            ':ma_s' => $data['ma_loai_hinh_s'] ?? 'A',
            ':ppp' => ($data['ma_nhom_san_pham_ppp'] ?? '') !== '' ? $data['ma_nhom_san_pham_ppp'] : null,
            ':tl' => ($data['ma_nguon_goc_tl'] ?? '') !== '' ? $data['ma_nguon_goc_tl'] : null,
            ':qcvn' => !empty($qcvnList) ? implode(', ', $qcvnList) : null,
            ':gc_qcvn' => $data['ghi_chu_qcvn'] ?? null,
            ':tt' => $data['trang_thai'] ?? 'Đăng ký mới',
            ':cap_tbp' => (int) ($data['cap_tbp'] ?? 1),
            ':uid' => ($data['last_edit_by_id'] ?? 0) > 0 ? (int) $data['last_edit_by_id'] : null,
            ':uname' => $data['last_edit'] ?? null,
        ]);
        $pid = (int) $db->lastInsertId();

        // Tạo bản ghi GCN tạm
        $tempGcn = CertificateCodeService::generateTempGcn(
            $pid,
            (string) ($data['ma_loai_hinh_s'] ?? 'A'),
            (string) ($data['ma_nhom_san_pham_ppp'] ?? ''),
            (string) ($data['ma_nguon_goc_tl'] ?? '')
        );
        $db->prepare('INSERT INTO cnhq_certificates (product_id, so_gcn, is_temp_gcn) VALUES (:pid, :gcn, 1)')
            ->execute([':pid' => $pid, ':gcn' => $tempGcn]);

        if (!empty($qcvnList)) {
            $this->replaceProductQcvns($db, $pid, $qcvnList);
        }
        if (!empty($data['factories']) && is_array($data['factories'])) {
            $this->replaceProductFactories($db, $pid, $data['factories']);
        }
        if (!empty($data['test_reports']) && is_array($data['test_reports'])) {
            $this->replaceProductTestReports($db, $pid, $data['test_reports']);
        }
        if (is_array($data['pt7_lot'] ?? null)) {
            $this->replaceProductPt7($db, $pid, $data['pt7_lot']);
        }

        // Ghi nhận dòng ý kiến khởi tạo "Tiếp nhận hồ sơ" theo từng sản phẩm (khớp frmTiepNhan.vb / frmCopySp.vb)
        $shsStmt = $db->prepare('SELECT so_ho_so FROM cnhq_dossiers WHERE id = :did LIMIT 1');
        $shsStmt->execute([':did' => $dossierId]);
        $soHoSo = (string) ($shsStmt->fetchColumn() ?: '');
        if ($soHoSo !== '') {
            CommentLogService::recordForProducts(
                $db,
                $dossierId,
                $soHoSo,
                [$pid],
                'Tiếp nhận hồ sơ',
                (string) ($data['last_edit'] ?? ''),
                null,
                0
            );
        }

        return $pid;
    }

    /** @param array<int, string> $qcvnList */
    private function replaceProductQcvns(PDO $db, int $productId, array $qcvnList): void
    {
        $db->prepare('DELETE FROM cnhq_product_qcvns WHERE product_id = :pid')->execute([':pid' => $productId]);
        if (empty($qcvnList)) {
            return;
        }
        $findId = $db->prepare('SELECT id FROM tblqcvn WHERE LOWER(TRIM(qcvn)) = LOWER(:q) LIMIT 1');
        $ins = $db->prepare('INSERT INTO cnhq_product_qcvns (product_id, qcvn_id, qcvn_code, sort_order) VALUES (:pid, :qid, :code, :ord)');
        $ord = 0;
        foreach ($qcvnList as $code) {
            $clean = trim($code);
            if ($clean === '') {
                continue;
            }
            $ord++;
            $findId->execute([':q' => $clean]);
            $qid = $findId->fetchColumn();
            $ins->execute([
                ':pid' => $productId,
                ':qid' => $qid ? (int) $qid : null,
                ':code' => $clean,
                ':ord' => $ord,
            ]);
        }
    }

    /** @param array<int, array<string, mixed>> $factories */
    private function replaceProductFactories(PDO $db, int $productId, array $factories): void
    {
        $db->prepare('DELETE FROM cnhq_product_factories WHERE product_id = :pid')->execute([':pid' => $productId]);
        $ins = $db->prepare(
            'INSERT INTO cnhq_product_factories (
                product_id, chung_chi_id, sort_order, nha_may_san_xuat, dia_chi_noi_san_xuat,
                so_gcn_iso_pt1, ngay_cap_iso_pt1, ngay_het_han_iso_pt1, to_chuc_cap_iso_pt1, loai_chung_chi
             ) VALUES (:pid, :cc_id, :ord, :nm, :dc, :iso, :nc, :nhh, :tc, :loai)'
        );
        $ord = 0;
        foreach ($factories as $f) {
            $nm = $this->nullIfEmpty($f['nha_may_san_xuat'] ?? null);
            $iso = $this->nullIfEmpty($f['so_gcn_iso_pt1'] ?? null);
            if ($nm === null && $iso === null) {
                continue;
            }
            $ord++;
            $ins->execute([
                ':pid' => $productId,
                ':cc_id' => $this->nullableInt($f['chung_chi_id'] ?? null),
                ':ord' => $ord,
                ':nm' => $nm,
                ':dc' => $this->nullIfEmpty($f['dia_chi_noi_san_xuat'] ?? null),
                ':iso' => $iso,
                ':nc' => $this->nullableDate($f['ngay_cap_iso_pt1'] ?? null),
                ':nhh' => $this->nullableDate($f['ngay_het_han_iso_pt1'] ?? null),
                ':tc' => $this->nullIfEmpty($f['to_chuc_cap_iso_pt1'] ?? null),
                ':loai' => $this->nullIfEmpty($f['loai_chung_chi'] ?? null),
            ]);
        }
    }

    /** @param array<int, array<string, mixed>> $reports */
    private function replaceProductTestReports(PDO $db, int $productId, array $reports): void
    {
        $db->prepare('DELETE FROM cnhq_product_test_reports WHERE product_id = :pid')->execute([':pid' => $productId]);
        $ins = $db->prepare(
            'INSERT INTO cnhq_product_test_reports (
                product_id, dvdk_id, sort_order, ten_don_vi_do_kiem_vn, ten_don_vi_do_kiem_en,
                nguon_goc_sp_mau, serial_mau_san_pham_do_kiem, so_ket_qua_do_kiem, ngay_cap_ket_qua_do
             ) VALUES (:pid, :dvdk_id, :ord, :vn, :en, :ng, :serial, :so, :ngay)'
        );
        $ord = 0;
        foreach ($reports as $r) {
            $vn = $this->nullIfEmpty($r['ten_don_vi_do_kiem_vn'] ?? null);
            $so = $this->nullIfEmpty($r['so_ket_qua_do_kiem'] ?? null);
            if ($vn === null && $so === null) {
                continue;
            }
            $ord++;
            $ins->execute([
                ':pid' => $productId,
                ':dvdk_id' => $this->nullableInt($r['dvdk_id'] ?? null),
                ':ord' => $ord,
                ':vn' => $vn,
                ':en' => $this->nullIfEmpty($r['ten_don_vi_do_kiem_en'] ?? null),
                ':ng' => $this->nullIfEmpty($r['nguon_goc_sp_mau'] ?? null),
                ':serial' => $this->nullIfEmpty($r['serial_mau_san_pham_do_kiem'] ?? null),
                ':so' => $so,
                ':ngay' => $this->nullableDate($r['ngay_cap_ket_qua_do'] ?? null),
            ]);
        }
    }

    /** @param array<string, mixed> $pt7 */
    private function replaceProductPt7(PDO $db, int $productId, array $pt7): void
    {
        $stmt = $db->prepare(
            'INSERT INTO cnhq_product_pt7_lots (
                product_id, so_dang_ky_ktcl_pt7, ngay_xac_nhan_dang_ky_ktcl_pt7,
                so_luong_sp_cua_lo_hang_pt7, ghi_chu_thong_tin_lo_hang_pt7
             ) VALUES (:pid, :dk, :ngay_dk, :qty, :gc)
             ON DUPLICATE KEY UPDATE
                so_dang_ky_ktcl_pt7 = VALUES(so_dang_ky_ktcl_pt7),
                ngay_xac_nhan_dang_ky_ktcl_pt7 = VALUES(ngay_xac_nhan_dang_ky_ktcl_pt7),
                so_luong_sp_cua_lo_hang_pt7 = VALUES(so_luong_sp_cua_lo_hang_pt7),
                ghi_chu_thong_tin_lo_hang_pt7 = VALUES(ghi_chu_thong_tin_lo_hang_pt7)'
        );
        $stmt->execute([
            ':pid' => $productId,
            ':dk' => $this->nullIfEmpty($pt7['so_dang_ky_ktcl_pt7'] ?? null),
            ':ngay_dk' => $this->nullableDate($pt7['ngay_xac_nhan_dang_ky_ktcl_pt7'] ?? null),
            ':qty' => $this->nullableInt($pt7['so_luong_sp_cua_lo_hang_pt7'] ?? null),
            ':gc' => $this->nullIfEmpty($pt7['ghi_chu_thong_tin_lo_hang_pt7'] ?? null),
        ]);

        $sel = $db->prepare('SELECT id FROM cnhq_product_pt7_lots WHERE product_id = :pid LIMIT 1');
        $sel->execute([':pid' => $productId]);
        $lotId = (int) $sel->fetchColumn();

        if (isset($pt7['docs']) && is_array($pt7['docs'])) {
            $db->prepare('DELETE FROM cnhq_product_pt7_docs WHERE pt7_lot_id = :lid')->execute([':lid' => $lotId]);
            $insDoc = $db->prepare(
                'INSERT INTO cnhq_product_pt7_docs (pt7_lot_id, doc_type, so_chung_tu, ngay_chung_tu, sort_order)
                 VALUES (:lid, :type, :so, :ngay, :ord)'
            );
            $ord = 0;
            foreach ($pt7['docs'] as $doc) {
                $type = strtoupper(trim((string) ($doc['doc_type'] ?? 'TKHQ')));
                if (!in_array($type, ['TKHQ', 'HOA_DON'], true)) {
                    continue;
                }
                $so = $this->nullIfEmpty($doc['so_chung_tu'] ?? null);
                $ngay = $this->nullableDate($doc['ngay_chung_tu'] ?? null);
                if ($so === null && $ngay === null) {
                    continue;
                }
                $ord++;
                $insDoc->execute([':lid' => $lotId, ':type' => $type, ':so' => $so, ':ngay' => $ngay, ':ord' => $ord]);
            }
        }
    }

    /** @return array<int, array{doc_type: string, so_chung_tu: ?string, ngay_chung_tu: ?string}> */
    private function extractSinglePt7Doc(Request $request): array
    {
        $docs = [];
        $soTk = $this->nullIfEmpty($request->input('so_to_khai_hai_quan_pt7'));
        $ngayTk = $this->nullableDate($request->input('ngay_to_khai_hai_quan_pt7'));
        if ($soTk !== null || $ngayTk !== null) {
            $docs[] = ['doc_type' => 'TKHQ', 'so_chung_tu' => $soTk, 'ngay_chung_tu' => $ngayTk];
        }
        $soHd = $this->nullIfEmpty($request->input('so_hoa_don_pt7'));
        $ngayHd = $this->nullableDate($request->input('ngay_hoa_don_pt7'));
        if ($soHd !== null || $ngayHd !== null) {
            $docs[] = ['doc_type' => 'HOA_DON', 'so_chung_tu' => $soHd, 'ngay_chung_tu' => $ngayHd];
        }
        return $docs;
    }

    private function recordStatusHistory(
        PDO $db,
        int $dossierId,
        ?int $batchId,
        ?int $productId,
        ?string $from,
        string $to,
        string $action,
        int $actorId,
        string $actorName,
        ?string $reason = null
    ): void {
        $db->prepare(
            'INSERT INTO cnhq_status_history (dossier_id, batch_id, product_id, from_status, to_status, action, actor_id, actor_name, reason)
             VALUES (:did, :bid, :pid, :from_st, :to_st, :act, :uid, :uname, :reason)'
        )->execute([
            ':did' => $dossierId,
            ':bid' => $batchId,
            ':pid' => $productId,
            ':from_st' => $from,
            ':to_st' => $to,
            ':act' => $action,
            ':uid' => $actorId > 0 ? $actorId : null,
            ':uname' => $actorName,
            ':reason' => $reason,
        ]);
    }

    /** @return array{them_y_kien: bool, sua_y_kien: bool, xoa_y_kien: bool} */
    private function getCommentGlobalFlags(PDO $pdo): array
    {
        $row = $pdo->query('SELECT them_y_kien, sua_y_kien, xoa_y_kien FROM tblcauhinh ORDER BY id ASC LIMIT 1')->fetch();
        if (!is_array($row)) {
            return ['them_y_kien' => true, 'sua_y_kien' => false, 'xoa_y_kien' => false];
        }
        return [
            'them_y_kien' => (bool) $row['them_y_kien'],
            'sua_y_kien' => (bool) $row['sua_y_kien'],
            'xoa_y_kien' => (bool) $row['xoa_y_kien'],
        ];
    }

    private function isSuperAdmin(Request $request): bool
    {
        return in_array('SUPER_ADMIN', $request->user['roles'] ?? [], true);
    }

    private function isFinishedSummary(string $summary): bool
    {
        if ($summary === '') {
            return false;
        }
        foreach (explode(' | ', $summary) as $st) {
            if (!in_array(trim($st), self::TERMINAL_STATUSES, true)) {
                return false;
            }
        }
        return true;
    }

    private function isValidDate(string $val): bool
    {
        $dt = \DateTimeImmutable::createFromFormat('!Y-m-d', $val);
        return $dt instanceof \DateTimeImmutable && $dt->format('Y-m-d') === $val;
    }

    /**
     * Chuẩn hóa ngày từ Excel (YYYY-MM-DD, dd/MM/yyyy, dd-MM-yyyy, hoặc Excel serial number) về YYYY-MM-DD.
     */
    private function normalizeImportDate(string $val): ?string
    {
        $s = trim($val);
        if ($s === '') {
            return null;
        }
        if ($this->isValidDate($s)) {
            return $s;
        }
        // Bỏ phần giờ nếu có (VD "2026-11-20 00:00:00" hoặc "20/11/2026 00:00")
        if (preg_match('/^(\d{4}[-\/]\d{1,2}[-\/]\d{1,2})\s+\d{1,2}:\d{2}/', $s, $m) === 1) {
            $s = $m[1];
        } elseif (preg_match('/^(\d{1,2}[-\/]\d{1,2}[-\/]\d{4})\s+\d{1,2}:\d{2}/', $s, $m) === 1) {
            $s = $m[1];
        }

        if (preg_match('/^(\d{4})[-\/](\d{1,2})[-\/](\d{1,2})$/', $s, $m) === 1) {
            $cand = sprintf('%04d-%02d-%02d', (int) $m[1], (int) $m[2], (int) $m[3]);
            return $this->isValidDate($cand) ? $cand : null;
        }
        if (preg_match('/^(\d{1,2})[-\/](\d{1,2})[-\/](\d{4})$/', $s, $m) === 1) {
            $cand = sprintf('%04d-%02d-%02d', (int) $m[3], (int) $m[2], (int) $m[1]);
            return $this->isValidDate($cand) ? $cand : null;
        }
        if (is_numeric($s) && (float) $s > 20000 && (float) $s < 2958465) {
            return XlsxService::excelSerialToYmd((float) $s);
        }
        return null;
    }

    /**
     * @return array{headers: array<int, string>, rows: array<int, array<string, string>>}
     */
    private function parseDelimitedTextServer(string $text): array
    {
        $clean = preg_replace('/^\x{FEFF}/u', '', $text) ?? $text;
        $clean = trim($clean);
        if ($clean === '') {
            return ['headers' => [], 'rows' => []];
        }
        $firstLine = strtok($clean, "\r\n") ?: '';
        $delimiter = str_contains($firstLine, "\t") ? "\t" : (substr_count($firstLine, ';') > substr_count($firstLine, ',') ? ';' : ',');

        $stream = fopen('php://temp', 'r+');
        if ($stream === false) {
            return ['headers' => [], 'rows' => []];
        }
        fwrite($stream, $clean);
        rewind($stream);

        $matrix = [];
        while (($cols = fgetcsv($stream, 0, $delimiter)) !== false) {
            if (empty($cols) || (count($cols) === 1 && trim((string) $cols[0]) === '')) {
                continue;
            }
            $matrix[] = array_map(static fn (mixed $v): string => trim((string) $v), $cols);
        }
        fclose($stream);

        if (count($matrix) < 2) {
            return ['headers' => $matrix[0] ?? [], 'rows' => []];
        }

        $headers = array_map(static fn (string $h): string => mb_strtolower(trim($h), 'UTF-8'), $matrix[0]);
        $rows = [];
        for ($i = 1; $i < count($matrix); $i++) {
            $obj = [];
            $nonEmpty = false;
            foreach ($headers as $cIdx => $hKey) {
                if ($hKey === '') {
                    continue;
                }
                $val = $matrix[$i][$cIdx] ?? '';
                if ($val !== '') {
                    $nonEmpty = true;
                }
                $obj[$hKey] = $val;
            }
            if ($nonEmpty) {
                $rows[] = $obj;
            }
        }
        return [
            'headers' => array_values(array_filter($headers, static fn (string $h): bool => $h !== '')),
            'rows' => $rows,
        ];
    }

    /**
     * @param array<string, mixed> $raw
     * @param array<string, array<string, mixed>> $ccMap
     * @return array<int, array<string, mixed>>
     */
    private function parseImportFactories(array $raw, array $ccMap): array
    {
        $splitHash = static fn (string $val): array => trim($val) === ''
            ? []
            : array_map(static fn (string $x): string => trim($x), explode('#*', $val));

        $nms = $splitHash((string) ($raw['nha_may_san_xuat'] ?? ''));
        $dcs = $splitHash((string) ($raw['dia_chi_noi_san_xuat'] ?? ''));
        $isos = $splitHash((string) ($raw['so_gcn_iso_pt1'] ?? ''));
        $ncs = $splitHash((string) ($raw['ngay_cap_iso_pt1'] ?? ''));
        $nhhs = $splitHash((string) ($raw['ngay_het_han_iso_pt1'] ?? ''));
        $tccs = $splitHash((string) ($raw['to_chuc_cap_iso_pt1'] ?? ''));
        $loais = $splitHash((string) ($raw['loai_chung_chi'] ?? ''));

        $count = max(count($nms), count($dcs), count($isos));
        if ($count === 0) {
            return [];
        }

        $out = [];
        for ($i = 0; $i < $count; $i++) {
            $nm = $nms[$i] ?? '';
            $iso = $isos[$i] ?? '';
            $dc = $dcs[$i] ?? '';
            if ($nm === '' && $iso === '') {
                continue;
            }
            $ccMatch = $iso !== '' ? ($ccMap[mb_strtolower($iso, 'UTF-8')] ?? null) : null;
            $nc = $this->normalizeImportDate($ncs[$i] ?? '') ?? ($ccMatch ? $this->normalizeImportDate((string) ($ccMatch['ngay_cap_iso_pt1'] ?? '')) : null);
            $nhh = $this->normalizeImportDate($nhhs[$i] ?? '') ?? ($ccMatch ? $this->normalizeImportDate((string) ($ccMatch['ngay_het_han_iso_pt1'] ?? '')) : null);

            $out[] = [
                'chung_chi_id' => $ccMatch ? (int) $ccMatch['id'] : null,
                'nha_may_san_xuat' => $nm !== '' ? $nm : ($ccMatch['nha_may_san_xuat'] ?? null),
                'dia_chi_noi_san_xuat' => $dc !== '' ? $dc : ($ccMatch['dia_chi_noi_san_xuat'] ?? null),
                'so_gcn_iso_pt1' => $iso !== '' ? $iso : null,
                'ngay_cap_iso_pt1' => $nc,
                'ngay_het_han_iso_pt1' => $nhh,
                'to_chuc_cap_iso_pt1' => ($tccs[$i] ?? '') !== '' ? $tccs[$i] : ($ccMatch['to_chuc_cap_iso_pt1'] ?? null),
                'loai_chung_chi' => ($loais[$i] ?? '') !== '' ? $loais[$i] : ($ccMatch['loai_chung_chi'] ?? null),
            ];
        }
        return $out;
    }

    /**
     * @param array<string, mixed> $raw
     * @param array<string, array<string, mixed>> $dvdkMap
     * @param array<int, string> $warnings
     * @return array<int, array<string, mixed>>
     */
    private function parseImportTestReports(array $raw, array $dvdkMap, array &$warnings, int $rowNo): array
    {
        $splitHash = static fn (string $val): array => trim($val) === ''
            ? []
            : array_map(static fn (string $x): string => trim($x), explode('#*', $val));

        $sos = $splitHash((string) ($raw['so_ket_qua_do_kiem'] ?? ''));
        $ngays = $splitHash((string) ($raw['ngay_cap_ket_qua_do'] ?? ''));
        $vns = $splitHash((string) ($raw['ten_don_vi_do_kiem_vn'] ?? ''));
        $ens = $splitHash((string) ($raw['ten_don_vi_do_kiem_en'] ?? ''));

        $count = max(count($sos), count($vns));
        if ($count === 0) {
            return [];
        }

        $out = [];
        for ($i = 0; $i < $count; $i++) {
            $so = $sos[$i] ?? '';
            $vn = $vns[$i] ?? ($vns[0] ?? '');
            if ($so === '' && $vn === '') {
                continue;
            }
            $dvMatch = $vn !== '' ? ($dvdkMap[mb_strtolower($vn, 'UTF-8')] ?? null) : null;
            if ($vn !== '' && !$dvMatch) {
                $warnings[] = "Dòng {$rowNo}: Đơn vị đo kiểm '{$vn}' chưa có trong Danh mục Đơn vị đo kiểm.";
            }
            $out[] = [
                'dvdk_id' => $dvMatch ? (int) $dvMatch['id'] : null,
                'ten_don_vi_do_kiem_vn' => $vn !== '' ? $vn : null,
                'ten_don_vi_do_kiem_en' => ($ens[$i] ?? '') !== '' ? $ens[$i] : ($dvMatch['ten_don_vi_do_kiem_en'] ?? null),
                'so_ket_qua_do_kiem' => $so !== '' ? $so : null,
                'ngay_cap_ket_qua_do' => $this->normalizeImportDate($ngays[$i] ?? ($ngays[0] ?? '')),
            ];
        }
        return $out;
    }

    /**
     * @param array<string, mixed> $raw
     * @return array<int, array{doc_type: string, so_chung_tu: ?string, ngay_chung_tu: ?string}>
     */
    private function parseImportPt7Docs(array $raw): array
    {
        $splitHash = static fn (string $val): array => trim($val) === ''
            ? []
            : array_map(static fn (string $x): string => trim($x), explode('#*', $val));

        $docs = [];
        $tkSos = $splitHash((string) ($raw['so_to_khai_hai_quan_pt7'] ?? ''));
        $tkNgays = $splitHash((string) ($raw['ngay_to_khai_hai_quan_pt7'] ?? ''));
        $tkMax = max(count($tkSos), count($tkNgays));
        for ($i = 0; $i < $tkMax; $i++) {
            $so = $tkSos[$i] ?? '';
            $ng = $this->normalizeImportDate($tkNgays[$i] ?? ($tkNgays[0] ?? ''));
            if ($so !== '' || $ng !== null) {
                $docs[] = ['doc_type' => 'TKHQ', 'so_chung_tu' => $so !== '' ? $so : null, 'ngay_chung_tu' => $ng];
            }
        }

        $hdSos = $splitHash((string) ($raw['so_hoa_don_pt7'] ?? ''));
        $hdNgays = $splitHash((string) ($raw['ngay_hoa_don_pt7'] ?? ''));
        $hdMax = max(count($hdSos), count($hdNgays));
        for ($i = 0; $i < $hdMax; $i++) {
            $so = $hdSos[$i] ?? '';
            $ng = $this->normalizeImportDate($hdNgays[$i] ?? ($hdNgays[0] ?? ''));
            if ($so !== '' || $ng !== null) {
                $docs[] = ['doc_type' => 'HOA_DON', 'so_chung_tu' => $so !== '' ? $so : null, 'ngay_chung_tu' => $ng];
            }
        }

        return $docs;
    }

    private function nullableDate(mixed $val): ?string
    {
        $s = trim((string) ($val ?? ''));
        if ($s === '') {
            return null;
        }
        if (!$this->isValidDate($s)) {
            Response::error('VALIDATION_ERROR', "Giá trị ngày '{$s}' phải đúng định dạng YYYY-MM-DD.", 422);
        }
        return $s;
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

    /**
     * Khi mở chi tiết hồ sơ, tự động chuyển trạng thái bắt đầu bằng "Chờ ..." -> "Đang ..." và set is_read = 1
     * theo đúng vai trò đang phụ trách bước đó (tránh NXL tự mở làm khóa bước chờ của NTĐ/LĐ).
     *
     * @param array<string, mixed> $dossier
     * @param array<string, mixed> $user
     */
    private function autoTransitionWaitingOnAccess(PDO $pdo, array $dossier, array $user): void
    {
        $dossierId = (int) ($dossier['id'] ?? 0);
        if ($dossierId <= 0) {
            return;
        }
        $uid = (int) ($user['id'] ?? 0);
        $hoten = mb_strtolower(trim((string) ($user['hoten'] ?? '')), 'UTF-8');
        $perms = (array) ($user['permissions'] ?? []);

        $nxlId = (int) ($dossier['nguoi_xu_ly_id'] ?? 0);
        $nxlName = mb_strtolower(trim((string) ($dossier['nguoi_xu_ly'] ?? '')), 'UTF-8');
        $ntdId = (int) ($dossier['nguoi_tham_dinh_id'] ?? 0);
        $ntdName = mb_strtolower(trim((string) ($dossier['nguoi_tham_dinh'] ?? '')), 'UTF-8');

        $isAssignedNxl = ($nxlId > 0 && $nxlId === $uid) || ($nxlName !== '' && $hoten !== '' && $nxlName === $hoten);
        $isAssignedNtd = ($ntdId > 0 && $ntdId === $uid) || ($ntdName !== '' && $hoten !== '' && $ntdName === $hoten);
        $canTdnb = $isAssignedNtd;
        $canPdnb = in_array('batch.approve_pdnb', $perms, true);
        $canTdtt = in_array('batch.approve_tdtt', $perms, true);

        // 1. Chờ xử lý -> Đang xử lý (khi NXL được phân công mở hồ sơ)
        if ($isAssignedNxl) {
            $u1 = $pdo->prepare("UPDATE cnhq_products SET trang_thai = 'Đang xử lý' WHERE dossier_id = :did AND trang_thai = 'Chờ xử lý'");
            $u1->execute([':did' => $dossierId]);
            if ($u1->rowCount() > 0) {
                $this->recordStatusHistory($pdo, $dossierId, null, null, 'Chờ xử lý', 'Đang xử lý', 'AUTO_OPEN_NXL', $uid, (string) ($user['hoten'] ?? ''), 'NXL truy cập hồ sơ (tự động Chờ xử lý -> Đang xử lý)');
            }
        }

        // 2. Chờ thẩm định -> Đang thẩm định + is_read = 1 (khi NTĐ mở hồ sơ)
        if ($canTdnb) {
            $bStmt = $pdo->prepare("SELECT id FROM cnhq_approval_batches WHERE dossier_id = :did AND trang_thai = 'Chờ thẩm định'");
            $bStmt->execute([':did' => $dossierId]);
            foreach ($bStmt->fetchAll(PDO::FETCH_COLUMN) as $bid) {
                $bidInt = (int) $bid;
                $pdo->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Đang thẩm định', is_read = 1 WHERE id = :bid")->execute([':bid' => $bidInt]);
                $pdo->prepare("UPDATE cnhq_products SET trang_thai = 'Đang thẩm định' WHERE batch_id = :bid AND trang_thai = 'Chờ thẩm định'")->execute([':bid' => $bidInt]);
                $this->recordStatusHistory($pdo, $dossierId, $bidInt, null, 'Chờ thẩm định', 'Đang thẩm định', 'AUTO_OPEN_TDNB', $uid, (string) ($user['hoten'] ?? ''), 'NTĐ truy cập hồ sơ (đã đọc & chuyển Đang thẩm định)');
            }
        }

        // 3. Chờ phê duyệt nội bộ -> Đang phê duyệt nội bộ + is_read = 1 (khi LĐĐV mở hồ sơ)
        if ($canPdnb) {
            $bStmt = $pdo->prepare("SELECT id FROM cnhq_approval_batches WHERE dossier_id = :did AND trang_thai = 'Chờ phê duyệt nội bộ'");
            $bStmt->execute([':did' => $dossierId]);
            foreach ($bStmt->fetchAll(PDO::FETCH_COLUMN) as $bid) {
                $bidInt = (int) $bid;
                $pdo->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Đang phê duyệt nội bộ', is_read = 1 WHERE id = :bid")->execute([':bid' => $bidInt]);
                $pdo->prepare("UPDATE cnhq_products SET trang_thai = 'Đang phê duyệt nội bộ' WHERE batch_id = :bid AND trang_thai = 'Chờ phê duyệt nội bộ'")->execute([':bid' => $bidInt]);
                $this->recordStatusHistory($pdo, $dossierId, $bidInt, null, 'Chờ phê duyệt nội bộ', 'Đang phê duyệt nội bộ', 'AUTO_OPEN_PDNB', $uid, (string) ($user['hoten'] ?? ''), 'LĐĐV truy cập hồ sơ (đã đọc & chuyển Đang phê duyệt nội bộ)');
            }
        }

        // 4. Chờ thẩm định tập trung -> Đang thẩm định tập trung + is_read = 1 (khi TĐTT mở hồ sơ)
        if ($canTdtt) {
            $bStmt = $pdo->prepare("SELECT id FROM cnhq_approval_batches WHERE dossier_id = :did AND trang_thai = 'Chờ thẩm định tập trung'");
            $bStmt->execute([':did' => $dossierId]);
            foreach ($bStmt->fetchAll(PDO::FETCH_COLUMN) as $bid) {
                $bidInt = (int) $bid;
                $pdo->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Đang thẩm định tập trung', is_read = 1 WHERE id = :bid")->execute([':bid' => $bidInt]);
                $pdo->prepare("UPDATE cnhq_products SET trang_thai = 'Đang thẩm định tập trung' WHERE batch_id = :bid AND trang_thai = 'Chờ thẩm định tập trung'")->execute([':bid' => $bidInt]);
                $this->recordStatusHistory($pdo, $dossierId, $bidInt, null, 'Chờ thẩm định tập trung', 'Đang thẩm định tập trung', 'AUTO_OPEN_TDTT', $uid, (string) ($user['hoten'] ?? ''), 'TĐTT truy cập hồ sơ (đã đọc & chuyển Đang thẩm định tập trung)');
            }
        }
    }

    /**
     * Đánh giá quyền sửa chi tiết hồ sơ/sản phẩm:
     * - SUPER_ADMIN luôn được sửa.
     * - Trạng thái "Đăng ký mới": cho phép người tiếp nhận / có quyền sửa.
     * - Các trạng thái sau tiếp nhận: CHỈ NXL được phân công mới được sửa khi trạng thái là "Đang xử lý", "Chờ thẩm định" (hoặc bị trả lại).
     *
     * @param array<string, mixed> $dossier
     * @param array<int, array<string, mixed>> $products
     * @param array<string, mixed> $user
     * @return array{allowed: bool, reason: string}
     */
    private function evaluateEditDetailAccess(array $dossier, array $products, array $user): array
    {
        $roles = (array) ($user['roles'] ?? []);
        if (in_array('SUPER_ADMIN', $roles, true)) {
            return ['allowed' => true, 'reason' => ''];
        }

        $statuses = array_values(array_unique(array_map(static fn (array $p): string => trim((string) ($p['trang_thai'] ?? '')), $products)));
        if (empty($statuses) || (count($statuses) === 1 && $statuses[0] === 'Đăng ký mới')) {
            return ['allowed' => true, 'reason' => ''];
        }

        $uid = (int) ($user['id'] ?? 0);
        $hoten = mb_strtolower(trim((string) ($user['hoten'] ?? '')), 'UTF-8');
        $nxlId = (int) ($dossier['nguoi_xu_ly_id'] ?? 0);
        $nxlName = mb_strtolower(trim((string) ($dossier['nguoi_xu_ly'] ?? '')), 'UTF-8');
        $isAssignedNxl = ($nxlId > 0 && $nxlId === $uid) || ($nxlName !== '' && $hoten !== '' && $nxlName === $hoten);

        if (!$isAssignedNxl) {
            return [
                'allowed' => false,
                'reason' => 'Chỉ Người xử lý (NXL) được phân công mới có quyền chỉnh sửa chi tiết hồ sơ này.',
            ];
        }

        $editableStatuses = ['Đăng ký mới', 'Chờ xử lý', 'Đang xử lý', 'Chờ thẩm định', 'Thẩm định chưa nhất trí', 'Không phê duyệt', 'Không nhất trí'];
        $hasEditable = false;
        foreach ($statuses as $st) {
            if (in_array($st, $editableStatuses, true)) {
                $hasEditable = true;
                break;
            }
        }

        if (!$hasEditable) {
            return [
                'allowed' => false,
                'reason' => 'Hồ sơ chỉ được sửa khi ở trạng thái "Đang xử lý" hoặc "Chờ thẩm định" (hoặc khi bị trả lại).',
            ];
        }

        return ['allowed' => true, 'reason' => ''];
    }

    /**
     * @param array<string, mixed> $dossier
     * @param array<string, mixed> $user
     */
    private function assertCanEditDossierDetail(PDO $pdo, array $dossier, array $user, ?int $onlyProductId = null): void
    {
        if ($onlyProductId !== null && $onlyProductId > 0) {
            $stmt = $pdo->prepare('SELECT id, trang_thai FROM cnhq_products WHERE id = :pid AND dossier_id = :did');
            $stmt->execute([':pid' => $onlyProductId, ':did' => (int) $dossier['id']]);
            $products = $stmt->fetchAll();
        } else {
            $stmt = $pdo->prepare('SELECT id, trang_thai FROM cnhq_products WHERE dossier_id = :did');
            $stmt->execute([':did' => (int) $dossier['id']]);
            $products = $stmt->fetchAll();
        }

        $check = $this->evaluateEditDetailAccess($dossier, $products, $user);
        if (!$check['allowed']) {
            Response::error('EDIT_LOCKED_BY_WORKFLOW', $check['reason'], 403);
        }
    }

    /**
     * Đọc các trường Hợp đồng & Tiền thu trước của Combo 1 phần / Combo toàn phần (toàn bộ tùy chọn).
     *
     * @param array<string, mixed>|null $fallback
     * @return array{combo_hd: ?string, combo_dg: ?float, combo_so_hoa_don: ?string, combo_ngay_thu: ?string}
     */
    private function parseOptionalComboFields(Request $request, string $hinhthucCombo, ?array $fallback = null): array
    {
        if ($hinhthucCombo === 'Không Combo') {
            return [
                'combo_hd' => null,
                'combo_dg' => null,
                'combo_so_hoa_don' => null,
                'combo_ngay_thu' => null,
            ];
        }

        $hd = $this->nullIfEmpty($request->input('combo_hd', $fallback['combo_hd'] ?? null));
        $rawDg = $request->input('combo_dg', $fallback['combo_dg'] ?? null);
        $dg = null;
        if ($rawDg !== null && $rawDg !== '') {
            if (!is_numeric($rawDg) || (float) $rawDg < 0) {
                Response::error('VALIDATION_ERROR', 'Số tiền Combo đã thu phải là số không âm.', 422);
            }
            $dg = round((float) $rawDg, 2);
        }
        $soHd = $this->nullIfEmpty($request->input('combo_so_hoa_don', $fallback['combo_so_hoa_don'] ?? null));
        $rawNgay = $this->nullIfEmpty($request->input('combo_ngay_thu', $fallback['combo_ngay_thu'] ?? null));
        $ngayThu = null;
        if ($rawNgay !== null) {
            if (preg_match('/^\d{4}-\d{2}-\d{2}$/', $rawNgay) !== 1) {
                Response::error('VALIDATION_ERROR', 'Ngày thu tiền Combo phải đúng định dạng YYYY-MM-DD.', 422);
            }
            $ngayThu = $rawNgay;
        }

        return [
            'combo_hd' => $hd,
            'combo_dg' => $dg,
            'combo_so_hoa_don' => $soHd,
            'combo_ngay_thu' => $ngayThu,
        ];
    }
}
