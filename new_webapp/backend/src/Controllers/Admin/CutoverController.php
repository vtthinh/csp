<?php
declare(strict_types=1);

namespace App\Controllers\Admin;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Services\AuditLogService;
use App\Services\CounterService;
use ZipArchive;

/**
 * Công cụ Giai đoạn 5 & 6 (UAT & Cutover):
 * - Đối soát dữ liệu trực tiếp giữa bảng cũ (tblcnhq, tblbaophi) và bảng chuẩn hóa mới (cnhq_*).
 * - Đồng bộ an toàn giá trị tối thiểu cho bộ đếm nguyên tử cnhq_counters.
 * - Quản lý upload / tải về / xóa bộ file mẫu Word (.docx) thật trong backend/storage/templates/ (chặn Path Traversal).
 */
final class CutoverController
{
    /** @var array<string, array{file: string, label: string, placeholders: string}> */
    private const TEMPLATE_REGISTRY = [
        'bm04' => [
            'file' => 'BM04.docx',
            'label' => 'Phiếu tiếp nhận hồ sơ (BM04 — ưu tiên)',
            'placeholders' => '#sohs, #ngaytn, #dvdn, #dvhd, #tensp, #kyhieu, #nguongoc, #ptcn, #hinh_thuc_nop_hs, #nguoinop, #nguoitn, #ghichu, #yes, #no, #tt, #cpn, #lh1..#lh3, #mb, #mn, #mt, #hsgom1..#hsgom8',
        ],
        'bm01' => [
            'file' => 'BM01.docx',
            'label' => 'Phiếu tiếp nhận hồ sơ (BM01 — dự phòng)',
            'placeholders' => '#sohs, #ngaytn, #dvdn, #dvhd, #tensp, #kyhieu, #nguongoc, #hinh_thuc_nop_hs, #nguoinop, #nguoitn, #ghichu, #hsgom1..#hsgom8',
        ],
        'gcnnew' => [
            'file' => 'gcnnew.docx',
            'label' => 'Giấy chứng nhận hợp quy (Mẫu Thông tư 14/2026)',
            'placeholders' => '#sogcn, #spvn, #spen, #nhanhieu, #kyhieu, #hangsxvn, #hangsxen, #capchovn, #capchoen, #qctc, #notevn, #noteen, (#hieulucvn), (#hieulucen), #tungay, #fromday, #pt, (#stthq), TQC - T12345678, #chucdanh, #ldtt',
        ],
        'gcn' => [
            'file' => 'gcn.docx',
            'label' => 'Giấy chứng nhận hợp quy (Mẫu hiện hành cũ)',
            'placeholders' => '#sogcn, #spvn, #spen, #kyhieu, #hangsxvn, #hangsxen, #capchovn, #capchoen, #qctc, #notevn, #noteen, (#hieulucvn), (#hieulucen), #noicapvn, #noicapen, #tungay, #fromday, #pt, #chucdanh, #ldtt',
        ],
        'tbp' => [
            'file' => 'tbp.docx',
            'label' => 'Thông báo nộp tiền phí CNHQ (TBP)',
            'placeholders' => '#sotbp, #so_thong_bao_nop_tien, #ngaytbp, #ngaybg, #donvibaophi, #diachi, #mst, #email, #bank, #sotienbangchu, #cacsogcn, #chucdanh, #ldtt (+ bảng phí tự chèn dòng)',
        ],
        'bg' => [
            'file' => 'bg.docx',
            'label' => 'Báo giá dịch vụ (BG — ưu tiên)',
            'placeholders' => '#sobg, #sotn, #ngaybg, #ngaytn, #dvbp, #sotienbangchu (+ bảng phí tự chèn dòng)',
        ],
        'tbg' => [
            'file' => 'tbg.docx',
            'label' => 'Thông báo giá dịch vụ (TBG — dự phòng)',
            'placeholders' => '#sobg, #sotn, #ngaybg, #ngaytn, #donvibaophi, #sotienbangchu, #sotiendot1 (+ bảng phí tự chèn dòng)',
        ],
        'pdghs' => [
            'file' => 'pdghs.docx',
            'label' => 'Phiếu đánh giá hồ sơ (PĐGHS)',
            'placeholders' => '#sohoso, #tendn, #nguoi_lien_he, #so_dien_thoai, #ngaytn, #ngaydg, #ten_san_pham_vn, #kyhieu, #hang_san_xuat_vn, #quy_chuan_ky_thuat, #nguongoc, #ppp, #nguoixl, #nguoitd, #so_gcn, #mien',
        ],
        'pdg7' => [
            'file' => 'pdg7.docx',
            'label' => 'Phiếu đề xuất thành lập đoàn đánh giá (PT7)',
            'placeholders' => '#sohoso, #tendn, #diachidn, #diachidg, #ngaytn, #ngaydg, #ngaydx, #kyhieu, #soluong, #sodkcl, #ngaydkcl, #sotk, #ngaytk, #truongdoan, #thanhvien, #ndx, #ptbp, #oto',
        ],
        'pdg1' => [
            'file' => 'pdg1.docx',
            'label' => 'Phiếu đề xuất thành lập đoàn đánh giá (PT1/PT3)',
            'placeholders' => '#sohoso, #tendn, #diachidn, #diachidg, #ngaytn, #ngaydg, #ngaydx, #kyhieu, #truongdoan, #thanhvien, #ndx, #ptbp, #oto',
        ],
        'pdg5' => [
            'file' => 'pdg5.docx',
            'label' => 'Phiếu đề xuất thành lập đoàn đánh giá (PT5)',
            'placeholders' => '#truongdoan, #thanhvien, #chucdanhtd, #chucdanhtv, #danhxung1, #danhxung2, #oto',
        ],
        'khdg7' => [
            'file' => 'khdg7.docx',
            'label' => 'Kế hoạch đánh giá & lấy mẫu (PT7)',
            'placeholders' => '#nam, #sohoso, #tendn, #diachidn, #diachidg, #ngaytn, #ngaydg, #kyhieu, #truongdoan, #thanhvien, #tenvt, #chucdanh, #ldtt',
        ],
        'khdg1' => [
            'file' => 'khdg1.docx',
            'label' => 'Kế hoạch đánh giá (PT1/PT3)',
            'placeholders' => '#nam, #sohoso, #tendn, #diachidn, #diachidg, #ngaytn, #ngaydg, #kyhieu, #truongdoan, #thanhvien, #tenvt, #chucdanh, #ldtt',
        ],
        'khdg5' => [
            'file' => 'khdg5.docx',
            'label' => 'Kế hoạch đánh giá (PT5)',
            'placeholders' => 'Mẫu tĩnh (khdg5.docx)',
        ],
        'qdct' => [
            'file' => 'qdct.docx',
            'label' => 'Quyết định cử đoàn công tác (QĐCT)',
            'placeholders' => '#nam, #tinh, #ngaydg, #dclm, #doandg',
        ],
        'bblv7' => [
            'file' => 'bblv7.docx',
            'label' => 'Biên bản làm việc & lấy mẫu PT7 (BBLV7)',
            'placeholders' => '#sohoso, #tendn, #diachidg, #tinh, #ngaytn, #ngaydg, #ngaybb, #truongdoan, #truongdoanCh, #daidien, #somau (+ bảng serial tự chèn dòng)',
        ],
        'bcdg7' => [
            'file' => 'bcdg7.docx',
            'label' => 'Báo cáo đánh giá & lấy mẫu PT7 (BCĐG7)',
            'placeholders' => '#sohoso, #tendn, #diachidg, #ngaytn, #ngaydg, #ngaybb, #truongdoan, #thanhvien, #daidien, #noidung, #dgtdn (+ bảng serial tự chèn dòng)',
        ],
    ];

    public function reconcile(Request $request): void
    {
        $pdo = Database::pdo();

        $srcDossiers = (int) $pdo->query("SELECT COUNT(DISTINCT COALESCE(NULLIF(TRIM(so_ho_so), ''), CONCAT('MISSING_SO_HO_SO_', id))) FROM tblcnhq")->fetchColumn();
        $dstDossiers = (int) $pdo->query('SELECT COUNT(*) FROM cnhq_dossiers')->fetchColumn();

        $srcProducts = (int) $pdo->query('SELECT COUNT(*) FROM tblcnhq')->fetchColumn();
        $dstProducts = (int) $pdo->query('SELECT COUNT(*) FROM cnhq_products')->fetchColumn();

        $srcOfficialGcn = (int) $pdo->query("SELECT COUNT(*) FROM tblcnhq WHERE so_gcn IS NOT NULL AND so_gcn <> '' AND LEFT(so_gcn, 1) IN ('A','B','C','Q')")->fetchColumn();
        $dstOfficialGcn = (int) $pdo->query('SELECT COUNT(*) FROM cnhq_certificates WHERE is_temp_gcn = 0')->fetchColumn();

        $srcFeeSum = round((float) $pdo->query('SELECT COALESCE(SUM(CASE WHEN Tick = 1 THEN COALESCE(thanhtien, 0) ELSE 0 END), 0) FROM tblbaophi')->fetchColumn(), 2);
        $dstFeeSum = round((float) $pdo->query('SELECT COALESCE(SUM(CASE WHEN is_active = 1 THEN COALESCE(thanhtien, 0) ELSE 0 END), 0) FROM cnhq_fee_notice_items')->fetchColumn(), 2);

        $counters = $pdo->query('SELECT counter_key, nam, current_value, updated_at FROM cnhq_counters ORDER BY counter_key ASC, nam DESC')->fetchAll();

        $anomSummary = $pdo->query(
            'SELECT anomaly_type, COUNT(*) AS cnt FROM cnhq_migration_anomalies GROUP BY anomaly_type ORDER BY cnt DESC'
        )->fetchAll();

        $recentAnoms = $pdo->query(
            'SELECT id, run_id, source_table, source_id, so_ho_so, anomaly_type, column_name, raw_value, detail, created_at
             FROM cnhq_migration_anomalies
             ORDER BY id DESC LIMIT 100'
        )->fetchAll();

        Response::ok([
            'reconciliation' => [
                'dossiers' => ['source' => $srcDossiers, 'target' => $dstDossiers, 'matched' => $srcDossiers === $dstDossiers],
                'products' => ['source' => $srcProducts, 'target' => $dstProducts, 'matched' => $srcProducts === $dstProducts],
                'official_gcn' => ['source' => $srcOfficialGcn, 'target' => $dstOfficialGcn, 'matched' => $srcOfficialGcn === $dstOfficialGcn],
                'fee_active_subtotal_vnd' => ['source' => $srcFeeSum, 'target' => $dstFeeSum, 'matched' => abs($srcFeeSum - $dstFeeSum) < 0.01],
            ],
            'counters' => $counters,
            'anomalies_summary' => $anomSummary,
            'recent_anomalies' => $recentAnoms,
            'environment' => [
                'php_version' => PHP_VERSION,
                'extensions' => [
                    'pdo_mysql' => extension_loaded('pdo_mysql'),
                    'zip' => extension_loaded('zip'),
                    'mbstring' => extension_loaded('mbstring'),
                    'json' => extension_loaded('json'),
                ],
                'templates_dir_writable' => is_writable($this->templatesDir()),
            ],
        ]);
    }

    public function syncCounters(Request $request): void
    {
        $pdo = Database::pdo();
        $counter = new CounterService($pdo);

        foreach ($pdo->query(
            "SELECT CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 2), '/', -1) AS UNSIGNED) AS nam,
                    MAX(CAST(SUBSTRING_INDEX(so_ho_so, '/', 1) AS UNSIGNED)) AS max_so
             FROM cnhq_dossiers
             WHERE so_ho_so REGEXP '^[0-9]+/[0-9]{4}/(MB|MT|MN)$'
             GROUP BY nam"
        ) as $r) {
            $counter->syncMinValue('SO_HO_SO:ALL', (int) $r['nam'], (int) $r['max_so']);
        }

        try {
            foreach ($pdo->query('SELECT nam, so_hien_tai FROM tb_bo_dem_so') as $r) {
                $counter->syncMinValue('SO_HO_SO:ALL', (int) $r['nam'], (int) $r['so_hien_tai']);
            }
        } catch (\Throwable) {
        }

        foreach ($pdo->query(
            "SELECT ma_i, YEAR(ngay_cap_gcn) AS nam, MAX(ma_nnnn) AS max_so
             FROM cnhq_certificates
             WHERE is_temp_gcn = 0 AND ma_i IN ('A','B','C','Q') AND ngay_cap_gcn IS NOT NULL AND ma_nnnn IS NOT NULL
             GROUP BY ma_i, nam"
        ) as $r) {
            $gcnKey = ((string) $r['ma_i'] === 'Q') ? 'SO_GCN:Q' : 'SO_GCN:ALL';
            $counter->syncMinValue($gcnKey, (int) $r['nam'], (int) $r['max_so']);
        }

        foreach ($pdo->query(
            "SELECT CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(so_thong_bao_nop_tien, '/', 2), '/', -1) AS UNSIGNED) AS nam,
                    UPPER(SUBSTRING_INDEX(so_thong_bao_nop_tien, 'BP-', -1)) AS suffix,
                    MAX(CAST(SUBSTRING_INDEX(so_thong_bao_nop_tien, '/', 1) AS UNSIGNED)) AS max_so
             FROM cnhq_fee_notices
             WHERE is_draft = 0 AND so_thong_bao_nop_tien REGEXP '^[0-9]+/[0-9]{4}/BP-(MB|MN|MT|TT)$'
             GROUP BY nam, suffix"
        ) as $r) {
            $tbpKey = ((string) $r['suffix'] === 'TT') ? 'SO_TBP:TT' : 'SO_TBP:ALL';
            $counter->syncMinValue($tbpKey, (int) $r['nam'], (int) $r['max_so']);
        }

        $maxVn = (int) $pdo->query("SELECT COALESCE(MAX(CAST(RIGHT(maquanly, 5) AS UNSIGNED)), 0) FROM tbldn1 WHERE LEFT(maquanly, 1) IN ('A','B','C') AND CHAR_LENGTH(maquanly) >= 8")->fetchColumn();
        $maxInt = (int) $pdo->query("SELECT COALESCE(MAX(CAST(RIGHT(maquanly, 5) AS UNSIGNED)), 0) FROM tbldn1 WHERE LEFT(maquanly, 1) = 'I' AND CHAR_LENGTH(maquanly) >= 8")->fetchColumn();
        $counter->syncMinValue('MA_QUAN_LY:VN', 0, $maxVn);
        $counter->syncMinValue('MA_QUAN_LY:INT', 0, $maxInt);

        AuditLogService::record($request, 'Đồng bộ giá trị tối thiểu cho bộ đếm cấp số tự động', 'cnhq_counters', $pdo);
        Response::ok(['message' => 'Đã đồng bộ an toàn bộ đếm cấp số tự động (không giảm lùi giá trị hiện tại).']);
    }

    public function listTemplates(Request $request): void
    {
        $dir = $this->templatesDir();
        $items = [];
        foreach (self::TEMPLATE_REGISTRY as $key => $meta) {
            $path = $dir . '/' . $meta['file'];
            $exists = is_file($path);
            $items[] = [
                'key' => $key,
                'file' => $meta['file'],
                'label' => $meta['label'],
                'placeholders' => $meta['placeholders'],
                'uploaded' => $exists,
                'size_bytes' => $exists ? (int) filesize($path) : 0,
                'updated_at' => $exists ? date('Y-m-d H:i:s', (int) filemtime($path)) : null,
            ];
        }
        Response::ok(['items' => $items]);
    }

    public function uploadTemplate(Request $request): void
    {
        $key = strtolower(trim((string) ($request->params['key'] ?? '')));
        if (!isset(self::TEMPLATE_REGISTRY[$key])) {
            Response::error('INVALID_TEMPLATE_KEY', 'Mã biểu mẫu không nằm trong danh sách cho phép.', 422);
        }

        $file = $_FILES['file'] ?? null;
        if (!is_array($file) || ($file['error'] ?? UPLOAD_ERR_NO_FILE) !== UPLOAD_ERR_OK) {
            Response::error('UPLOAD_ERROR', 'Vui lòng chọn file .docx hợp lệ để tải lên.', 422);
        }
        if ((int) ($file['size'] ?? 0) > 10 * 1024 * 1024) {
            Response::error('FILE_TOO_LARGE', 'File mẫu Word không được vượt quá 10 MB.', 422);
        }

        $tmpPath = (string) $file['tmp_name'];
        // Kiểm tra cấu trúc .docx thực sự (ZIP chứa word/document.xml)
        $zip = new ZipArchive();
        if ($zip->open($tmpPath) !== true || $zip->locateName('word/document.xml') === false) {
            if ($zip->status === ZipArchive::ER_OK) {
                $zip->close();
            }
            Response::error('INVALID_DOCX', 'Tệp tải lên không phải file Word (.docx) hợp lệ.', 422);
        }
        $zip->close();

        $dir = $this->templatesDir();
        if (!is_dir($dir)) {
            @mkdir($dir, 0775, true);
        }
        $dest = $dir . '/' . self::TEMPLATE_REGISTRY[$key]['file'];
        if (!move_uploaded_file($tmpPath, $dest) && !copy($tmpPath, $dest)) {
            Response::error('SAVE_FAILED', 'Không thể lưu file mẫu vào thư mục storage/templates/. Kiểm tra quyền ghi thư mục.', 500);
        }

        AuditLogService::record($request, sprintf('Tải lên file mẫu Word %s (%s)', self::TEMPLATE_REGISTRY[$key]['file'], self::TEMPLATE_REGISTRY[$key]['label']), 'templates');
        Response::ok(['message' => 'Đã tải lên file mẫu ' . self::TEMPLATE_REGISTRY[$key]['file'] . ' thành công.']);
    }

    public function downloadTemplate(Request $request): void
    {
        $key = strtolower(trim((string) ($request->params['key'] ?? '')));
        if (!isset(self::TEMPLATE_REGISTRY[$key])) {
            Response::error('INVALID_TEMPLATE_KEY', 'Mã biểu mẫu không hợp lệ.', 404);
        }
        $path = $this->templatesDir() . '/' . self::TEMPLATE_REGISTRY[$key]['file'];
        if (!is_file($path)) {
            Response::error('NOT_FOUND', 'Chưa có file mẫu tải lên cho biểu mẫu này.', 404);
        }
        $binary = (string) file_get_contents($path);
        http_response_code(200);
        header('Content-Type: application/vnd.openxmlformats-officedocument.wordprocessingml.document');
        header('Content-Disposition: attachment; filename="' . self::TEMPLATE_REGISTRY[$key]['file'] . '"');
        header('Content-Length: ' . strlen($binary));
        echo $binary;
        exit;
    }

    public function deleteTemplate(Request $request): void
    {
        $key = strtolower(trim((string) ($request->params['key'] ?? '')));
        if (!isset(self::TEMPLATE_REGISTRY[$key])) {
            Response::error('INVALID_TEMPLATE_KEY', 'Mã biểu mẫu không hợp lệ.', 422);
        }
        $path = $this->templatesDir() . '/' . self::TEMPLATE_REGISTRY[$key]['file'];
        if (is_file($path)) {
            @unlink($path);
            AuditLogService::record($request, 'Xóa file mẫu Word tùy chỉnh: ' . self::TEMPLATE_REGISTRY[$key]['file'], 'templates');
        }
        Response::ok(['message' => 'Đã gỡ file mẫu tùy chỉnh (hệ thống dùng lại mẫu chuẩn tích hợp).']);
    }

    private function templatesDir(): string
    {
        $dir = __DIR__ . '/../../../storage/templates';
        if (!is_dir($dir)) {
            @mkdir($dir, 0775, true);
        }
        return $dir;
    }
}
