<?php
declare(strict_types=1);

/**
 * Script ETL chuyển đổi dữ liệu từ tblcnhq + tblbaophi -> Hệ bảng chuẩn hóa cnhq_*.
 * Tối ưu hiệu năng cao cho cả DB Local và DB Remote (WAN) bằng Bulk Multi-Row Batch Insert.
 *
 * Cách chạy qua CLI:
 *   php new_webapp/backend/cli/migrate_tblcnhq.php
 *   php new_webapp/backend/cli/migrate_tblcnhq.php --batch-size=500
 *   php new_webapp/backend/cli/migrate_tblcnhq.php --only-new
 *   php new_webapp/backend/cli/migrate_tblcnhq.php --max-rows=1000
 *
 * Cách chạy qua Trình duyệt (bảo vệ bằng secret token trong config.local.php):
 *   https://domain/api/cli/migrate_tblcnhq.php?token=YOUR_SECRET_TOKEN
 *   (hoặc thêm &format=json để nhận JSON)
 *
 * ĐẶC TÍNH AN TOÀN:
 * - Chỉ ĐỌC bảng cũ (tblcnhq, tblbaophi, tblcanbo, tbldn1, tbltensp, tblhsx1, tblqcvn, tblchungchi, tbldvdk, tblserialgcn, tb_bo_dem_so).
 * - KHÔNG chỉnh sửa / xóa bất kỳ dòng nào trong các bảng tbl* cũ.
 * - Idempotent theo legacy_cnhq_id & legacy_baophi_id (chạy lại nhiều lần không trùng dữ liệu).
 */

use App\Core\Autoloader;
use App\Core\Config;
use App\Core\Database;
use App\Services\CounterService;

require_once __DIR__ . '/../src/Core/Autoloader.php';
Autoloader::register(__DIR__ . '/../src');

$config = require __DIR__ . '/../config/app.php';
Config::load($config);
date_default_timezone_set((string) Config::get('app.timezone', 'Asia/Ho_Chi_Minh'));

$isCli = (PHP_SAPI === 'cli');
$batchSize = 500;
$outputFormat = 'text';
$onlyNew = false;
$maxRows = 0;

if ($isCli) {
    foreach ($argv as $arg) {
        if (str_starts_with($arg, '--batch-size=')) {
            $batchSize = max(50, min(2000, (int) substr($arg, 13)));
        } elseif ($arg === '--json') {
            $outputFormat = 'json';
        } elseif ($arg === '--only-new') {
            $onlyNew = true;
        } elseif (str_starts_with($arg, '--max-rows=')) {
            $maxRows = max(0, (int) substr($arg, 11));
        }
    }
} else {
    $expectedToken = (string) Config::get('security.migrate_secret_token', '');
    $providedToken = (string) ($_GET['token'] ?? ($_SERVER['HTTP_X_MIGRATE_TOKEN'] ?? ''));

    if (
        $expectedToken === '' ||
        $expectedToken === 'CHANGE_ME_BEFORE_USING_WEB_MIGRATE' ||
        $providedToken === '' ||
        !hash_equals($expectedToken, $providedToken)
    ) {
        http_response_code(403);
        header('Content-Type: application/json; charset=utf-8');
        echo json_encode([
            'success' => false,
            'error' => [
                'code' => 'FORBIDDEN',
                'message' => 'Token bảo mật không hợp lệ hoặc chưa cấu hình migrate_secret_token trong config.local.php.',
            ],
        ], JSON_UNESCAPED_UNICODE);
        exit;
    }

    if (isset($_GET['batch_size'])) {
        $batchSize = max(50, min(2000, (int) $_GET['batch_size']));
    }
    if (($_GET['format'] ?? '') === 'json') {
        $outputFormat = 'json';
    }
    if (!empty($_GET['only_new'])) {
        $onlyNew = true;
    }
    if (isset($_GET['max_rows'])) {
        $maxRows = max(0, (int) $_GET['max_rows']);
    }
}

@set_time_limit(0);
@ini_set('memory_limit', '768M');

final class CnhqMigrator
{
    private PDO $pdo;
    private string $runId;
    private int $batchSize;
    private bool $showProgress;
    private bool $onlyNew;
    private int $maxRows;

    /** @var array<string, int> */
    private array $canboByName = [];
    /** @var array<string, int> */
    private array $dn1ByName = [];
    /** @var array<string, int> */
    private array $tenspByName = [];
    /** @var array<string, int> */
    private array $hsxByName = [];
    /** @var array<string, int> */
    private array $qcvnByCode = [];
    /** @var array<string, int> */
    private array $chungchiByNo = [];
    /** @var array<string, int> */
    private array $dvdkByName = [];
    /** @var array<string, int> */
    private array $serialByCode = [];

    /** @var array<string, int> so_ho_so => dossier_id */
    private array $dossierCache = [];
    /** @var array<int, int> dossier_id => evaluation_id */
    private array $evalCache = [];
    /** @var array<string, int> "dossier_id|batch_code" => batch_id */
    private array $batchCache = [];
    /** @var array<int, int> legacy_cnhq_id => product_id */
    private array $existingProductByLegacy = [];
    /** @var array<string, int> so_gcn => product_id */
    private array $seenGcnToProd = [];
    /** @var array<string, int> serial => product_id */
    private array $seenSerialToProd = [];
    /** @var array<string, int> "dossier_id|so_tbp" => fee_notice_id */
    private array $feeNoticeByDossierTbp = [];
    /** @var array<int, int> batch_id => fee_notice_id */
    private array $feeNoticeByBatch = [];
    /** @var array<int, int> dossier_id => fallback draft fee_notice_id */
    private array $feeNoticeByDossierFallback = [];
    /** @var array<int, array<int, bool>> */
    private array $seenSttByDossier = [];

    /** @var array<int, array<int, mixed>> */
    private array $anomalyQueue = [];
    /** @var array<string, int> */
    private array $anomalyCounts = [];

    private int $processedProducts = 0;
    private int $skippedProducts = 0;
    private int $processedFeeItems = 0;
    private int $batchesExecuted = 0;

    public function __construct(PDO $pdo, int $batchSize = 500, bool $showProgress = false, bool $onlyNew = false, int $maxRows = 0)
    {
        $this->pdo = $pdo;
        $this->batchSize = $batchSize;
        $this->showProgress = $showProgress;
        $this->onlyNew = $onlyNew;
        $this->maxRows = $maxRows;
        $this->runId = 'RUN_' . date('Ymd_His') . '_' . substr(bin2hex(random_bytes(3)), 0, 6);
    }

    /** @return array<string, mixed> */
    public function run(): array
    {
        $startedAt = microtime(true);
        $this->logProgress("Bắt đầu ETL ({$this->runId}) | batch_size={$this->batchSize}" . ($this->onlyNew ? ' | mode=only-new' : ' | mode=full-upsert'));

        $this->preloadLookups();
        $this->migrateTblCnhq();
        $this->migrateTblBaoPhi();

        $this->logProgress('Đang khởi tạo bộ đếm cnhq_counters...');
        $countersSynced = $this->initializeCounters();

        $this->logProgress('Đang đối soát số liệu trước/sau chuyển đổi...');
        $reconciliation = $this->buildReconciliationReport();

        return [
            'run_id' => $this->runId,
            'duration_seconds' => round(microtime(true) - $startedAt, 2),
            'batch_size' => $this->batchSize,
            'batches_executed' => $this->batchesExecuted,
            'processed_products' => $this->processedProducts,
            'skipped_products' => $this->skippedProducts,
            'processed_fee_items' => $this->processedFeeItems,
            'anomalies_total' => array_sum($this->anomalyCounts),
            'anomalies_by_type' => $this->anomalyCounts,
            'counters_initialized' => $countersSynced,
            'reconciliation' => $reconciliation,
        ];
    }

    private function preloadLookups(): void
    {
        $t0 = microtime(true);
        $this->logProgress('Đang nạp cache danh mục & trạng thái hiện có...');

        foreach ($this->pdo->query('SELECT id, hoten FROM tblcanbo') as $r) {
            $k = $this->normKey((string) ($r['hoten'] ?? ''));
            if ($k !== '') {
                $this->canboByName[$k] = (int) $r['id'];
            }
        }
        foreach ($this->pdo->query('SELECT id, don_vi_de_nghi_cnhq_vn FROM tbldn1') as $r) {
            $k = $this->normKey((string) ($r['don_vi_de_nghi_cnhq_vn'] ?? ''));
            if ($k !== '') {
                $this->dn1ByName[$k] = (int) $r['id'];
            }
        }
        foreach ($this->pdo->query('SELECT id, ten_san_pham_vn FROM tbltensp') as $r) {
            $k = $this->normKey((string) ($r['ten_san_pham_vn'] ?? ''));
            if ($k !== '') {
                $this->tenspByName[$k] = (int) $r['id'];
            }
        }
        foreach ($this->pdo->query('SELECT id, hang_san_xuat_vn FROM tblhsx1') as $r) {
            $k = $this->normKey((string) ($r['hang_san_xuat_vn'] ?? ''));
            if ($k !== '') {
                $this->hsxByName[$k] = (int) $r['id'];
            }
        }
        foreach ($this->pdo->query('SELECT id, qcvn FROM tblqcvn') as $r) {
            $k = $this->normKey((string) ($r['qcvn'] ?? ''));
            if ($k !== '') {
                $this->qcvnByCode[$k] = (int) $r['id'];
            }
        }
        foreach ($this->pdo->query('SELECT id, so_gcn_iso_pt1 FROM tblchungchi') as $r) {
            $k = $this->normKey((string) ($r['so_gcn_iso_pt1'] ?? ''));
            if ($k !== '') {
                $this->chungchiByNo[$k] = (int) $r['id'];
            }
        }
        foreach ($this->pdo->query('SELECT id, ten_don_vi_do_kiem_vn FROM tbldvdk') as $r) {
            $k = $this->normKey((string) ($r['ten_don_vi_do_kiem_vn'] ?? ''));
            if ($k !== '') {
                $this->dvdkByName[$k] = (int) $r['id'];
            }
        }
        foreach ($this->pdo->query('SELECT id, so_serial_phoi_gcn FROM tblserialgcn') as $r) {
            $k = trim((string) ($r['so_serial_phoi_gcn'] ?? ''));
            if ($k !== '') {
                $this->serialByCode[$k] = (int) $r['id'];
            }
        }

        // Nạp cache bảng đích để tránh SELECT lẻ từng dòng qua mạng WAN
        foreach ($this->pdo->query('SELECT id, so_ho_so FROM cnhq_dossiers') as $r) {
            $this->dossierCache[(string) $r['so_ho_so']] = (int) $r['id'];
        }
        foreach ($this->pdo->query('SELECT id, dossier_id FROM cnhq_evaluations') as $r) {
            $this->evalCache[(int) $r['dossier_id']] = (int) $r['id'];
        }
        foreach ($this->pdo->query('SELECT id, dossier_id, batch_code FROM cnhq_approval_batches') as $r) {
            $this->batchCache[$r['dossier_id'] . '|' . $r['batch_code']] = (int) $r['id'];
        }
        foreach ($this->pdo->query('SELECT id, legacy_cnhq_id FROM cnhq_products WHERE legacy_cnhq_id IS NOT NULL') as $r) {
            $this->existingProductByLegacy[(int) $r['legacy_cnhq_id']] = (int) $r['id'];
        }
        foreach ($this->pdo->query('SELECT product_id, so_gcn, so_serial_phoi_gcn FROM cnhq_certificates') as $r) {
            $pid = (int) $r['product_id'];
            if ($r['so_gcn'] !== null && $r['so_gcn'] !== '') {
                $this->seenGcnToProd[(string) $r['so_gcn']] = $pid;
            }
            if ($r['so_serial_phoi_gcn'] !== null && $r['so_serial_phoi_gcn'] !== '') {
                $this->seenSerialToProd[(string) $r['so_serial_phoi_gcn']] = $pid;
            }
        }
        foreach ($this->pdo->query('SELECT id, dossier_id, batch_id, so_thong_bao_nop_tien FROM cnhq_fee_notices') as $r) {
            $fnId = (int) $r['id'];
            $did = (int) $r['dossier_id'];
            if ($r['batch_id'] !== null) {
                $this->feeNoticeByBatch[(int) $r['batch_id']] = $fnId;
            }
            if ($r['so_thong_bao_nop_tien'] !== null && $r['so_thong_bao_nop_tien'] !== '') {
                $this->feeNoticeByDossierTbp[$did . '|' . $r['so_thong_bao_nop_tien']] = $fnId;
            } elseif (!isset($this->feeNoticeByDossierFallback[$did])) {
                $this->feeNoticeByDossierFallback[$did] = $fnId;
            }
        }

        $elapsed = round(microtime(true) - $t0, 2);
        $this->logProgress(sprintf(
            'Đã nạp cache sau %.2fs (dossiers hiện có: %d, products hiện có: %d).',
            $elapsed,
            count($this->dossierCache),
            count($this->existingProductByLegacy)
        ));
    }

    private function migrateTblCnhq(): void
    {
        $totalSource = (int) $this->pdo->query('SELECT COUNT(*) FROM tblcnhq')->fetchColumn();
        $targetTotal = $this->maxRows > 0 ? min($totalSource, $this->maxRows) : $totalSource;
        $this->logProgress("Bắt đầu chuyển đổi tblcnhq: {$targetTotal} / {$totalSource} dòng...");

        $lastId = 0;
        $seenSoFar = 0;
        $tStart = microtime(true);

        $selectStmt = $this->pdo->prepare('SELECT * FROM tblcnhq WHERE id > :last_id ORDER BY id ASC LIMIT :lim');

        while (true) {
            $lim = $this->batchSize;
            if ($this->maxRows > 0) {
                $remaining = $this->maxRows - $seenSoFar;
                if ($remaining <= 0) {
                    break;
                }
                $lim = min($lim, $remaining);
            }

            $selectStmt->bindValue(':last_id', $lastId, PDO::PARAM_INT);
            $selectStmt->bindValue(':lim', $lim, PDO::PARAM_INT);
            $selectStmt->execute();
            $rows = $selectStmt->fetchAll();

            if (empty($rows)) {
                break;
            }

            $lastId = (int) $rows[count($rows) - 1]['id'];
            $seenSoFar += count($rows);

            if ($this->onlyNew) {
                $filtered = [];
                foreach ($rows as $r) {
                    if (isset($this->existingProductByLegacy[(int) $r['id']])) {
                        $this->skippedProducts++;
                    } else {
                        $filtered[] = $r;
                    }
                }
                $rows = $filtered;
                if (empty($rows)) {
                    $this->logBatchProgress('tblcnhq', $seenSoFar, $targetTotal, $tStart);
                    continue;
                }
            }

            $this->batchesExecuted++;
            Database::transaction(function () use ($rows): void {
                $this->processCnhqBatch($rows);
                $this->flushAnomalies();
            });

            $this->processedProducts += count($rows);
            $this->logBatchProgress('tblcnhq', $seenSoFar, $targetTotal, $tStart);
        }
    }

    /**
     * Xử lý cả lô 500 dòng tblcnhq chỉ với ~15-20 câu SQL multi-row thay vì ~12.000 câu lẻ.
     *
     * @param array<int, array<string, mixed>> $rows
     */
    private function processCnhqBatch(array $rows): void
    {
        // --- 1. Thu thập & Bulk Upsert cnhq_dossiers ---
        $dossiersByShs = [];
        $normalizedRows = [];
        foreach ($rows as $row) {
            $legacyId = (int) $row['id'];
            $soHoSo = trim((string) ($row['so_ho_so'] ?? ''));
            if ($soHoSo === '') {
                $soHoSo = 'MISSING_SO_HO_SO_' . $legacyId;
                $this->queueAnomaly('tblcnhq', $legacyId, $soHoSo, 'MISSING_SO_HO_SO', 'so_ho_so', '', 'Gán mã tạm để không bỏ sót dòng.');
            }
            $row['_so_ho_so'] = $soHoSo;
            $normalizedRows[] = $row;

            if (!isset($dossiersByShs[$soHoSo])) {
                $dossiersByShs[$soHoSo] = $this->buildDossierRowValues($soHoSo, $row);
            }
        }

        // Chỉ upsert các hồ sơ chưa có trong cache (hoặc trong chế độ full-upsert thì upsert 1 lần/hồ sơ trong lô)
        $dossierValues = array_values($dossiersByShs);
        $this->bulkUpsert(
            'cnhq_dossiers',
            [
                'so_ho_so', 'so_tbg', 'ma_i', 'ngay_dang_ky', 'ngay_tiep_nhan', 'ngay_hs_hop_le',
                'nguoi_tiep_nhan_id', 'nguoi_tiep_nhan', 'hinh_thuc_nop_hs', 'loaihinh_dn_cnhq',
                'hsgom', 'tra_kq_tai', 'hinh_thuc_tra', 'hinhthuc_combo', 'combo_hd', 'combo_dg', 'qrcode', 'ghichu',
                'dn1_id', 'don_vi_de_nghi_cnhq_vn', 'don_vi_de_nghi_cnhq_en', 'ma_so_dn',
                'dia_chi_dang_ky_kinh_doanh', 'dia_chi_en', 'email_nhan_hoa_don',
                'ten_don_vi_bao_phi', 'ma_so_dn_bao_phi', 'dia_chi_dkkd_don_vi_bao_phi', 'email_dvbp',
                'nguoi_lien_he', 'so_dien_thoai', 'email_nlh', 'cccd',
                'nguoi_giao_id', 'nguoigiao', 'ngay_giao_xu_ly',
                'nguoi_xu_ly_id', 'nguoi_xu_ly', 'email_nxl',
                'nguoi_tham_dinh_id', 'nguoi_tham_dinh', 'email_ntd',
                'deadline', 'deadline_new', 'ngay_luan_chuyen', 'created_at',
            ],
            $dossierValues,
            'so_tbg = COALESCE(VALUES(so_tbg), so_tbg),
             ma_i = VALUES(ma_i),
             ngay_dang_ky = COALESCE(VALUES(ngay_dang_ky), ngay_dang_ky),
             ngay_tiep_nhan = COALESCE(VALUES(ngay_tiep_nhan), ngay_tiep_nhan),
             nguoi_xu_ly_id = COALESCE(VALUES(nguoi_xu_ly_id), nguoi_xu_ly_id),
             nguoi_xu_ly = COALESCE(VALUES(nguoi_xu_ly), nguoi_xu_ly),
             nguoi_tham_dinh_id = COALESCE(VALUES(nguoi_tham_dinh_id), nguoi_tham_dinh_id),
             nguoi_tham_dinh = COALESCE(VALUES(nguoi_tham_dinh), nguoi_tham_dinh),
             deadline = COALESCE(VALUES(deadline), deadline),
             deadline_new = COALESCE(VALUES(deadline_new), deadline_new),
             hinhthuc_combo = VALUES(hinhthuc_combo)'
        );

        // Fetch ID cho các hồ sơ chưa có trong dossierCache
        $missingShs = [];
        foreach (array_keys($dossiersByShs) as $shs) {
            if (!isset($this->dossierCache[$shs])) {
                $missingShs[] = $shs;
            }
        }
        if (!empty($missingShs)) {
            $ph = implode(',', array_fill(0, count($missingShs), '?'));
            $stmt = $this->pdo->prepare("SELECT id, so_ho_so FROM cnhq_dossiers WHERE so_ho_so IN ({$ph})");
            $stmt->execute($missingShs);
            foreach ($stmt->fetchAll() as $r) {
                $this->dossierCache[(string) $r['so_ho_so']] = (int) $r['id'];
            }
        }

        // --- 2. Bulk Insert cnhq_evaluations (chỉ chèn mới nếu hồ sơ chưa có bản ghi đánh giá) ---
        $newEvalsByDossier = [];
        foreach ($normalizedRows as $row) {
            $dossierId = $this->dossierCache[$row['_so_ho_so']];
            if (isset($this->evalCache[$dossierId]) || isset($newEvalsByDossier[$dossierId])) {
                continue;
            }
            $evalRow = $this->buildEvaluationRowValues($dossierId, $row);
            if ($evalRow !== null) {
                $newEvalsByDossier[$dossierId] = $evalRow;
            }
        }
        if (!empty($newEvalsByDossier)) {
            $this->bulkInsert(
                'cnhq_evaluations',
                [
                    'dossier_id', 'dia_chi_danh_gia', 'nguoi_giao_dg_id', 'nguoigiaodg',
                    'nguoi_de_xuat_id', 'nguoidexuat', 'phu_trach_bp_id', 'phutrachbp',
                    'truong_doan_id', 'truongdoan', 'email_td', 'thanh_vien_id', 'thanhvien', 'email_tv',
                    'lai_xe_id', 'laixe', 'email_lx', 'nguoi_dai_dien', 'dai_dien_lay_mau',
                    'ngay_danh_gia', 'ngay_hoan_thanh_dg',
                ],
                array_values($newEvalsByDossier)
            );
            foreach (array_keys($newEvalsByDossier) as $did) {
                $this->evalCache[$did] = 1;
            }
        }

        // --- 3. Bulk Upsert cnhq_approval_batches ---
        $batchesByKey = [];
        $batchCodePerRow = [];
        $touchedDossierIdsForBatch = [];
        foreach ($normalizedRows as $idx => $row) {
            $soHoSo = $row['_so_ho_so'];
            $dossierId = $this->dossierCache[$soHoSo];
            $batchCode = $this->resolveBatchCode($soHoSo, $row);
            $batchCodePerRow[$idx] = $batchCode;
            if ($batchCode === null) {
                continue;
            }
            $bKey = $dossierId . '|' . $batchCode;
            if (!isset($batchesByKey[$bKey])) {
                $batchesByKey[$bKey] = $this->buildBatchRowValues($dossierId, $batchCode, $soHoSo, $row);
            }
            if (!isset($this->batchCache[$bKey])) {
                $touchedDossierIdsForBatch[$dossierId] = true;
            }
        }
        if (!empty($batchesByKey)) {
            $this->bulkUpsert(
                'cnhq_approval_batches',
                [
                    'dossier_id', 'batch_code', 'trang_thai', 'trang_thai_json', 'ngay_de_nghi_cap_gcn',
                    'so_lan_chuyen_tdnb', 'time_gui_tdtt', 'nguoi_tham_dinh_2_id', 'nguoi_tham_dinh_2',
                    'so_lan_thu_hoi_pd', 'is_read', 'nhac_nho', 'last_edit_by_id', 'last_edit', 'ghichu_update',
                ],
                array_values($batchesByKey),
                'trang_thai = VALUES(trang_thai),
                 ngay_de_nghi_cap_gcn = COALESCE(VALUES(ngay_de_nghi_cap_gcn), ngay_de_nghi_cap_gcn),
                 time_gui_tdtt = COALESCE(VALUES(time_gui_tdtt), time_gui_tdtt),
                 nguoi_tham_dinh_2_id = COALESCE(VALUES(nguoi_tham_dinh_2_id), nguoi_tham_dinh_2_id),
                 nguoi_tham_dinh_2 = COALESCE(VALUES(nguoi_tham_dinh_2), nguoi_tham_dinh_2),
                 so_lan_chuyen_tdnb = GREATEST(so_lan_chuyen_tdnb, VALUES(so_lan_chuyen_tdnb)),
                 so_lan_thu_hoi_pd = GREATEST(so_lan_thu_hoi_pd, VALUES(so_lan_thu_hoi_pd)),
                 is_read = VALUES(is_read),
                 last_edit = COALESCE(VALUES(last_edit), last_edit)'
            );
            if (!empty($touchedDossierIdsForBatch)) {
                $dids = array_keys($touchedDossierIdsForBatch);
                $ph = implode(',', array_fill(0, count($dids), '?'));
                $stmt = $this->pdo->prepare("SELECT id, dossier_id, batch_code FROM cnhq_approval_batches WHERE dossier_id IN ({$ph})");
                $stmt->execute($dids);
                foreach ($stmt->fetchAll() as $r) {
                    $this->batchCache[$r['dossier_id'] . '|' . $r['batch_code']] = (int) $r['id'];
                }
            }
        }

        // --- 4. Bulk Upsert cnhq_fee_notices (gắn với batch_id) ---
        $feeNoticesByBatch = [];
        foreach ($normalizedRows as $idx => $row) {
            $soHoSo = $row['_so_ho_so'];
            $dossierId = $this->dossierCache[$soHoSo];
            $batchCode = $batchCodePerRow[$idx];
            if ($batchCode === null) {
                continue;
            }
            $batchId = $this->batchCache[$dossierId . '|' . $batchCode] ?? null;
            if ($batchId === null || isset($feeNoticesByBatch[$batchId])) {
                continue;
            }
            $fnRow = $this->buildFeeNoticeRowValues($dossierId, $batchId, $soHoSo, $row);
            if ($fnRow !== null) {
                $feeNoticesByBatch[$batchId] = $fnRow;
            }
        }
        if (!empty($feeNoticesByBatch)) {
            $this->bulkUpsert(
                'cnhq_fee_notices',
                [
                    'dossier_id', 'batch_id', 'so_tbp_legacy', 'so_thong_bao_nop_tien', 'is_draft',
                    'ngay_tbp', 'ghi_chu_tbp', 'so_hoa_don', 'ngay_hoa_don', 'thanhtoan',
                ],
                array_values($feeNoticesByBatch),
                'so_tbp_legacy = GREATEST(so_tbp_legacy, VALUES(so_tbp_legacy)),
                 so_thong_bao_nop_tien = COALESCE(VALUES(so_thong_bao_nop_tien), so_thong_bao_nop_tien),
                 is_draft = VALUES(is_draft),
                 ngay_tbp = COALESCE(VALUES(ngay_tbp), ngay_tbp),
                 ghi_chu_tbp = COALESCE(VALUES(ghi_chu_tbp), ghi_chu_tbp),
                 so_hoa_don = COALESCE(VALUES(so_hoa_don), so_hoa_don),
                 ngay_hoa_don = COALESCE(VALUES(ngay_hoa_don), ngay_hoa_don),
                 thanhtoan = COALESCE(VALUES(thanhtoan), thanhtoan)'
            );
            $bids = array_keys($feeNoticesByBatch);
            $ph = implode(',', array_fill(0, count($bids), '?'));
            $stmt = $this->pdo->prepare("SELECT id, dossier_id, batch_id, so_thong_bao_nop_tien FROM cnhq_fee_notices WHERE batch_id IN ({$ph})");
            $stmt->execute($bids);
            foreach ($stmt->fetchAll() as $r) {
                $fnId = (int) $r['id'];
                if ($r['batch_id'] !== null) {
                    $this->feeNoticeByBatch[(int) $r['batch_id']] = $fnId;
                }
                if ($r['so_thong_bao_nop_tien'] !== null && $r['so_thong_bao_nop_tien'] !== '') {
                    $this->feeNoticeByDossierTbp[$r['dossier_id'] . '|' . $r['so_thong_bao_nop_tien']] = $fnId;
                }
            }
        }

        // --- 5. Bulk Upsert cnhq_products ---
        $productRows = [];
        $batchLegacyIds = [];
        foreach ($normalizedRows as $idx => $row) {
            $legacyId = (int) $row['id'];
            $soHoSo = $row['_so_ho_so'];
            $dossierId = $this->dossierCache[$soHoSo];
            $batchCode = $batchCodePerRow[$idx];
            $batchId = $batchCode !== null ? ($this->batchCache[$dossierId . '|' . $batchCode] ?? null) : null;

            $stt = isset($row['stt']) && $row['stt'] !== null ? (int) $row['stt'] : 1;
            if (isset($this->seenSttByDossier[$dossierId][$stt])) {
                $this->queueAnomaly('tblcnhq', $legacyId, $soHoSo, 'DUPLICATE_STT', 'stt', (string) $stt, 'Trùng số thứ tự sản phẩm (stt) trong cùng hồ sơ.');
            }
            $this->seenSttByDossier[$dossierId][$stt] = true;

            $productRows[] = $this->buildProductRowValues($dossierId, $batchId, $stt, $row);
            $batchLegacyIds[] = $legacyId;
        }

        $this->bulkUpsert(
            'cnhq_products',
            [
                'legacy_cnhq_id', 'dossier_id', 'batch_id', 'stt', 'tensp_id',
                'ten_san_pham_vn', 'ten_san_pham_en', 'ky_hieu', 'nhanhieu', 'thong_tin_bo_sung', 'ma_hs',
                'hsx_id', 'hang_san_xuat_vn', 'hang_san_xuat_en', 'phuong_thuc_chung_nhan',
                'nguon_goc_nhap_khau_sxtn', 'ma_loai_hinh_s', 'ma_nhom_san_pham_ppp', 'ma_nguon_goc_tl',
                'quy_chuan_ky_thuat', 'ghi_chu_qcvn', 'trang_thai', 'cap_gcn', 'cap_tbp',
                'is_selected', 'is_ticked', 'last_edit_by_id', 'last_edit', 'created_at',
            ],
            $productRows,
            'dossier_id = VALUES(dossier_id),
             batch_id = VALUES(batch_id),
             stt = VALUES(stt),
             tensp_id = VALUES(tensp_id),
             ten_san_pham_vn = VALUES(ten_san_pham_vn),
             ten_san_pham_en = VALUES(ten_san_pham_en),
             ky_hieu = VALUES(ky_hieu),
             nhanhieu = VALUES(nhanhieu),
             thong_tin_bo_sung = VALUES(thong_tin_bo_sung),
             ma_hs = VALUES(ma_hs),
             hsx_id = VALUES(hsx_id),
             hang_san_xuat_vn = VALUES(hang_san_xuat_vn),
             hang_san_xuat_en = VALUES(hang_san_xuat_en),
             phuong_thuc_chung_nhan = VALUES(phuong_thuc_chung_nhan),
             nguon_goc_nhap_khau_sxtn = VALUES(nguon_goc_nhap_khau_sxtn),
             ma_loai_hinh_s = VALUES(ma_loai_hinh_s),
             ma_nhom_san_pham_ppp = VALUES(ma_nhom_san_pham_ppp),
             ma_nguon_goc_tl = VALUES(ma_nguon_goc_tl),
             quy_chuan_ky_thuat = VALUES(quy_chuan_ky_thuat),
             ghi_chu_qcvn = VALUES(ghi_chu_qcvn),
             trang_thai = VALUES(trang_thai),
             cap_gcn = VALUES(cap_gcn),
             cap_tbp = VALUES(cap_tbp),
             is_selected = VALUES(is_selected),
             is_ticked = VALUES(is_ticked),
             last_edit_by_id = VALUES(last_edit_by_id),
             last_edit = VALUES(last_edit)'
        );

        // Fetch product_id cho toàn lô trong 1 query duy nhất
        $ph = implode(',', array_fill(0, count($batchLegacyIds), '?'));
        $pStmt = $this->pdo->prepare("SELECT id, legacy_cnhq_id FROM cnhq_products WHERE legacy_cnhq_id IN ({$ph})");
        $pStmt->execute($batchLegacyIds);
        $productIdsInBatch = [];
        foreach ($pStmt->fetchAll() as $r) {
            $lid = (int) $r['legacy_cnhq_id'];
            $pid = (int) $r['id'];
            $this->existingProductByLegacy[$lid] = $pid;
            $productIdsInBatch[] = $pid;
        }

        // --- 6..10. Chuẩn bị tất cả bảng con 1-N và Certificates cho cả lô ---
        $qcvnRows = [];
        $factoryRows = [];
        $pt7LotRows = [];
        $pt7DocsMetaByProd = [];
        $testReportRows = [];
        $certRows = [];

        foreach ($normalizedRows as $row) {
            $legacyId = (int) $row['id'];
            $soHoSo = $row['_so_ho_so'];
            $productId = $this->existingProductByLegacy[$legacyId];

            $this->collectQcvnRows($productId, (string) ($row['quy_chuan_ky_thuat'] ?? ''), $qcvnRows);
            $this->collectFactoryRows($productId, $legacyId, $soHoSo, $row, $factoryRows);
            $this->collectPt7Rows($productId, $legacyId, $soHoSo, $row, $pt7LotRows, $pt7DocsMetaByProd);
            $this->collectTestReportRows($productId, $legacyId, $soHoSo, $row, $testReportRows);
            $certRows[] = $this->buildCertificateRowValues($productId, $legacyId, $soHoSo, $row);
        }

        // Bulk replace QCVN
        $this->bulkDeleteByIn('cnhq_product_qcvns', 'product_id', $productIdsInBatch);
        if (!empty($qcvnRows)) {
            $this->bulkInsert('cnhq_product_qcvns', ['product_id', 'qcvn_id', 'qcvn_code', 'sort_order'], $qcvnRows);
        }

        // Bulk replace Factories/ISO
        $this->bulkDeleteByIn('cnhq_product_factories', 'product_id', $productIdsInBatch);
        if (!empty($factoryRows)) {
            $this->bulkInsert(
                'cnhq_product_factories',
                [
                    'product_id', 'chung_chi_id', 'sort_order', 'nha_may_san_xuat', 'dia_chi_noi_san_xuat',
                    'so_gcn_iso_pt1', 'ngay_cap_iso_pt1', 'ngay_het_han_iso_pt1',
                    'raw_ngay_cap_iso', 'raw_ngay_het_han_iso', 'to_chuc_cap_iso_pt1', 'loai_chung_chi',
                ],
                $factoryRows
            );
        }

        // Bulk upsert PT7 Lots & Docs
        if (!empty($pt7LotRows)) {
            $this->bulkUpsert(
                'cnhq_product_pt7_lots',
                [
                    'product_id', 'so_dang_ky_ktcl_pt7', 'ngay_xac_nhan_dang_ky_ktcl_pt7',
                    'so_luong_sp_cua_lo_hang_pt7', 'ghi_chu_thong_tin_lo_hang_pt7',
                ],
                $pt7LotRows,
                'so_dang_ky_ktcl_pt7 = VALUES(so_dang_ky_ktcl_pt7),
                 ngay_xac_nhan_dang_ky_ktcl_pt7 = VALUES(ngay_xac_nhan_dang_ky_ktcl_pt7),
                 so_luong_sp_cua_lo_hang_pt7 = VALUES(so_luong_sp_cua_lo_hang_pt7),
                 ghi_chu_thong_tin_lo_hang_pt7 = VALUES(ghi_chu_thong_tin_lo_hang_pt7)'
            );

            $pt7ProdIds = array_map(static fn (array $r): int => (int) $r[0], $pt7LotRows);
            $phLot = implode(',', array_fill(0, count($pt7ProdIds), '?'));
            $lStmt = $this->pdo->prepare("SELECT id, product_id FROM cnhq_product_pt7_lots WHERE product_id IN ({$phLot})");
            $lStmt->execute($pt7ProdIds);
            $lotIdByProd = [];
            $lotIds = [];
            foreach ($lStmt->fetchAll() as $lr) {
                $lotIdByProd[(int) $lr['product_id']] = (int) $lr['id'];
                $lotIds[] = (int) $lr['id'];
            }

            if (!empty($lotIds)) {
                $this->bulkDeleteByIn('cnhq_product_pt7_docs', 'pt7_lot_id', $lotIds);
                $docRows = [];
                foreach ($pt7DocsMetaByProd as $pid => $docs) {
                    $lid = $lotIdByProd[$pid] ?? null;
                    if ($lid === null) {
                        continue;
                    }
                    foreach ($docs as $d) {
                        $docRows[] = [$lid, $d[0], $d[1], $d[2], $d[3], $d[4]];
                    }
                }
                if (!empty($docRows)) {
                    $this->bulkInsert(
                        'cnhq_product_pt7_docs',
                        ['pt7_lot_id', 'doc_type', 'so_chung_tu', 'ngay_chung_tu', 'raw_ngay_chung_tu', 'sort_order'],
                        $docRows
                    );
                }
            }
        }

        // Bulk replace Test Reports
        $this->bulkDeleteByIn('cnhq_product_test_reports', 'product_id', $productIdsInBatch);
        if (!empty($testReportRows)) {
            $this->bulkInsert(
                'cnhq_product_test_reports',
                [
                    'product_id', 'dvdk_id', 'sort_order', 'ten_don_vi_do_kiem_vn', 'ten_don_vi_do_kiem_en',
                    'nguon_goc_sp_mau', 'serial_mau_san_pham_do_kiem', 'so_ket_qua_do_kiem',
                    'ngay_cap_ket_qua_do', 'raw_ngay_cap_kqdk',
                ],
                $testReportRows
            );
        }

        // Bulk upsert Certificates
        if (!empty($certRows)) {
            $this->bulkUpsert(
                'cnhq_certificates',
                [
                    'product_id', 'ma_i', 'ma_nnnn', 'so_gcn', 'is_temp_gcn', 'ngay_cap_gcn', 'ngay_het_han_gcn',
                    'serial_phoi_id', 'so_serial_phoi_gcn', 'ngay_an_thong_tin', 'ghi_chu_ve_hieu_luc_gcn',
                    'gcn_thay_the', 'sync_status', 'synced_at', 'sync_error', 'synced_gcn',
                ],
                $certRows,
                'ma_i = VALUES(ma_i),
                 ma_nnnn = VALUES(ma_nnnn),
                 so_gcn = VALUES(so_gcn),
                 is_temp_gcn = VALUES(is_temp_gcn),
                 ngay_cap_gcn = VALUES(ngay_cap_gcn),
                 ngay_het_han_gcn = VALUES(ngay_het_han_gcn),
                 serial_phoi_id = VALUES(serial_phoi_id),
                 so_serial_phoi_gcn = VALUES(so_serial_phoi_gcn),
                 ngay_an_thong_tin = VALUES(ngay_an_thong_tin),
                 ghi_chu_ve_hieu_luc_gcn = VALUES(ghi_chu_ve_hieu_luc_gcn),
                 gcn_thay_the = VALUES(gcn_thay_the),
                 sync_status = VALUES(sync_status),
                 synced_at = VALUES(synced_at),
                 sync_error = VALUES(sync_error),
                 synced_gcn = VALUES(synced_gcn)'
            );
        }
    }

    /** @param array<string, mixed> $row @return array<int, mixed> */
    private function buildDossierRowValues(string $soHoSo, array $row): array
    {
        $legacyId = (int) $row['id'];
        $maI = strtoupper(trim((string) ($row['ma_i'] ?? '')));
        if ($maI === '' || strlen($maI) > 1) {
            $maI = $this->inferMaIFromSoHoSo($soHoSo);
        }

        $soTbg = $this->nullIfEmpty($row['so_tbg'] ?? null);
        if ($soTbg !== null) {
            $soTbg = str_replace('BG-BG', 'BG', $soTbg);
        }

        $hinhThucTra = $this->nullIfEmpty($row['hinh_thuc_tra'] ?? null);
        if ($hinhThucTra !== null && mb_strtolower($hinhThucTra, 'UTF-8') === 'trả trực tiếp') {
            $hinhThucTra = 'Trả trực tiếp';
        }

        $ntn = $this->nullIfEmpty($row['nguoi_tiep_nhan'] ?? null);
        $dnVn = $this->nullIfEmpty($row['don_vi_de_nghi_cnhq_vn'] ?? null);
        $ng = $this->nullIfEmpty($row['nguoigiao'] ?? null);
        $nxl = $this->nullIfEmpty($row['nguoi_xu_ly'] ?? null);
        $ntd = $this->nullIfEmpty($row['nguoi_tham_dinh'] ?? null);

        return [
            $soHoSo,
            $soTbg,
            $maI,
            $this->parseSafeDate($row['ngay_tiep_nhan'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_tiep_nhan'),
            $this->parseSafeDate($row['ngay_tiep_nhan_2'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_tiep_nhan_2'),
            $this->parseSafeDate($row['ngay_hs_hop_le'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_hs_hop_le'),
            $this->lookupId($this->canboByName, $ntn),
            $ntn,
            $this->nullIfEmpty($row['hinh_thuc_nop_hs'] ?? null) ?? 'Trực tiếp',
            $this->nullIfEmpty($row['loaihinh_dn_cnhq'] ?? null),
            $this->nullIfEmpty($row['hsgom'] ?? null),
            $this->nullIfEmpty($row['tra_kq_tai'] ?? null),
            $hinhThucTra,
            $this->nullIfEmpty($row['hinhthuc'] ?? null) ?? 'Không Combo',
            $this->nullIfEmpty($row['combo_hd'] ?? null),
            isset($row['combo_dg']) && is_numeric($row['combo_dg']) ? round((float) $row['combo_dg'], 2) : null,
            $this->nullIfEmpty($row['qrcode'] ?? null),
            $this->nullIfEmpty($row['ghichu'] ?? null),
            $this->lookupId($this->dn1ByName, $dnVn),
            $dnVn,
            $this->nullIfEmpty($row['don_vi_de_nghi_cnhq_en'] ?? null),
            $this->nullIfEmpty($row['ma_so_dn'] ?? null),
            $this->nullIfEmpty($row['dia_chi_dang_ky_kinh_doanh'] ?? null),
            $this->nullIfEmpty($row['dia_chi_en'] ?? null),
            $this->nullIfEmpty($row['email_nhan_hoa_don'] ?? null),
            $this->nullIfEmpty($row['ten_don_vi_bao_phi'] ?? null),
            $this->nullIfEmpty($row['ma_so_dn_bao_phi'] ?? null),
            $this->nullIfEmpty($row['dia_chi_dkkd_don_vi_bao_phi'] ?? null),
            $this->nullIfEmpty($row['email_dvbp'] ?? null),
            $this->nullIfEmpty($row['nguoi_lien_he'] ?? null),
            $this->nullIfEmpty($row['so_dien_thoai'] ?? null),
            $this->nullIfEmpty($row['email_nlh'] ?? null),
            $this->nullIfEmpty($row['cccd'] ?? null),
            $this->lookupId($this->canboByName, $ng),
            $ng,
            $this->parseSafeDate($row['ngaygiaoxuly'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngaygiaoxuly'),
            $this->lookupId($this->canboByName, $nxl),
            $nxl,
            $this->nullIfEmpty($row['email_nxl'] ?? null),
            $this->lookupId($this->canboByName, $ntd),
            $ntd,
            $this->nullIfEmpty($row['email_ntd'] ?? null),
            $this->parseSafeDate($row['deadline'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'deadline'),
            $this->parseSafeDate($row['deadline_new'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'deadline_new'),
            $this->parseSafeDate($row['ngay_luan_chuyen'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_luan_chuyen'),
            $this->validTimestamp($row['created'] ?? null) ?? date('Y-m-d H:i:s'),
        ];
    }

    /** @param array<string, mixed> $row @return array<int, mixed>|null */
    private function buildEvaluationRowValues(int $dossierId, array $row): ?array
    {
        $hasData =
            $this->nullIfEmpty($row['dia_chi_danh_gia'] ?? null) !== null ||
            $this->nullIfEmpty($row['truongdoan'] ?? null) !== null ||
            $this->nullIfEmpty($row['thanhvien'] ?? null) !== null ||
            $this->nullIfEmpty($row['nguoigiaodg'] ?? null) !== null ||
            $this->nullIfEmpty($row['ngaydg'] ?? null) !== null ||
            $this->nullIfEmpty($row['ngay_hoan_thanh_dg'] ?? null) !== null ||
            $this->nullIfEmpty($row['nguoi_dai_dien'] ?? null) !== null ||
            $this->nullIfEmpty($row['dai_dien_lay_mau'] ?? null) !== null;

        if (!$hasData) {
            return null;
        }

        $soHoSo = (string) ($row['_so_ho_so'] ?? '');
        $legacyId = (int) $row['id'];
        $ngDg = $this->nullIfEmpty($row['nguoigiaodg'] ?? null);
        $ndx = $this->nullIfEmpty($row['nguoidexuat'] ?? null);
        $ptbp = $this->nullIfEmpty($row['phutrachbp'] ?? null);
        $td = $this->nullIfEmpty($row['truongdoan'] ?? null);
        $tv = $this->nullIfEmpty($row['thanhvien'] ?? null);
        $lx = $this->nullIfEmpty($row['laixe'] ?? null) ?? 'Không sử dụng xe Trung tâm';

        return [
            $dossierId,
            $this->nullIfEmpty($row['dia_chi_danh_gia'] ?? null),
            $this->lookupId($this->canboByName, $ngDg),
            $ngDg,
            $this->lookupId($this->canboByName, $ndx),
            $ndx,
            $this->lookupId($this->canboByName, $ptbp),
            $ptbp,
            $this->lookupId($this->canboByName, $td),
            $td,
            $this->nullIfEmpty($row['email_td'] ?? null),
            $this->lookupId($this->canboByName, $tv),
            $tv,
            $this->nullIfEmpty($row['email_tv'] ?? null),
            $this->lookupId($this->canboByName, $lx),
            $lx,
            $this->nullIfEmpty($row['email_lx'] ?? null),
            $this->nullIfEmpty($row['nguoi_dai_dien'] ?? null),
            $this->nullIfEmpty($row['dai_dien_lay_mau'] ?? null),
            $this->parseSafeDate($row['ngaydg'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngaydg'),
            $this->parseSafeDate($row['ngay_hoan_thanh_dg'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_hoan_thanh_dg'),
        ];
    }

    /** @param array<string, mixed> $row */
    private function resolveBatchCode(string $soHoSo, array $row): ?string
    {
        $batchCode = $this->nullIfEmpty($row['idpheduyet'] ?? null);
        $soTbp = $this->nullIfEmpty($row['so_thong_bao_nop_tien'] ?? null);
        if ($batchCode === null && $soTbp !== null) {
            return 'LEGACY_TBP_' . substr(md5($soHoSo . '|' . $soTbp), 0, 12);
        }
        if ($batchCode !== null) {
            return $batchCode;
        }
        $hasBatchMeta =
            $this->nullIfEmpty($row['ngay_de_nghi_cap_gcn'] ?? null) !== null ||
            $this->nullIfEmpty($row['time_gui_tdtt'] ?? null) !== null ||
            $this->nullIfEmpty($row['nguoi_tham_dinh_2'] ?? null) !== null ||
            $this->nullIfEmpty($row['trang_thai_json'] ?? null) !== null ||
            $this->nullIfEmpty($row['ghichuupdate'] ?? null) !== null ||
            (int) ($row['so_lan_chuyen_tdnb'] ?? 0) > 0 ||
            (int) ($row['so_lan_thu_hoi_pd'] ?? 0) > 0 ||
            (int) ($row['nhac_nho'] ?? 0) > 0 ||
            (int) ($row['dadoc'] ?? 0) > 0;

        return $hasBatchMeta ? 'DEFAULT' : null;
    }

    /** @param array<string, mixed> $row @return array<int, mixed> */
    private function buildBatchRowValues(int $dossierId, string $batchCode, string $soHoSo, array $row): array
    {
        $legacyId = (int) $row['id'];
        $ntd2 = $this->nullIfEmpty($row['nguoi_tham_dinh_2'] ?? null);
        $lastEdit = $this->nullIfEmpty($row['last_edit'] ?? null);

        return [
            $dossierId,
            $batchCode,
            $this->nullIfEmpty($row['trang_thai'] ?? null) ?? 'Đăng ký mới',
            $this->nullIfEmpty($row['trang_thai_json'] ?? null),
            $this->parseSafeDate($row['ngay_de_nghi_cap_gcn'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_de_nghi_cap_gcn'),
            max(0, (int) ($row['so_lan_chuyen_tdnb'] ?? 0)),
            $this->validTimestamp($row['time_gui_tdtt'] ?? null),
            $this->lookupId($this->canboByName, $ntd2),
            $ntd2,
            max(0, (int) ($row['so_lan_thu_hoi_pd'] ?? 0)),
            (int) ($row['dadoc'] ?? 0) ? 1 : 0,
            max(0, min(255, (int) ($row['nhac_nho'] ?? 0))),
            $this->lookupId($this->canboByName, $lastEdit),
            $lastEdit,
            $this->nullIfEmpty($row['ghichuupdate'] ?? null),
        ];
    }

    /** @param array<string, mixed> $row @return array<int, mixed>|null */
    private function buildFeeNoticeRowValues(int $dossierId, int $batchId, string $soHoSo, array $row): ?array
    {
        $soTbp = $this->nullIfEmpty($row['so_thong_bao_nop_tien'] ?? null);
        $soHoaDon = $this->nullIfEmpty($row['so_hoa_don'] ?? null);
        $soTbpLegacy = (int) ($row['so_tbp'] ?? 0);
        $ghiChuTbp = $this->nullIfEmpty($row['ghi_chu_tbp'] ?? null);
        if ($ghiChuTbp === '*en**en#') {
            $ghiChuTbp = null;
        }
        if ($soTbp === null && $soHoaDon === null && $soTbpLegacy === 0 && $ghiChuTbp === null) {
            return null;
        }

        $legacyId = (int) $row['id'];
        $isDraft = ($soTbp === null || str_ends_with(strtoupper($soTbp), '/DT')) ? 1 : 0;

        return [
            $dossierId,
            $batchId,
            $soTbpLegacy,
            $soTbp,
            $isDraft,
            $this->parseSafeDate($row['ngay_tbp'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_tbp'),
            $ghiChuTbp,
            $soHoaDon,
            $this->parseSafeDate($row['ngay_hoa_don'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_hoa_don'),
            $this->nullIfEmpty($row['thanhtoan'] ?? null),
        ];
    }

    /** @param array<string, mixed> $row @return array<int, mixed> */
    private function buildProductRowValues(int $dossierId, ?int $batchId, int $stt, array $row): array
    {
        $legacyId = (int) $row['id'];
        $tenSpVn = $this->nullIfEmpty($row['ten_san_pham_vn'] ?? null);
        $hsxVn = $this->nullIfEmpty($row['hang_san_xuat_vn'] ?? null);
        $lastEdit = $this->nullIfEmpty($row['last_edit'] ?? null);
        $pt = trim((string) ($row['phuong_thuc_chung_nhan'] ?? ''));

        if ($pt !== '' && !in_array($pt, ['1', '3', '5', '7'], true)) {
            $this->queueAnomaly('tblcnhq', $legacyId, (string) ($row['_so_ho_so'] ?? ''), 'INVALID_METHOD', 'phuong_thuc_chung_nhan', $pt, 'Phương thức chứng nhận ngoài {1,3,5,7}.');
        }

        return [
            $legacyId,
            $dossierId,
            $batchId,
            $stt,
            $this->lookupId($this->tenspByName, $tenSpVn),
            $tenSpVn,
            $this->nullIfEmpty($row['ten_san_pham_en'] ?? null),
            $this->nullIfEmpty($row['ky_hieu'] ?? null),
            $this->nullIfEmpty($row['nhanhieu'] ?? null),
            $this->nullIfEmpty($row['thong_tin_bo_sung'] ?? null),
            $this->nullIfEmpty($row['ma_hs'] ?? null),
            $this->lookupId($this->hsxByName, $hsxVn),
            $hsxVn,
            $this->nullIfEmpty($row['hang_san_xuat_en'] ?? null),
            $pt,
            $this->nullIfEmpty($row['nguon_goc_nhap_khau_sxtn'] ?? null),
            $this->nullIfEmpty($row['loaihinh_cnhq'] ?? null) ?? 'A',
            $this->nullIfEmpty($row['ma_nhom_san_pham_ppp'] ?? null),
            $this->nullIfEmpty($row['ma_nguon_goc_tl'] ?? null),
            $this->nullIfEmpty($row['quy_chuan_ky_thuat'] ?? null),
            $this->nullIfEmpty($row['ghi_chu_qcvn'] ?? null),
            $this->nullIfEmpty($row['trang_thai'] ?? null) ?? 'Đăng ký mới',
            (int) ($row['cap_gcn'] ?? 1) ? 1 : 0,
            (int) ($row['cap_tbp'] ?? 1) ? 1 : 0,
            (int) ($row['Chọn'] ?? 1) ? 1 : 0,
            (int) ($row['Tick'] ?? 0) ? 1 : 0,
            $this->lookupId($this->canboByName, $lastEdit),
            $lastEdit,
            $this->validTimestamp($row['created'] ?? null) ?? date('Y-m-d H:i:s'),
        ];
    }

    /** @param array<int, array<int, mixed>> $out */
    private function collectQcvnRows(int $productId, string $rawQcvn, array &$out): void
    {
        $raw = trim($rawQcvn);
        if ($raw === '') {
            return;
        }
        $protected = preg_replace_callback('/\([^)]*\)/u', static fn (array $m): string => str_replace(',', '__COMMA__', $m[0]), $raw);
        $protected = str_replace('2G, 3G và 4G', '2G__COMMA__ 3G và 4G', (string) $protected);

        $order = 0;
        foreach (explode(',', $protected) as $part) {
            $code = trim(str_replace('__COMMA__', ',', $part));
            if ($code === '') {
                continue;
            }
            $order++;
            $out[] = [$productId, $this->lookupId($this->qcvnByCode, $code), $code, $order];
        }
    }

    /** @param array<string, mixed> $row @param array<int, array<int, mixed>> $out */
    private function collectFactoryRows(int $productId, int $legacyId, string $soHoSo, array $row, array &$out): void
    {
        $fields = [
            'nha_may_san_xuat' => $this->splitStarHash($row['nha_may_san_xuat'] ?? null),
            'dia_chi_noi_san_xuat' => $this->splitStarHash($row['dia_chi_noi_san_xuat'] ?? null),
            'so_gcn_iso_pt1' => $this->splitStarHash($row['so_gcn_iso_pt1'] ?? null),
            'ngay_cap_iso_pt1' => $this->splitStarHash($row['ngay_cap_iso_pt1'] ?? null),
            'ngay_het_han_iso_pt1' => $this->splitStarHash($row['ngay_het_han_iso_pt1'] ?? null),
            'to_chuc_cap_iso_pt1' => $this->splitStarHash($row['to_chuc_cap_iso_pt1'] ?? null),
            'loai_chung_chi' => $this->splitStarHash($row['loai_chung_chi'] ?? null),
        ];

        $maxLen = $this->checkDelimiterMismatch($fields, 'tblcnhq', $legacyId, $soHoSo, 'factories_iso');
        for ($i = 0; $i < $maxLen; $i++) {
            $isoNo = $this->nullIfEmpty($fields['so_gcn_iso_pt1'][$i] ?? null);
            $rawCap = $this->nullIfEmpty($fields['ngay_cap_iso_pt1'][$i] ?? null);
            $rawHh = $this->nullIfEmpty($fields['ngay_het_han_iso_pt1'][$i] ?? null);
            $parsedCap = $this->parseSafeDate($rawCap, 'tblcnhq', $legacyId, $soHoSo, 'ngay_cap_iso_pt1');
            $parsedHh = $this->parseSafeDate($rawHh, 'tblcnhq', $legacyId, $soHoSo, 'ngay_het_han_iso_pt1');

            $out[] = [
                $productId,
                $this->lookupId($this->chungchiByNo, $isoNo),
                $i + 1,
                $this->nullIfEmpty($fields['nha_may_san_xuat'][$i] ?? null),
                $this->nullIfEmpty($fields['dia_chi_noi_san_xuat'][$i] ?? null),
                $isoNo,
                $parsedCap,
                $parsedHh,
                ($rawCap !== null && $parsedCap === null) ? $rawCap : null,
                ($rawHh !== null && $parsedHh === null) ? $rawHh : null,
                $this->nullIfEmpty($fields['to_chuc_cap_iso_pt1'][$i] ?? null),
                $this->nullIfEmpty($fields['loai_chung_chi'][$i] ?? null),
            ];
        }
    }

    /**
     * @param array<string, mixed> $row
     * @param array<int, array<int, mixed>> $lotOut
     * @param array<int, array<int, array<int, mixed>>> $docsOutByProd
     */
    private function collectPt7Rows(int $productId, int $legacyId, string $soHoSo, array $row, array &$lotOut, array &$docsOutByProd): void
    {
        $pt = trim((string) ($row['phuong_thuc_chung_nhan'] ?? ''));
        $hasPt7Data =
            $pt === '7' ||
            $this->nullIfEmpty($row['so_dang_ky_ktcl_pt7'] ?? null) !== null ||
            $this->nullIfEmpty($row['so_to_khai_hai_quan_pt7'] ?? null) !== null ||
            $this->nullIfEmpty($row['so_hoa_don_pt7'] ?? null) !== null ||
            ($row['so_luong_sp_cua_lo_hang_pt7'] ?? null) !== null ||
            $this->nullIfEmpty($row['ghi_chu_thong_tin_lo_hang_pt7'] ?? null) !== null;

        if (!$hasPt7Data) {
            return;
        }

        $ngayKtcl = $this->parseSafeDate($row['ngay_xac_nhan_dang_ky_ktcl_pt7'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_xac_nhan_dang_ky_ktcl_pt7');
        $qty = null;
        if (isset($row['so_luong_sp_cua_lo_hang_pt7']) && is_numeric($row['so_luong_sp_cua_lo_hang_pt7'])) {
            $intQty = (int) $row['so_luong_sp_cua_lo_hang_pt7'];
            if ($intQty >= 0) {
                $qty = $intQty;
            } else {
                $this->queueAnomaly('tblcnhq', $legacyId, $soHoSo, 'INVALID_LOT_QTY', 'so_luong_sp_cua_lo_hang_pt7', (string) $intQty, 'Số lượng lô hàng âm.');
            }
        }

        $lotOut[] = [
            $productId,
            $this->nullIfEmpty($row['so_dang_ky_ktcl_pt7'] ?? null),
            $ngayKtcl,
            $qty,
            $this->nullIfEmpty($row['ghi_chu_thong_tin_lo_hang_pt7'] ?? null),
        ];

        $docs = [];
        $tkhqFields = [
            'so_to_khai_hai_quan_pt7' => $this->splitStarHash($row['so_to_khai_hai_quan_pt7'] ?? null),
            'ngay_to_khai_hai_quan_pt7' => $this->splitStarHash($row['ngay_to_khai_hai_quan_pt7'] ?? null),
        ];
        $tkhqLen = $this->checkDelimiterMismatch($tkhqFields, 'tblcnhq', $legacyId, $soHoSo, 'pt7_tkhq');
        for ($i = 0; $i < $tkhqLen; $i++) {
            $rawDate = $this->nullIfEmpty($tkhqFields['ngay_to_khai_hai_quan_pt7'][$i] ?? null);
            $parsedDate = $this->parseSafeDate($rawDate, 'tblcnhq', $legacyId, $soHoSo, 'ngay_to_khai_hai_quan_pt7');
            $docs[] = [
                'TKHQ',
                $this->nullIfEmpty($tkhqFields['so_to_khai_hai_quan_pt7'][$i] ?? null),
                $parsedDate,
                ($rawDate !== null && $parsedDate === null) ? $rawDate : null,
                $i + 1,
            ];
        }

        $hdFields = [
            'so_hoa_don_pt7' => $this->splitStarHash($row['so_hoa_don_pt7'] ?? null),
            'ngay_hoa_don_pt7' => $this->splitStarHash($row['ngay_hoa_don_pt7'] ?? null),
        ];
        $hdLen = $this->checkDelimiterMismatch($hdFields, 'tblcnhq', $legacyId, $soHoSo, 'pt7_hoa_don');
        for ($i = 0; $i < $hdLen; $i++) {
            $rawDate = $this->nullIfEmpty($hdFields['ngay_hoa_don_pt7'][$i] ?? null);
            $parsedDate = $this->parseSafeDate($rawDate, 'tblcnhq', $legacyId, $soHoSo, 'ngay_hoa_don_pt7');
            $docs[] = [
                'HOA_DON',
                $this->nullIfEmpty($hdFields['so_hoa_don_pt7'][$i] ?? null),
                $parsedDate,
                ($rawDate !== null && $parsedDate === null) ? $rawDate : null,
                $i + 1,
            ];
        }

        if (!empty($docs)) {
            $docsOutByProd[$productId] = $docs;
        }
    }

    /** @param array<string, mixed> $row @param array<int, array<int, mixed>> $out */
    private function collectTestReportRows(int $productId, int $legacyId, string $soHoSo, array $row, array &$out): void
    {
        $fields = [
            'ten_don_vi_do_kiem_vn' => $this->splitStarHash($row['ten_don_vi_do_kiem_vn'] ?? null),
            'ten_don_vi_do_kiem_en' => $this->splitStarHash($row['ten_don_vi_do_kiem_en'] ?? null),
            'nguon_goc_sp_mau' => $this->splitStarHash($row['nguon_goc_sp_mau'] ?? null),
            'serial_mau_san_pham_do_kiem' => $this->splitStarHash($row['serial_mau_san_pham_do_kiem'] ?? null),
            'so_ket_qua_do_kiem' => $this->splitStarHash($row['so_ket_qua_do_kiem'] ?? null),
            'ngay_cap_ket_qua_do' => $this->splitStarHash($row['ngay_cap_ket_qua_do'] ?? null),
        ];

        $maxLen = $this->checkDelimiterMismatch($fields, 'tblcnhq', $legacyId, $soHoSo, 'test_reports_kqdk');
        for ($i = 0; $i < $maxLen; $i++) {
            $dvdkVn = $this->nullIfEmpty($fields['ten_don_vi_do_kiem_vn'][$i] ?? null);
            $rawDate = $this->nullIfEmpty($fields['ngay_cap_ket_qua_do'][$i] ?? null);
            $parsedDate = $this->parseSafeDate($rawDate, 'tblcnhq', $legacyId, $soHoSo, 'ngay_cap_ket_qua_do');

            $out[] = [
                $productId,
                $this->lookupId($this->dvdkByName, $dvdkVn),
                $i + 1,
                $dvdkVn,
                $this->nullIfEmpty($fields['ten_don_vi_do_kiem_en'][$i] ?? null),
                $this->nullIfEmpty($fields['nguon_goc_sp_mau'][$i] ?? null),
                $this->nullIfEmpty($fields['serial_mau_san_pham_do_kiem'][$i] ?? null),
                $this->nullIfEmpty($fields['so_ket_qua_do_kiem'][$i] ?? null),
                $parsedDate,
                ($rawDate !== null && $parsedDate === null) ? $rawDate : null,
            ];
        }
    }

    /** @param array<string, mixed> $row @return array<int, mixed> */
    private function buildCertificateRowValues(int $productId, int $legacyId, string $soHoSo, array $row): array
    {
        $soGcn = $this->nullIfEmpty($row['so_gcn'] ?? null);
        $serialPhoi = $this->nullIfEmpty($row['so_serial_phoi_gcn'] ?? null);
        $ngayCap = $this->parseSafeDate($row['ngay_cap_gcn'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_cap_gcn');
        $ngayHetHan = $this->parseSafeDate($row['ngay_het_han_gcn'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_het_han_gcn');
        $ngayAn = $this->parseSafeDate($row['ngay_an_thong_tin'] ?? null, 'tblcnhq', $legacyId, $soHoSo, 'ngay_an_thong_tin');

        $isTemp = 1;
        $maI = strtoupper(trim((string) ($row['ma_i'] ?? '')));
        $maNnnn = isset($row['ma_nnnn']) && is_numeric($row['ma_nnnn']) ? (int) $row['ma_nnnn'] : null;

        if ($soGcn !== null && preg_match('/^([ABCQ])(\d{4,})/', $soGcn, $m) === 1) {
            $isTemp = 0;
            $maI = $m[1];
            if ($maNnnn === null) {
                $maNnnn = (int) substr($m[2], 0, 4);
            }
        }

        // Chống trùng UNIQUE trong bộ nhớ RAM (không tốn query kiểm tra từng dòng)
        if ($serialPhoi !== null) {
            if (isset($this->seenSerialToProd[$serialPhoi]) && $this->seenSerialToProd[$serialPhoi] !== $productId) {
                $this->queueAnomaly('tblcnhq', $legacyId, $soHoSo, 'DUPLICATE_SERIAL_PHOI', 'so_serial_phoi_gcn', $serialPhoi, 'Trùng serial phôi với sản phẩm khác; gán NULL để tránh dừng ETL.');
                $serialPhoi = null;
            } else {
                $this->seenSerialToProd[$serialPhoi] = $productId;
            }
        }
        if ($soGcn !== null) {
            if (isset($this->seenGcnToProd[$soGcn]) && $this->seenGcnToProd[$soGcn] !== $productId) {
                $this->queueAnomaly('tblcnhq', $legacyId, $soHoSo, 'DUPLICATE_SO_GCN', 'so_gcn', $soGcn, 'Trùng số GCN với sản phẩm khác; giữ hậu tố _DUP để tránh dừng ETL.');
                $soGcn = $soGcn . '_DUP_' . $legacyId;
            }
            $this->seenGcnToProd[$soGcn] = $productId;
        }

        return [
            $productId,
            $maI !== '' ? $maI[0] : null,
            $maNnnn,
            $soGcn,
            $isTemp,
            $ngayCap,
            $ngayHetHan,
            $serialPhoi !== null ? ($this->serialByCode[$serialPhoi] ?? null) : null,
            $serialPhoi,
            $ngayAn,
            $this->nullIfEmpty($row['ghi_chu_ve_hieu_luc_gcn'] ?? null),
            $this->nullIfEmpty($row['gcnthaythe'] ?? null),
            (int) ($row['sync_status'] ?? 0),
            $this->validTimestamp($row['synced_at'] ?? null),
            $this->nullIfEmpty($row['sync_error'] ?? null),
            $this->nullIfEmpty($row['synced_gcn'] ?? null),
        ];
    }

    private function migrateTblBaoPhi(): void
    {
        $totalSource = (int) $this->pdo->query('SELECT COUNT(*) FROM tblbaophi')->fetchColumn();
        $targetTotal = $this->maxRows > 0 ? min($totalSource, $this->maxRows) : $totalSource;
        $this->logProgress("Bắt đầu chuyển đổi tblbaophi: {$targetTotal} / {$totalSource} dòng...");

        $lastId = 0;
        $seenSoFar = 0;
        $tStart = microtime(true);
        $sel = $this->pdo->prepare('SELECT * FROM tblbaophi WHERE id > :last_id ORDER BY id ASC LIMIT :lim');
        $anyTouched = false;

        while (true) {
            $lim = $this->batchSize;
            if ($this->maxRows > 0) {
                $remaining = $this->maxRows - $seenSoFar;
                if ($remaining <= 0) {
                    break;
                }
                $lim = min($lim, $remaining);
            }

            $sel->bindValue(':last_id', $lastId, PDO::PARAM_INT);
            $sel->bindValue(':lim', $lim, PDO::PARAM_INT);
            $sel->execute();
            $rows = $sel->fetchAll();

            if (empty($rows)) {
                break;
            }

            $lastId = (int) $rows[count($rows) - 1]['id'];
            $seenSoFar += count($rows);

            Database::transaction(function () use ($rows, &$anyTouched): void {
                $itemRows = [];
                foreach ($rows as $row) {
                    $lid = (int) $row['id'];
                    $soHoSo = trim((string) ($row['sohoso'] ?? ''));
                    $soTbp = $this->nullIfEmpty($row['sothongbaonoptien'] ?? null);
                    $idPd = $this->nullIfEmpty($row['idpheduyet'] ?? null);

                    $feeNoticeId = $this->resolveOrCreateFeeNoticeCached($soHoSo, $soTbp, $idPd, $row);
                    if ($feeNoticeId === null) {
                        $this->queueAnomaly('tblbaophi', $lid, $soHoSo, 'ORPHAN_FEE_ITEM', 'sohoso', $soHoSo, 'Không tìm thấy hồ sơ tương ứng trong cnhq_dossiers.');
                        continue;
                    }

                    $itemRows[] = [
                        $lid,
                        $feeNoticeId,
                        (int) ($row['Tick'] ?? 1) ? 1 : 0,
                        $this->nullIfEmpty($row['stt'] ?? null),
                        (string) ($row['loaiphi'] ?? ''),
                        isset($row['dongia']) && is_numeric($row['dongia']) ? round((float) $row['dongia'], 2) : null,
                        isset($row['soluong']) && is_numeric($row['soluong']) ? round((float) $row['soluong'], 2) : null,
                        isset($row['thanhtien']) && is_numeric($row['thanhtien']) ? round((float) $row['thanhtien'], 2) : null,
                        isset($row['sl1']) && is_numeric($row['sl1']) ? (int) $row['sl1'] : null,
                        isset($row['dot1']) && is_numeric($row['dot1']) ? round((float) $row['dot1'], 2) : null,
                        isset($row['sl2']) && is_numeric($row['sl2']) ? (int) $row['sl2'] : null,
                        isset($row['dot2']) && is_numeric($row['dot2']) ? round((float) $row['dot2'], 2) : null,
                        $this->nullIfEmpty($row['ghichu'] ?? null),
                        $this->validTimestamp($row['created'] ?? null) ?? date('Y-m-d H:i:s'),
                    ];
                }

                if (!empty($itemRows)) {
                    $this->bulkUpsert(
                        'cnhq_fee_notice_items',
                        [
                            'legacy_baophi_id', 'fee_notice_id', 'is_active', 'stt', 'loaiphi',
                            'dongia', 'soluong', 'thanhtien', 'sl1', 'dot1', 'sl2', 'dot2', 'ghichu', 'created_at',
                        ],
                        $itemRows,
                        'fee_notice_id = VALUES(fee_notice_id),
                         is_active = VALUES(is_active),
                         stt = VALUES(stt),
                         loaiphi = VALUES(loaiphi),
                         dongia = VALUES(dongia),
                         soluong = VALUES(soluong),
                         thanhtien = VALUES(thanhtien),
                         sl1 = VALUES(sl1),
                         dot1 = VALUES(dot1),
                         sl2 = VALUES(sl2),
                         dot2 = VALUES(dot2),
                         ghichu = VALUES(ghichu)'
                    );
                    $this->processedFeeItems += count($itemRows);
                    $anyTouched = true;
                }
                $this->flushAnomalies();
            });

            $this->logBatchProgress('tblbaophi', $seenSoFar, $targetTotal, $tStart);
        }

        if ($anyTouched) {
            $this->logProgress('Đang tổng hợp lại tiền trước VAT / VAT / sau VAT cho cnhq_fee_notices...');
            $this->pdo->exec(
                'UPDATE cnhq_fee_notices fn
                 LEFT JOIN (
                     SELECT fee_notice_id, COALESCE(SUM(CASE WHEN is_active = 1 THEN COALESCE(thanhtien, 0) ELSE 0 END), 0) AS subtotal
                     FROM cnhq_fee_notice_items
                     GROUP BY fee_notice_id
                 ) agg ON agg.fee_notice_id = fn.id
                 SET fn.tong_truoc_vat = COALESCE(agg.subtotal, 0),
                     fn.tien_vat = ROUND(COALESCE(agg.subtotal, 0) * (fn.vat_rate / 100), 0),
                     fn.tong_sau_vat = COALESCE(agg.subtotal, 0) + ROUND(COALESCE(agg.subtotal, 0) * (fn.vat_rate / 100), 0)'
            );
        }
    }

    /** @param array<string, mixed> $row */
    private function resolveOrCreateFeeNoticeCached(string $soHoSo, ?string $soTbp, ?string $idPd, array $row): ?int
    {
        $dossierId = $this->dossierCache[$soHoSo] ?? null;
        if ($dossierId === null) {
            return null;
        }

        if ($soTbp !== null) {
            $k = $dossierId . '|' . $soTbp;
            if (isset($this->feeNoticeByDossierTbp[$k])) {
                return $this->feeNoticeByDossierTbp[$k];
            }
        }

        $batchId = null;
        if ($idPd !== null) {
            $bKey = $dossierId . '|' . $idPd;
            $batchId = $this->batchCache[$bKey] ?? null;
            if ($batchId !== null && isset($this->feeNoticeByBatch[$batchId])) {
                return $this->feeNoticeByBatch[$batchId];
            }
        }

        if ($soTbp === null && $batchId === null && isset($this->feeNoticeByDossierFallback[$dossierId])) {
            return $this->feeNoticeByDossierFallback[$dossierId];
        }

        $ngayTbp = $this->parseSafeDate($row['ngay_tbp'] ?? null, 'tblbaophi', (int) $row['id'], $soHoSo, 'ngay_tbp');
        $isDraft = ($soTbp === null || str_ends_with(strtoupper($soTbp), '/DT')) ? 1 : 0;

        $ins = $this->pdo->prepare(
            'INSERT INTO cnhq_fee_notices (dossier_id, batch_id, so_thong_bao_nop_tien, is_draft, ngay_tbp)
             VALUES (:did, :bid, :tbp, :draft, :ngay)'
        );
        $ins->execute([
            ':did' => $dossierId,
            ':bid' => $batchId,
            ':tbp' => $soTbp,
            ':draft' => $isDraft,
            ':ngay' => $ngayTbp,
        ]);
        $newId = (int) $this->pdo->lastInsertId();
        if ($batchId !== null) {
            $this->feeNoticeByBatch[$batchId] = $newId;
        }
        if ($soTbp !== null) {
            $this->feeNoticeByDossierTbp[$dossierId . '|' . $soTbp] = $newId;
        } elseif ($batchId === null) {
            $this->feeNoticeByDossierFallback[$dossierId] = $newId;
        }
        return $newId;
    }

    // =========================================================================
    // BULK SQL HELPERS (Chunk tự động dưới giới hạn 65,535 placeholders)
    // =========================================================================

    /**
     * @param array<int, string> $columns
     * @param array<int, array<int, mixed>> $rows
     */
    private function bulkInsert(string $table, array $columns, array $rows): void
    {
        $this->bulkUpsert($table, $columns, $rows, null);
    }

    /**
     * @param array<int, string> $columns
     * @param array<int, array<int, mixed>> $rows
     */
    private function bulkUpsert(string $table, array $columns, array $rows, ?string $onDuplicateSql): void
    {
        if (empty($rows)) {
            return;
        }
        $colCount = count($columns);
        $maxRowsPerChunk = max(1, min(300, intdiv(40000, $colCount)));
        $colSql = implode(', ', array_map(static fn (string $c): string => "`{$c}`", $columns));
        $rowPlaceholder = '(' . implode(',', array_fill(0, $colCount, '?')) . ')';

        foreach (array_chunk($rows, $maxRowsPerChunk) as $chunk) {
            $placeholders = implode(', ', array_fill(0, count($chunk), $rowPlaceholder));
            $sql = "INSERT INTO `{$table}` ({$colSql}) VALUES {$placeholders}";
            if ($onDuplicateSql !== null && trim($onDuplicateSql) !== '') {
                $sql .= " ON DUPLICATE KEY UPDATE {$onDuplicateSql}";
            }
            $params = [];
            foreach ($chunk as $r) {
                foreach ($r as $v) {
                    $params[] = $v;
                }
            }
            $stmt = $this->pdo->prepare($sql);
            $stmt->execute($params);
        }
    }

    /** @param array<int, int> $ids */
    private function bulkDeleteByIn(string $table, string $col, array $ids): void
    {
        if (empty($ids)) {
            return;
        }
        foreach (array_chunk($ids, 500) as $chunk) {
            $ph = implode(',', array_fill(0, count($chunk), '?'));
            $stmt = $this->pdo->prepare("DELETE FROM `{$table}` WHERE `{$col}` IN ({$ph})");
            $stmt->execute($chunk);
        }
    }

    private function flushAnomalies(): void
    {
        if (empty($this->anomalyQueue)) {
            return;
        }
        $this->bulkInsert(
            'cnhq_migration_anomalies',
            ['run_id', 'source_table', 'source_id', 'so_ho_so', 'anomaly_type', 'column_name', 'raw_value', 'detail'],
            $this->anomalyQueue
        );
        $this->anomalyQueue = [];
    }

    // =========================================================================
    // COUNTERS & RECONCILIATION
    // =========================================================================

    /** @return array<int, array<string, mixed>> */
    private function initializeCounters(): array
    {
        $counter = new CounterService($this->pdo);

        $rowsHs = $this->pdo->query(
            "SELECT
                CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 2), '/', -1) AS UNSIGNED) AS nam,
                UPPER(SUBSTRING_INDEX(so_ho_so, '/', -1)) AS mien,
                MAX(CAST(SUBSTRING_INDEX(so_ho_so, '/', 1) AS UNSIGNED)) AS max_so
             FROM cnhq_dossiers
             WHERE so_ho_so REGEXP '^[0-9]+/[0-9]{4}/(MB|MT|MN)$'
             GROUP BY nam, mien"
        )->fetchAll();

        foreach ($rowsHs as $r) {
            $nam = (int) $r['nam'];
            $maxSo = (int) $r['max_so'];
            $counter->syncMinValue('SO_HO_SO:ALL', $nam, $maxSo);
        }

        try {
            foreach ($this->pdo->query('SELECT nam, so_hien_tai FROM tb_bo_dem_so') as $r) {
                $counter->syncMinValue('SO_HO_SO:ALL', (int) $r['nam'], (int) $r['so_hien_tai']);
            }
        } catch (\Throwable) {
        }

        $rowsGcn = $this->pdo->query(
            "SELECT ma_i, YEAR(ngay_cap_gcn) AS nam, MAX(ma_nnnn) AS max_so
             FROM cnhq_certificates
             WHERE is_temp_gcn = 0 AND ma_i IN ('A','B','C','Q') AND ngay_cap_gcn IS NOT NULL AND ma_nnnn IS NOT NULL
             GROUP BY ma_i, nam"
        )->fetchAll();

        foreach ($rowsGcn as $r) {
            $gcnKey = ((string) $r['ma_i'] === 'Q') ? 'SO_GCN:Q' : 'SO_GCN:ALL';
            $counter->syncMinValue($gcnKey, (int) $r['nam'], (int) $r['max_so']);
        }

        $rowsTbp = $this->pdo->query(
            "SELECT
                CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(so_thong_bao_nop_tien, '/', 2), '/', -1) AS UNSIGNED) AS nam,
                UPPER(SUBSTRING_INDEX(so_thong_bao_nop_tien, 'BP-', -1)) AS suffix,
                MAX(CAST(SUBSTRING_INDEX(so_thong_bao_nop_tien, '/', 1) AS UNSIGNED)) AS max_so
             FROM cnhq_fee_notices
             WHERE is_draft = 0 AND so_thong_bao_nop_tien REGEXP '^[0-9]+/[0-9]{4}/BP-(MB|MN|MT|TT)$'
             GROUP BY nam, suffix"
        )->fetchAll();

        foreach ($rowsTbp as $r) {
            $tbpKey = ((string) $r['suffix'] === 'TT') ? 'SO_TBP:TT' : 'SO_TBP:ALL';
            $counter->syncMinValue($tbpKey, (int) $r['nam'], (int) $r['max_so']);
        }

        $maxVn = (int) $this->pdo->query(
            "SELECT COALESCE(MAX(CAST(RIGHT(maquanly, 5) AS UNSIGNED)), 0)
             FROM tbldn1 WHERE LEFT(maquanly, 1) IN ('A','B','C') AND CHAR_LENGTH(maquanly) >= 8"
        )->fetchColumn();
        $maxInt = (int) $this->pdo->query(
            "SELECT COALESCE(MAX(CAST(RIGHT(maquanly, 5) AS UNSIGNED)), 0)
             FROM tbldn1 WHERE LEFT(maquanly, 1) = 'I' AND CHAR_LENGTH(maquanly) >= 8"
        )->fetchColumn();

        $counter->syncMinValue('MA_QUAN_LY:VN', 0, $maxVn);
        $counter->syncMinValue('MA_QUAN_LY:INT', 0, $maxInt);

        return $this->pdo->query('SELECT counter_key, nam, current_value FROM cnhq_counters ORDER BY counter_key, nam')->fetchAll();
    }

    /** @return array<string, mixed> */
    private function buildReconciliationReport(): array
    {
        $srcDossiers = (int) $this->pdo->query("SELECT COUNT(DISTINCT COALESCE(NULLIF(TRIM(so_ho_so), ''), CONCAT('MISSING_SO_HO_SO_', id))) FROM tblcnhq")->fetchColumn();
        $dstDossiers = (int) $this->pdo->query('SELECT COUNT(*) FROM cnhq_dossiers')->fetchColumn();

        $srcProducts = (int) $this->pdo->query('SELECT COUNT(*) FROM tblcnhq')->fetchColumn();
        $dstProducts = (int) $this->pdo->query('SELECT COUNT(*) FROM cnhq_products')->fetchColumn();

        $srcOfficialGcn = (int) $this->pdo->query("SELECT COUNT(*) FROM tblcnhq WHERE so_gcn IS NOT NULL AND so_gcn <> '' AND LEFT(so_gcn, 1) IN ('A','B','C','Q')")->fetchColumn();
        $dstOfficialGcn = (int) $this->pdo->query('SELECT COUNT(*) FROM cnhq_certificates WHERE is_temp_gcn = 0')->fetchColumn();

        $srcFeeActiveSum = round((float) $this->pdo->query('SELECT COALESCE(SUM(CASE WHEN Tick = 1 THEN COALESCE(thanhtien, 0) ELSE 0 END), 0) FROM tblbaophi')->fetchColumn(), 2);
        $dstFeeActiveSum = round((float) $this->pdo->query('SELECT COALESCE(SUM(CASE WHEN is_active = 1 THEN COALESCE(thanhtien, 0) ELSE 0 END), 0) FROM cnhq_fee_notice_items')->fetchColumn(), 2);

        return [
            'dossiers' => ['source' => $srcDossiers, 'target' => $dstDossiers, 'matched' => $srcDossiers === $dstDossiers],
            'products' => ['source' => $srcProducts, 'target' => $dstProducts, 'matched' => $srcProducts === $dstProducts],
            'official_gcn' => ['source' => $srcOfficialGcn, 'target' => $dstOfficialGcn, 'matched' => $srcOfficialGcn === $dstOfficialGcn],
            'fee_active_subtotal_vnd' => ['source' => $srcFeeActiveSum, 'target' => $dstFeeActiveSum, 'matched' => abs($srcFeeActiveSum - $dstFeeActiveSum) < 0.01],
        ];
    }

    // =========================================================================
    // PARSING & LOGGING HELPERS
    // =========================================================================

    private function logProgress(string $msg): void
    {
        if (!$this->showProgress) {
            return;
        }
        echo '[' . date('H:i:s') . '] ' . $msg . PHP_EOL;
        @flush();
    }

    private function logBatchProgress(string $table, int $done, int $total, float $startedAt): void
    {
        if (!$this->showProgress) {
            return;
        }
        $elapsed = max(0.01, microtime(true) - $startedAt);
        $pct = $total > 0 ? min(100, round(($done / $total) * 100, 1)) : 100;
        $rate = (int) round($done / $elapsed);
        $eta = ($rate > 0 && $total > $done) ? (int) ceil(($total - $done) / $rate) : 0;
        $this->logProgress(sprintf(
            '%s: %d / %d dòng (%.1f%%) | tốc độ ~%d dòng/giây | còn lại ~%ds',
            $table,
            $done,
            $total,
            $pct,
            $rate,
            $eta
        ));
    }

    /** @return array<int, string> */
    private function splitStarHash(mixed $val): array
    {
        $str = trim((string) ($val ?? ''));
        if ($str === '') {
            return [];
        }
        return array_map(static fn (string $s): string => trim($s), explode('#*', $str));
    }

    /** @param array<string, array<int, string>> $fieldMap */
    private function checkDelimiterMismatch(array $fieldMap, string $table, int $sourceId, string $soHoSo, string $group): int
    {
        $maxLen = 0;
        $nonZeroLens = [];
        foreach ($fieldMap as $col => $arr) {
            $len = count($arr);
            if ($len > $maxLen) {
                $maxLen = $len;
            }
            if ($len > 0) {
                $nonZeroLens[$col] = $len;
            }
        }
        if (count(array_unique(array_values($nonZeroLens))) > 1) {
            $this->queueAnomaly(
                $table,
                $sourceId,
                $soHoSo,
                'DELIMITER_MISMATCH',
                $group,
                json_encode($nonZeroLens, JSON_UNESCAPED_UNICODE) ?: '',
                'Số phần tử phân tách #* không khớp giữa các cột song song.'
            );
        }
        return $maxLen;
    }

    private function parseSafeDate(mixed $raw, string $table, int $sourceId, string $soHoSo, string $col): ?string
    {
        $val = trim((string) ($raw ?? ''));
        if ($val === '' || $val === '0000-00-00' || $val === '0000-00-00 00:00:00' || strtoupper($val) === 'NULL') {
            return null;
        }
        $val = trim((string) preg_replace('/\p{Cf}+/u', '', $val));
        if ($val === '') {
            return null;
        }

        $formats = ['Y-m-d', 'Y-m-d H:i:s', 'd/m/Y', 'j/n/Y', 'd-m-Y', 'Y/m/d'];
        foreach ($formats as $fmt) {
            $dt = DateTimeImmutable::createFromFormat('!' . $fmt, $val);
            if ($dt instanceof DateTimeImmutable && $dt->format($fmt) === $val) {
                $year = (int) $dt->format('Y');
                if ($year >= 1990 && $year <= 2100) {
                    return $dt->format('Y-m-d');
                }
            }
        }

        $this->queueAnomaly($table, $sourceId, $soHoSo, 'INVALID_DATE', $col, $val, 'Không thể parse ngày hợp lệ; giữ NULL và bảo toàn raw nếu có.');
        return null;
    }

    private function validTimestamp(mixed $raw): ?string
    {
        $val = trim((string) ($raw ?? ''));
        if ($val === '' || str_starts_with($val, '0000-00-00')) {
            return null;
        }
        $ts = strtotime($val);
        return $ts !== false ? date('Y-m-d H:i:s', $ts) : null;
    }

    private function nullIfEmpty(mixed $val): ?string
    {
        if ($val === null) {
            return null;
        }
        $s = trim((string) $val);
        return $s === '' ? null : $s;
    }

    private function normKey(string $val): string
    {
        return mb_strtolower(trim($val), 'UTF-8');
    }

    /** @param array<string, int> $map */
    private function lookupId(array $map, ?string $name): ?int
    {
        if ($name === null) {
            return null;
        }
        return $map[$this->normKey($name)] ?? null;
    }

    private function inferMaIFromSoHoSo(string $soHoSo): string
    {
        $upper = strtoupper($soHoSo);
        if (str_ends_with($upper, '/MN')) {
            return 'B';
        }
        if (str_ends_with($upper, '/MT')) {
            return 'C';
        }
        if (str_ends_with($upper, '/TEST')) {
            return 'Q';
        }
        return 'A';
    }

    private function queueAnomaly(string $table, int $sourceId, string $soHoSo, string $type, string $col, string $raw, string $detail): void
    {
        $this->anomalyQueue[] = [
            $this->runId,
            $table,
            $sourceId,
            substr($soHoSo, 0, 100),
            $type,
            $col,
            substr($raw, 0, 1000),
            $detail,
        ];
        $this->anomalyCounts[$type] = ($this->anomalyCounts[$type] ?? 0) + 1;
    }
}

try {
    $showProgress = $isCli && $outputFormat !== 'json';
    $migrator = new CnhqMigrator(Database::pdo(), $batchSize, $showProgress, $onlyNew, $maxRows);
    $report = $migrator->run();

    if ($outputFormat === 'json') {
        if (!$isCli) {
            header('Content-Type: application/json; charset=utf-8');
        }
        echo json_encode(['success' => true, 'data' => $report], JSON_PRETTY_PRINT | JSON_UNESCAPED_UNICODE) . PHP_EOL;
        exit(0);
    }

    if (!$isCli) {
        header('Content-Type: text/plain; charset=utf-8');
    }

    $rec = $report['reconciliation'];
    echo "=================================================================\n";
    echo " BÁO CÁO ĐỐI SOÁT CHUYỂN ĐỔI DỮ LIỆU (migrate_tblcnhq.php)\n";
    echo "=================================================================\n";
    echo "Run ID              : {$report['run_id']}\n";
    echo "Thời gian chạy      : {$report['duration_seconds']} giây ({$report['batches_executed']} lô x {$report['batch_size']} dòng)\n";
    echo "Dòng tblcnhq xử lý  : {$report['processed_products']} (bỏ qua đã có: {$report['skipped_products']})\n";
    echo "Dòng tblbaophi xử lý: {$report['processed_fee_items']}\n";
    echo "-----------------------------------------------------------------\n";
    echo sprintf("Hồ sơ (dossiers)    : Nguồn = %-8d | Đích = %-8d | %s\n", $rec['dossiers']['source'], $rec['dossiers']['target'], $rec['dossiers']['matched'] ? 'KHỚP 100%' : 'LỆCH');
    echo sprintf("Sản phẩm (products) : Nguồn = %-8d | Đích = %-8d | %s\n", $rec['products']['source'], $rec['products']['target'], $rec['products']['matched'] ? 'KHỚP 100%' : 'LỆCH');
    echo sprintf("GCN chính thức      : Nguồn = %-8d | Đích = %-8d | %s\n", $rec['official_gcn']['source'], $rec['official_gcn']['target'], $rec['official_gcn']['matched'] ? 'KHỚP 100%' : 'LỆCH');
    echo sprintf("Tổng tiền TBP (Tick): Nguồn = %-15s | Đích = %-15s | %s\n", number_format($rec['fee_active_subtotal_vnd']['source'], 0, ',', '.'), number_format($rec['fee_active_subtotal_vnd']['target'], 0, ',', '.'), $rec['fee_active_subtotal_vnd']['matched'] ? 'KHỚP 100%' : 'LỆCH');
    echo "-----------------------------------------------------------------\n";
    echo "Tổng anomaly ghi vào cnhq_migration_anomalies: {$report['anomalies_total']}\n";
    foreach ($report['anomalies_by_type'] as $type => $cnt) {
        echo "  - {$type}: {$cnt}\n";
    }
    echo "-----------------------------------------------------------------\n";
    echo "Bộ đếm cnhq_counters đã khởi tạo (" . count($report['counters_initialized']) . " khóa):\n";
    foreach ($report['counters_initialized'] as $c) {
        echo sprintf("  - %-18s | Năm: %-4d | Giá trị hiện tại: %d\n", $c['counter_key'], $c['nam'], $c['current_value']);
    }
    echo "=================================================================\n";
} catch (Throwable $e) {
    if (!$isCli) {
        http_response_code(500);
        header('Content-Type: application/json; charset=utf-8');
        echo json_encode([
            'success' => false,
            'error' => ['code' => 'MIGRATION_FAILED', 'message' => $e->getMessage()],
        ], JSON_UNESCAPED_UNICODE);
    } else {
        fwrite(STDERR, "[ERROR] " . $e->getMessage() . PHP_EOL);
    }
    exit(1);
}
