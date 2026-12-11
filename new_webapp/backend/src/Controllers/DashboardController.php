<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Policies\PolicyGuard;
use App\Services\CertificateCodeService;
use PDO;

/**
 * Dashboard Tổng quan điều hành — 1 API tổng hợp duy nhất (GET /dashboard/overview).
 *
 * Nguyên tắc:
 * - Mọi số liệu đều lọc theo Data Scope của người dùng (PolicyGuard::buildDossierScopeWhere) + bộ lọc miền.
 * - Doanh thu / TBP / Hóa đơn: tổng hợp trực tiếp từ cnhq_fee_notices (mỗi TBP 1 dòng),
 *   TUYỆT ĐỐI không JOIN cnhq_products để tránh nhân bản tiền theo số sản phẩm (AUD-CALC-01).
 *   Chỉ trả về khi user có quyền report.accounting hoặc invoice.confirm_paid.
 * - 100% PDO Prepared Statements (mỗi placeholder đặt tên duy nhất, tương thích ATTR_EMULATE_PREPARES = false).
 */
final class DashboardController
{
    /** Trạm quy trình (pipeline) theo thứ tự nghiệp vụ. */
    private const PIPELINE_STAGES = [
        ['key' => 'moi', 'label' => 'Đăng ký mới', 'statuses' => ['Đăng ký mới']],
        ['key' => 'cho_phan_cong', 'label' => 'Chờ phân công', 'statuses' => ['Chờ phân công']],
        ['key' => 'xu_ly', 'label' => 'Đang xử lý', 'statuses' => [
            'Chờ xử lý', 'Đang xử lý', 'Thẩm định chưa nhất trí', 'Thẩm định không nhất trí',
            'Không phê duyệt', 'Không nhất trí', 'Chờ phê duyệt gia hạn xử lý',
        ]],
        ['key' => 'tdnb', 'label' => 'Chờ/Đang TĐNB', 'statuses' => ['Chờ thẩm định', 'Đang thẩm định', 'Thẩm định nhất trí']],
        ['key' => 'pdnb', 'label' => 'Chờ PDNB', 'statuses' => ['Chờ phê duyệt nội bộ', 'Đang phê duyệt nội bộ']],
        ['key' => 'tdtt', 'label' => 'Chờ/Đang TĐTT', 'statuses' => ['Chờ thẩm định tập trung', 'Đang thẩm định tập trung']],
        ['key' => 'da_cap_so', 'label' => 'Đã cấp số', 'statuses' => [
            'Cấp GCN, cấp TBP', 'Cấp GCN, không cấp TBP', 'Không cấp GCN, cấp TBP', 'Đã phê duyệt',
        ]],
        ['key' => 'cho_nop_phi', 'label' => 'Chờ nộp phí', 'statuses' => ['Chờ nộp phí']],
        ['key' => 'da_nop_phi', 'label' => 'Đã nộp phí (chờ trả GCN)', 'statuses' => ['Đã nộp phí']],
    ];

    /** Trạng thái rẽ nhánh (dừng xử lý / luân chuyển) hiển thị riêng bên dưới pipeline. */
    private const SIDE_STAGES = [
        ['key' => 'cho_pd_dung', 'label' => 'Chờ phê duyệt dừng', 'statuses' => ['Chờ phê duyệt dừng xử lý']],
        ['key' => 'dung_xu_ly', 'label' => 'Dừng xử lý', 'statuses' => ['Dừng xử lý']],
        ['key' => 'cho_pd_tiep_tuc', 'label' => 'Chờ phê duyệt tiếp tục', 'statuses' => ['Chờ phê duyệt tiếp tục xử lý']],
        ['key' => 'cho_luan_chuyen', 'label' => 'Chờ luân chuyển miền', 'statuses' => ['Chờ luân chuyển']],
    ];

    /** Các trạng thái còn "đồng hồ" deadline (chưa được TĐTT phê duyệt cấp số). */
    private const DEADLINE_ACTIVE = [
        'Chờ phân công', 'Chờ xử lý', 'Đang xử lý', 'Thẩm định chưa nhất trí', 'Thẩm định không nhất trí',
        'Không phê duyệt', 'Không nhất trí', 'Chờ phê duyệt gia hạn xử lý',
        'Chờ thẩm định', 'Đang thẩm định', 'Thẩm định nhất trí',
        'Chờ phê duyệt nội bộ', 'Đang phê duyệt nội bộ',
        'Chờ thẩm định tập trung', 'Đang thẩm định tập trung',
        'Chờ phê duyệt dừng xử lý',
    ];

    /** Trạng thái kết thúc — không tính vào "hồ sơ chưa kết thúc". */
    private const TERMINAL = [
        'Hoàn thành', 'Đã trả GCN', 'Không cấp GCN', 'Không cấp GCN, không cấp TBP', 'HS cũ', 'Kết thúc xử lý', 'Hủy',
    ];

    private const NXL_ACTIVE = [
        'Chờ xử lý', 'Đang xử lý', 'Thẩm định chưa nhất trí', 'Thẩm định không nhất trí', 'Không phê duyệt', 'Không nhất trí',
    ];

    public function overview(Request $request): void
    {
        $pdo = Database::pdo();
        $user = $request->user ?? [];
        $perms = (array) ($user['permissions'] ?? []);
        $roles = (array) ($user['roles'] ?? []);
        $isAdmin = in_array('SUPER_ADMIN', $roles, true);
        $has = static fn (string $p): bool => $isAdmin || in_array($p, $perms, true);

        // ---- Bộ lọc kỳ & miền ----
        $year = (int) $request->input('year', (int) date('Y'));
        if ($year < 2000 || $year > 2100) {
            $year = (int) date('Y');
        }
        $month = (int) $request->input('month', 0);
        if ($month < 0 || $month > 12) {
            $month = 0;
        }

        $scopeName = (string) ($user['data_scope'] ?? 'OWN');
        $allowedRegions = $scopeName === 'ALL'
            ? ['A', 'B', 'C']
            : array_values(array_unique(array_map('strtoupper', (array) ($user['allowed_regions'] ?? []))));
        $availableRegions = array_values(array_intersect($allowedRegions, ['A', 'B', 'C']));

        $regionIn = strtoupper(trim((string) $request->input('region', 'ALL')));
        $region = '';
        if ($regionIn !== '' && $regionIn !== 'ALL') {
            if (!in_array($regionIn, ['A', 'B', 'C'], true)) {
                Response::error('VALIDATION_ERROR', 'Miền lọc phải là ALL, A, B hoặc C.', 422);
            }
            if ($scopeName !== 'ALL' && !in_array($regionIn, $availableRegions, true)) {
                Response::error('FORBIDDEN', 'Bạn không có quyền xem số liệu của miền này.', 403);
            }
            $region = $regionIn;
        }

        [$from, $to, $prevFrom, $prevTo] = $this->resolvePeriod($year, $month);

        // ---- Điều kiện nền: Data Scope + miền ----
        $scope = PolicyGuard::buildDossierScopeWhere($user, 'd');
        $baseSql = $scope['sql'];
        $baseParams = $scope['params'];
        if ($region !== '') {
            $baseSql .= ' AND d.ma_i = :f_region';
            $baseParams[':f_region'] = $region;
        }
        $base = ['sql' => $baseSql, 'params' => $baseParams];

        $today = date('Y-m-d');
        $soon = date('Y-m-d', strtotime('+2 days'));

        $canFinance = $has('report.accounting') || $has('invoice.confirm_paid');
        $canWorkload = $has('dossier.assign') || $has('batch.approve_pdnb') || $has('batch.approve_tdtt') || $has('batch.revoke_approval');
        $showRegionSplit = in_array($scopeName, ['ALL', 'MULTI_REGION'], true) && count($availableRegions) > 1 && $region === '';

        // ================= KPI 1: Hồ sơ tiếp nhận trong kỳ =================
        $recvCur = $this->receivedByRegion($pdo, $base, $from, $to);
        $recvPrev = $this->receivedByRegion($pdo, $base, $prevFrom, $prevTo);
        $recvTotal = array_sum($recvCur);
        $recvPrevTotal = array_sum($recvPrev);

        // ================= KPI 2: Hồ sơ đang xử lý (snapshot hiện tại) =================
        $openTotal = $this->countOpenDossiers($pdo, $base);
        $choPhanCong = $this->countInStatuses($pdo, $base, ['Chờ phân công']);
        $workingStatuses = array_merge(self::PIPELINE_STAGES[2]['statuses'], self::PIPELINE_STAGES[3]['statuses'], self::PIPELINE_STAGES[4]['statuses']);
        $working = $this->countInStatuses($pdo, $base, $workingStatuses);
        $choTdtt = $this->countInStatuses($pdo, $base, self::PIPELINE_STAGES[5]['statuses']);

        // ================= KPI 3: Deadline =================
        $deadline = $this->deadlineCounts($pdo, $base, $today, $soon);

        // ================= KPI 4: GCN đã cấp trong kỳ =================
        $gcnByPt = $this->gcnByMethod($pdo, $base, $from, $to);
        $gcnTotal = array_sum($gcnByPt);
        $gcnPrevTotal = array_sum($this->gcnByMethod($pdo, $base, $prevFrom, $prevTo));

        // ================= KPI 5: Doanh thu & thu phí (chỉ khi có quyền) =================
        $finance = null;
        $revenueMonthly = null;
        if ($canFinance) {
            $finance = $this->financeSummary($pdo, $base, $from, $to, $prevFrom, $prevTo);
            $revenueMonthly = $this->revenueMonthly($pdo, $base, $year);
        }

        // ================= Xu hướng 12 tháng =================
        $trendReceived = $this->monthlyReceived($pdo, $base, $year);
        $trendGcn = $this->monthlyGcn($pdo, $base, $year);

        // ================= Cơ cấu PT / Nguồn gốc =================
        $dist = $this->distribution($pdo, $base, $from, $to);

        // ================= Pipeline =================
        $stages = [];
        foreach (self::PIPELINE_STAGES as $st) {
            $c = $this->countInStatusesFull($pdo, $base, $st['statuses']);
            $stages[] = $st + ['dossiers' => $c['dossiers'], 'products' => $c['products']];
        }
        $side = [];
        foreach (self::SIDE_STAGES as $st) {
            $c = $this->countInStatusesFull($pdo, $base, $st['statuses']);
            $side[] = $st + ['dossiers' => $c['dossiers'], 'products' => $c['products']];
        }

        // ================= Tải công việc & Việc cần tôi xử lý =================
        $workload = $canWorkload ? $this->workload($pdo, $base, $today) : null;
        $myTasks = $this->myTasks($pdo, $base, $user, $has, $canFinance);

        // ================= Danh sách nóng =================
        $hot = $this->hotList($pdo, $base, $today, $soon);

        // ================= Cảnh báo & việc chờ duyệt =================
        $alerts = $this->alerts($pdo, $base, $has, $year);

        Response::ok([
            'filters' => [
                'year' => $year,
                'month' => $month,
                'region' => $region === '' ? 'ALL' : $region,
                'period_from' => $from,
                'period_to' => $to,
                'prev_from' => $prevFrom,
                'prev_to' => $prevTo,
            ],
            'scope' => [
                'data_scope' => $scopeName,
                'available_regions' => $availableRegions,
            ],
            'capabilities' => [
                'finance' => $canFinance,
                'workload' => $canWorkload,
                'region_split' => $showRegionSplit,
            ],
            'kpi' => [
                'received' => [
                    'total' => $recvTotal,
                    'prev' => $recvPrevTotal,
                    'pct' => $this->pct($recvTotal, $recvPrevTotal),
                    'by_region' => $showRegionSplit ? [
                        'A' => (int) ($recvCur['A'] ?? 0),
                        'B' => (int) ($recvCur['B'] ?? 0),
                        'C' => (int) ($recvCur['C'] ?? 0),
                    ] : null,
                ],
                'in_progress' => [
                    'total' => $openTotal,
                    'cho_phan_cong' => $choPhanCong,
                    'dang_xu_ly' => $working,
                    'cho_tdtt' => $choTdtt,
                ],
                'deadline' => $deadline,
                'gcn' => [
                    'total' => $gcnTotal,
                    'prev' => $gcnPrevTotal,
                    'pct' => $this->pct($gcnTotal, $gcnPrevTotal),
                    'by_pt' => (object) $gcnByPt,
                ],
                'finance' => $finance,
            ],
            'trend' => [
                'received' => $trendReceived,
                'gcn' => $trendGcn,
                'revenue_paid' => $revenueMonthly['paid'] ?? null,
                'revenue_pending' => $revenueMonthly['pending'] ?? null,
            ],
            'distribution' => $dist,
            'pipeline' => ['stages' => $stages, 'side' => $side],
            'workload' => $workload,
            'my_tasks' => $myTasks,
            'hot_list' => $hot,
            'alerts' => $alerts,
            'generated_at' => date('Y-m-d H:i:s'),
        ]);
    }

    // =========================================================================
    // KỲ BÁO CÁO
    // =========================================================================

    /** @return array{0: string, 1: string, 2: string, 3: string} */
    private function resolvePeriod(int $year, int $month): array
    {
        if ($month >= 1) {
            $start = new \DateTimeImmutable(sprintf('%04d-%02d-01', $year, $month));
            $end = $start->modify('last day of this month');
            $prevStart = $start->modify('-1 month');
            $prevEnd = $prevStart->modify('last day of this month');
        } else {
            $start = new \DateTimeImmutable(sprintf('%04d-01-01', $year));
            $end = new \DateTimeImmutable(sprintf('%04d-12-31', $year));
            $prevStart = new \DateTimeImmutable(sprintf('%04d-01-01', $year - 1));
            $prevEnd = new \DateTimeImmutable(sprintf('%04d-12-31', $year - 1));
        }
        return [$start->format('Y-m-d'), $end->format('Y-m-d'), $prevStart->format('Y-m-d'), $prevEnd->format('Y-m-d')];
    }

    private function pct(int|float $cur, int|float $prev): ?float
    {
        if ($prev <= 0) {
            return null;
        }
        return round((($cur - $prev) / $prev) * 100, 1);
    }

    // =========================================================================
    // TRUY VẤN LÕI
    // =========================================================================

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array<string, int> map ma_i => số hồ sơ
     */
    private function receivedByRegion(PDO $pdo, array $base, string $from, string $to): array
    {
        $sql = "SELECT d.ma_i AS ma_i, COUNT(*) AS c
                FROM cnhq_dossiers d
                WHERE {$base['sql']}
                  AND COALESCE(d.ngay_dang_ky, DATE(d.created_at)) BETWEEN :p_from AND :p_to
                GROUP BY d.ma_i";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($base['params'] + [':p_from' => $from, ':p_to' => $to]);
        $out = [];
        foreach ($stmt->fetchAll() as $r) {
            $out[strtoupper((string) $r['ma_i'])] = (int) $r['c'];
        }
        return $out;
    }

    /** @param array{sql: string, params: array<string, mixed>} $base */
    private function countOpenDossiers(PDO $pdo, array $base): int
    {
        $params = $base['params'];
        $in = $this->inList('term', self::TERMINAL, $params);
        $sql = "SELECT COUNT(DISTINCT d.id)
                FROM cnhq_dossiers d
                INNER JOIN cnhq_products p ON p.dossier_id = d.id
                WHERE {$base['sql']} AND p.trang_thai NOT IN ({$in})";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        return (int) $stmt->fetchColumn();
    }

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @param array<int, string> $statuses
     */
    private function countInStatuses(PDO $pdo, array $base, array $statuses): int
    {
        return $this->countInStatusesFull($pdo, $base, $statuses)['dossiers'];
    }

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @param array<int, string> $statuses
     * @param array<string, mixed> $extraParams
     * @return array{dossiers: int, products: int}
     */
    private function countInStatusesFull(PDO $pdo, array $base, array $statuses, string $extraSql = '', array $extraParams = []): array
    {
        $params = $base['params'] + $extraParams;
        $in = $this->inList('st', $statuses, $params);
        $sql = "SELECT COUNT(DISTINCT d.id) AS dc, COUNT(p.id) AS pc
                FROM cnhq_dossiers d
                INNER JOIN cnhq_products p ON p.dossier_id = d.id
                WHERE {$base['sql']} AND p.trang_thai IN ({$in}) {$extraSql}";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $r = $stmt->fetch() ?: [];
        return ['dossiers' => (int) ($r['dc'] ?? 0), 'products' => (int) ($r['pc'] ?? 0)];
    }

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array{overdue: int, due_soon: int}
     */
    private function deadlineCounts(PDO $pdo, array $base, string $today, string $soon): array
    {
        $params = $base['params'];
        $in = $this->inList('dl', self::DEADLINE_ACTIVE, $params);
        $params[':dl_today_a'] = $today;
        $params[':dl_today_b'] = $today;
        $params[':dl_soon'] = $soon;
        $sql = "SELECT
                    COUNT(DISTINCT CASE WHEN d.deadline < :dl_today_a THEN d.id END) AS overdue,
                    COUNT(DISTINCT CASE WHEN d.deadline >= :dl_today_b AND d.deadline <= :dl_soon THEN d.id END) AS due_soon
                FROM cnhq_dossiers d
                INNER JOIN cnhq_products p ON p.dossier_id = d.id
                WHERE {$base['sql']} AND d.deadline IS NOT NULL AND p.trang_thai IN ({$in})";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $r = $stmt->fetch() ?: [];
        return ['overdue' => (int) ($r['overdue'] ?? 0), 'due_soon' => (int) ($r['due_soon'] ?? 0)];
    }

    /**
     * GCN chính thức đã cấp trong kỳ, nhóm theo Phương thức (certificates 1-1 products => không nhân bản).
     *
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array<string, int>
     */
    private function gcnByMethod(PDO $pdo, array $base, string $from, string $to): array
    {
        $sql = "SELECT p.phuong_thuc_chung_nhan AS pt, COUNT(*) AS c
                FROM cnhq_certificates c
                INNER JOIN cnhq_products p ON p.id = c.product_id
                INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
                WHERE {$base['sql']} AND c.is_temp_gcn = 0 AND c.ngay_cap_gcn BETWEEN :p_from AND :p_to
                GROUP BY p.phuong_thuc_chung_nhan
                ORDER BY p.phuong_thuc_chung_nhan";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($base['params'] + [':p_from' => $from, ':p_to' => $to]);
        $out = [];
        foreach ($stmt->fetchAll() as $r) {
            $out[(string) $r['pt']] = (int) $r['c'];
        }
        return $out;
    }

    /**
     * Doanh thu: 1 dòng = 1 TBP chính thức (cnhq_fee_notices), KHÔNG join products.
     *
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array<string, mixed>
     */
    private function financeSummary(PDO $pdo, array $base, string $from, string $to, string $prevFrom, string $prevTo): array
    {
        $sql = "SELECT
                    COUNT(*) AS tbp_count,
                    COALESCE(SUM(fn.tong_sau_vat), 0) AS total,
                    COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN COALESCE(fn.so_tien_da_thu, fn.tong_sau_vat) ELSE 0 END), 0) AS paid,
                    COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NULL OR TRIM(fn.so_hoa_don) = '' THEN fn.tong_sau_vat ELSE 0 END), 0) AS pending,
                    COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN 1 ELSE 0 END), 0) AS paid_count,
                    COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NULL OR TRIM(fn.so_hoa_don) = '' THEN 1 ELSE 0 END), 0) AS pending_count
                FROM cnhq_fee_notices fn
                INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
                WHERE {$base['sql']} AND fn.is_draft = 0
                  AND COALESCE(fn.ngay_tbp, DATE(fn.created_at)) BETWEEN :p_from AND :p_to";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($base['params'] + [':p_from' => $from, ':p_to' => $to]);
        $cur = $stmt->fetch() ?: [];
        $stmt->execute($base['params'] + [':p_from' => $prevFrom, ':p_to' => $prevTo]);
        $prev = $stmt->fetch() ?: [];

        // Tách riêng doanh thu từ Hồ sơ Combo (Combo 1 phần & Combo toàn phần)
        $comboSql = "SELECT
                        COUNT(*) AS combo_count,
                        SUM(CASE WHEN d.hinhthuc_combo = 'Combo toàn phần' THEN 1 ELSE 0 END) AS full_count,
                        SUM(CASE WHEN d.hinhthuc_combo = 'Combo 1 phần' THEN 1 ELSE 0 END) AS partial_count,
                        COALESCE(SUM(COALESCE(d.combo_dg, 0)), 0) AS combo_total,
                        COALESCE(SUM(CASE WHEN d.hinhthuc_combo = 'Combo toàn phần' THEN COALESCE(d.combo_dg, 0) ELSE 0 END), 0) AS full_total,
                        COALESCE(SUM(CASE WHEN d.hinhthuc_combo = 'Combo 1 phần' THEN COALESCE(d.combo_dg, 0) ELSE 0 END), 0) AS partial_total
                     FROM cnhq_dossiers d
                     WHERE {$base['sql']}
                       AND d.hinhthuc_combo IN ('Combo 1 phần', 'Combo toàn phần')
                       AND COALESCE(d.combo_ngay_thu, d.ngay_dang_ky, DATE(d.created_at)) BETWEEN :p_from AND :p_to";
        $comboStmt = $pdo->prepare($comboSql);
        $comboStmt->execute($base['params'] + [':p_from' => $from, ':p_to' => $to]);
        $combo = $comboStmt->fetch() ?: [];

        $total = (float) ($cur['total'] ?? 0);
        $paid = (float) ($cur['paid'] ?? 0);
        $prevTotal = (float) ($prev['total'] ?? 0);

        return [
            'tbp_count' => (int) ($cur['tbp_count'] ?? 0),
            'total' => $total,
            'paid' => $paid,
            'pending' => (float) ($cur['pending'] ?? 0),
            'paid_count' => (int) ($cur['paid_count'] ?? 0),
            'pending_count' => (int) ($cur['pending_count'] ?? 0),
            'paid_rate' => $total > 0 ? round($paid / $total * 100, 1) : null,
            'prev_total' => $prevTotal,
            'pct' => $this->pct($total, $prevTotal),
            'combo_count' => (int) ($combo['combo_count'] ?? 0),
            'combo_full_count' => (int) ($combo['full_count'] ?? 0),
            'combo_partial_count' => (int) ($combo['partial_count'] ?? 0),
            'combo_total' => (float) ($combo['combo_total'] ?? 0),
            'combo_full_total' => (float) ($combo['full_total'] ?? 0),
            'combo_partial_total' => (float) ($combo['partial_total'] ?? 0),
        ];
    }

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array{paid: array<int, float>, pending: array<int, float>}
     */
    private function revenueMonthly(PDO $pdo, array $base, int $year): array
    {
        $sql = "SELECT MONTH(COALESCE(fn.ngay_tbp, DATE(fn.created_at))) AS m,
                       COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' THEN fn.tong_sau_vat ELSE 0 END), 0) AS paid,
                       COALESCE(SUM(CASE WHEN fn.so_hoa_don IS NULL OR TRIM(fn.so_hoa_don) = '' THEN fn.tong_sau_vat ELSE 0 END), 0) AS pending
                FROM cnhq_fee_notices fn
                INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
                WHERE {$base['sql']} AND fn.is_draft = 0
                  AND COALESCE(fn.ngay_tbp, DATE(fn.created_at)) BETWEEN :y_from AND :y_to
                GROUP BY MONTH(COALESCE(fn.ngay_tbp, DATE(fn.created_at)))";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($base['params'] + [':y_from' => "{$year}-01-01", ':y_to' => "{$year}-12-31"]);
        $paid = array_fill(0, 12, 0.0);
        $pending = array_fill(0, 12, 0.0);
        foreach ($stmt->fetchAll() as $r) {
            $i = (int) $r['m'] - 1;
            if ($i >= 0 && $i < 12) {
                $paid[$i] = (float) $r['paid'];
                $pending[$i] = (float) $r['pending'];
            }
        }
        return ['paid' => $paid, 'pending' => $pending];
    }

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array<int, int>
     */
    private function monthlyReceived(PDO $pdo, array $base, int $year): array
    {
        $sql = "SELECT MONTH(COALESCE(d.ngay_dang_ky, DATE(d.created_at))) AS m, COUNT(*) AS c
                FROM cnhq_dossiers d
                WHERE {$base['sql']}
                  AND COALESCE(d.ngay_dang_ky, DATE(d.created_at)) BETWEEN :y_from AND :y_to
                GROUP BY MONTH(COALESCE(d.ngay_dang_ky, DATE(d.created_at)))";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($base['params'] + [':y_from' => "{$year}-01-01", ':y_to' => "{$year}-12-31"]);
        $out = array_fill(0, 12, 0);
        foreach ($stmt->fetchAll() as $r) {
            $i = (int) $r['m'] - 1;
            if ($i >= 0 && $i < 12) {
                $out[$i] = (int) $r['c'];
            }
        }
        return $out;
    }

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array<int, int>
     */
    private function monthlyGcn(PDO $pdo, array $base, int $year): array
    {
        $sql = "SELECT MONTH(c.ngay_cap_gcn) AS m, COUNT(*) AS cnt
                FROM cnhq_certificates c
                INNER JOIN cnhq_products p ON p.id = c.product_id
                INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
                WHERE {$base['sql']} AND c.is_temp_gcn = 0
                  AND c.ngay_cap_gcn BETWEEN :y_from AND :y_to
                GROUP BY MONTH(c.ngay_cap_gcn)";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($base['params'] + [':y_from' => "{$year}-01-01", ':y_to' => "{$year}-12-31"]);
        $out = array_fill(0, 12, 0);
        foreach ($stmt->fetchAll() as $r) {
            $i = (int) $r['m'] - 1;
            if ($i >= 0 && $i < 12) {
                $out[$i] = (int) $r['cnt'];
            }
        }
        return $out;
    }

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array<string, array<int, array<string, mixed>>>
     */
    private function distribution(PDO $pdo, array $base, string $from, string $to): array
    {
        $where = "{$base['sql']} AND COALESCE(d.ngay_dang_ky, DATE(d.created_at)) BETWEEN :p_from AND :p_to";
        $params = $base['params'] + [':p_from' => $from, ':p_to' => $to];

        // 1. Phương thức chứng nhận
        $stmt = $pdo->prepare(
            "SELECT p.phuong_thuc_chung_nhan AS k, COUNT(*) AS c
             FROM cnhq_products p INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
             WHERE {$where} GROUP BY p.phuong_thuc_chung_nhan ORDER BY p.phuong_thuc_chung_nhan"
        );
        $stmt->execute($params);
        $byPt = [];
        foreach ($stmt->fetchAll() as $r) {
            $k = trim((string) $r['k']);
            $byPt[] = ['key' => $k, 'label' => $k !== '' ? "PT{$k}" : 'Chưa xác định', 'count' => (int) $r['c']];
        }

        // 2. Nguồn gốc (Nhập khẩu / SXTN)
        $stmt2 = $pdo->prepare(
            "SELECT COALESCE(NULLIF(TRIM(p.nguon_goc_nhap_khau_sxtn), ''), 'Chưa xác định') AS k, COUNT(*) AS c
             FROM cnhq_products p INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
             WHERE {$where} GROUP BY k ORDER BY c DESC"
        );
        $stmt2->execute($params);
        $byOrigin = [];
        foreach ($stmt2->fetchAll() as $r) {
            $byOrigin[] = ['label' => (string) $r['k'], 'count' => (int) $r['c']];
        }

        // 3. Hãng sản xuất
        $stmt3 = $pdo->prepare(
            "SELECT COALESCE(NULLIF(TRIM(p.hang_san_xuat_vn), ''), 'Chưa xác định') AS k, COUNT(*) AS c
             FROM cnhq_products p INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
             WHERE {$where} GROUP BY k ORDER BY c DESC"
        );
        $stmt3->execute($params);
        $rawHsx = array_map(
            static fn (array $r): array => ['label' => (string) $r['k'], 'count' => (int) $r['c']],
            $stmt3->fetchAll()
        );
        $byManufacturer = $this->compactPieSeries($rawHsx, 8);

        // 4. Phòng đo / Đơn vị đo kiểm (đếm số SP đo tại từng ĐVĐK)
        $stmt4 = $pdo->prepare(
            "SELECT TRIM(tr.ten_don_vi_do_kiem_vn) AS k, COUNT(DISTINCT p.id) AS c
             FROM cnhq_product_test_reports tr
             INNER JOIN cnhq_products p ON p.id = tr.product_id
             INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
             WHERE {$where}
               AND tr.ten_don_vi_do_kiem_vn IS NOT NULL
               AND TRIM(tr.ten_don_vi_do_kiem_vn) <> ''
             GROUP BY TRIM(tr.ten_don_vi_do_kiem_vn)
             ORDER BY c DESC"
        );
        $stmt4->execute($params);
        $rawLab = array_map(
            static fn (array $r): array => ['label' => (string) $r['k'], 'count' => (int) $r['c']],
            $stmt4->fetchAll()
        );
        $byLab = $this->compactPieSeries($rawLab, 8);

        // 5. Quy chuẩn kỹ thuật (QCVN): 1 SP có thể đo nhiều QCVN -> tách từng QCVN và đếm
        $pStmt = $pdo->prepare(
            "SELECT p.id, p.quy_chuan_ky_thuat
             FROM cnhq_products p INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
             WHERE {$where}"
        );
        $pStmt->execute($params);
        $prodRows = $pStmt->fetchAll();

        $qByPid = [];
        if (!empty($prodRows)) {
            $qStmt = $pdo->prepare(
                "SELECT pq.product_id, pq.qcvn_code
                 FROM cnhq_product_qcvns pq
                 INNER JOIN cnhq_products p ON p.id = pq.product_id
                 INNER JOIN cnhq_dossiers d ON d.id = p.dossier_id
                 WHERE {$where}"
            );
            $qStmt->execute($params);
            foreach ($qStmt->fetchAll() as $qr) {
                $qByPid[(int) $qr['product_id']][] = (string) $qr['qcvn_code'];
            }
        }

        $qcvnCounts = [];
        foreach ($prodRows as $pr) {
            $pid = (int) $pr['id'];
            $codes = [];
            if (!empty($qByPid[$pid])) {
                foreach ($qByPid[$pid] as $rawCode) {
                    foreach (CertificateCodeService::splitQcvn($rawCode) as $part) {
                        $codes[$part] = true;
                    }
                }
            } else {
                foreach (CertificateCodeService::splitQcvn((string) ($pr['quy_chuan_ky_thuat'] ?? '')) as $part) {
                    $codes[$part] = true;
                }
            }
            foreach (array_keys($codes) as $qCode) {
                $qcvnCounts[$qCode] = ($qcvnCounts[$qCode] ?? 0) + 1;
            }
        }
        arsort($qcvnCounts, SORT_NUMERIC);
        $rawQcvn = [];
        foreach ($qcvnCounts as $qCode => $cnt) {
            $rawQcvn[] = ['label' => (string) $qCode, 'count' => (int) $cnt];
        }
        $byQcvn = $this->compactPieSeries($rawQcvn, 10);

        return [
            'by_pt' => $byPt,
            'by_origin' => $byOrigin,
            'by_manufacturer' => $byManufacturer,
            'by_lab' => $byLab,
            'by_qcvn' => $byQcvn,
        ];
    }

    /**
     * Giữ tối đa $limit mục lớn nhất cho biểu đồ tròn, phần còn lại gom thành "Khác".
     *
     * @param array<int, array{label: string, count: int}> $rows
     * @return array<int, array{label: string, count: int}>
     */
    private function compactPieSeries(array $rows, int $limit = 8): array
    {
        if (count($rows) <= $limit) {
            return $rows;
        }
        $head = array_slice($rows, 0, $limit);
        $rest = array_slice($rows, $limit);
        $otherCount = 0;
        foreach ($rest as $r) {
            $otherCount += (int) $r['count'];
        }
        if ($otherCount > 0) {
            $head[] = ['label' => sprintf('Khác (%d mục)', count($rest)), 'count' => $otherCount];
        }
        return $head;
    }

    /**
     * Tải công việc NXL / NTĐ (hồ sơ đang ôm + quá hạn) cho Lãnh đạo / Admin.
     *
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array<int, array<string, mixed>>
     */
    private function workload(PDO $pdo, array $base, string $today): array
    {
        $staff = [];

        $paramsX = $base['params'];
        $inX = $this->inList('wx', self::DEADLINE_ACTIVE, $paramsX);
        $paramsX[':wx_today'] = $today;
        $stmt = $pdo->prepare(
            "SELECT d.nguoi_xu_ly_id AS uid, MAX(d.nguoi_xu_ly) AS name,
                    COUNT(DISTINCT d.id) AS open_cnt,
                    COUNT(DISTINCT CASE WHEN d.deadline < :wx_today THEN d.id END) AS overdue
             FROM cnhq_dossiers d
             INNER JOIN cnhq_products p ON p.dossier_id = d.id
             WHERE {$base['sql']} AND d.nguoi_xu_ly_id IS NOT NULL AND p.trang_thai IN ({$inX})
             GROUP BY d.nguoi_xu_ly_id
             ORDER BY open_cnt DESC
             LIMIT 40"
        );
        $stmt->execute($paramsX);
        foreach ($stmt->fetchAll() as $r) {
            $uid = (int) $r['uid'];
            $staff[$uid] = [
                'id' => $uid,
                'name' => (string) $r['name'],
                'nxl_open' => (int) $r['open_cnt'],
                'nxl_overdue' => (int) $r['overdue'],
                'ntd_open' => 0,
                'ntd_overdue' => 0,
            ];
        }

        $paramsT = $base['params'];
        $inT = $this->inList('wt', ['Chờ thẩm định', 'Đang thẩm định', 'Thẩm định nhất trí', 'Thẩm định chưa nhất trí', 'Thẩm định không nhất trí'], $paramsT);
        $paramsT[':wt_today'] = $today;
        $stmt2 = $pdo->prepare(
            "SELECT d.nguoi_tham_dinh_id AS uid, MAX(d.nguoi_tham_dinh) AS name,
                    COUNT(DISTINCT d.id) AS open_cnt,
                    COUNT(DISTINCT CASE WHEN d.deadline < :wt_today THEN d.id END) AS overdue
             FROM cnhq_dossiers d
             INNER JOIN cnhq_products p ON p.dossier_id = d.id
             WHERE {$base['sql']} AND d.nguoi_tham_dinh_id IS NOT NULL AND p.trang_thai IN ({$inT})
             GROUP BY d.nguoi_tham_dinh_id
             ORDER BY open_cnt DESC
             LIMIT 40"
        );
        $stmt2->execute($paramsT);
        foreach ($stmt2->fetchAll() as $r) {
            $uid = (int) $r['uid'];
            if (!isset($staff[$uid])) {
                $staff[$uid] = [
                    'id' => $uid,
                    'name' => (string) $r['name'],
                    'nxl_open' => 0,
                    'nxl_overdue' => 0,
                    'ntd_open' => 0,
                    'ntd_overdue' => 0,
                ];
            }
            $staff[$uid]['ntd_open'] = (int) $r['open_cnt'];
            $staff[$uid]['ntd_overdue'] = (int) $r['overdue'];
        }

        $list = array_values($staff);
        usort($list, static fn (array $a, array $b): int => ($b['nxl_open'] + $b['ntd_open']) <=> ($a['nxl_open'] + $a['ntd_open']));
        return array_slice($list, 0, 30);
    }

    /**
     * "Việc cần tôi xử lý ngay" — chỉ các đầu việc user có quyền thao tác.
     *
     * @param array{sql: string, params: array<string, mixed>} $base
     * @param array<string, mixed> $user
     * @return array<int, array<string, mixed>>
     */
    private function myTasks(PDO $pdo, array $base, array $user, callable $has, bool $canFinance): array
    {
        $uid = (int) ($user['id'] ?? 0);
        $tasks = [];

        $add = function (string $key, string $label, string $icon, array $statuses, array $linkExtra = [], string $extraSql = '', array $extraParams = []) use ($pdo, $base, &$tasks): void {
            $c = $this->countInStatusesFull($pdo, $base, $statuses, $extraSql, $extraParams);
            $tasks[] = [
                'key' => $key,
                'label' => $label,
                'icon' => $icon,
                'count' => $c['dossiers'],
                'query' => ['trang_thai' => implode(',', $statuses)] + $linkExtra,
            ];
        };

        if ($has('dossier.receive')) {
            $add('receive', 'Hồ sơ mới chờ tiếp nhận chính thức', 'pi pi-inbox', ['Đăng ký mới']);
        }
        if ($has('dossier.assign')) {
            $add('assign', 'Hồ sơ chờ phân công NXL / NTĐ', 'pi pi-user-plus', ['Chờ phân công']);
        }
        $add('nxl', 'Hồ sơ tôi đang xử lý (NXL)', 'pi pi-pencil', self::NXL_ACTIVE, ['assigned' => 'nxl'], ' AND d.nguoi_xu_ly_id = :me_nxl', [':me_nxl' => $uid]);
        $add('ntd', 'Hồ sơ chờ tôi thẩm định (NTĐ)', 'pi pi-eye', ['Chờ thẩm định', 'Đang thẩm định'], ['assigned' => 'ntd'], ' AND d.nguoi_tham_dinh_id = :me_ntd', [':me_ntd' => $uid]);
        if ($has('batch.approve_pdnb')) {
            $add('pdnb', 'Hồ sơ chờ tôi phê duyệt nội bộ', 'pi pi-check-square', ['Chờ phê duyệt nội bộ', 'Đang phê duyệt nội bộ']);
        }
        if ($has('batch.approve_tdtt')) {
            $add('tdtt', 'Đợt chờ thẩm định tập trung', 'pi pi-verified', ['Chờ thẩm định tập trung', 'Đang thẩm định tập trung']);
        }
        if ($has('deadline.approve')) {
            $add('extension', 'Đề nghị gia hạn chờ phê duyệt', 'pi pi-calendar-clock', ['Chờ phê duyệt gia hạn xử lý']);
        }
        if (!empty($user['can_approve_stop_resume'])) {
            $add('stop_resume', 'Đề nghị dừng / tiếp tục xử lý chờ duyệt', 'pi pi-pause-circle', ['Chờ phê duyệt dừng xử lý', 'Chờ phê duyệt tiếp tục xử lý']);
        }
        if (!empty($user['quyenxl'])) {
            $add('after_approval', 'Hồ sơ đã cấp số — tôi cần chuyển nộp phí / trả GCN', 'pi pi-send', [
                'Cấp GCN, cấp TBP', 'Cấp GCN, không cấp TBP', 'Không cấp GCN, cấp TBP', 'Đã phê duyệt',
            ], ['assigned' => 'nxl'], ' AND d.nguoi_xu_ly_id = :me_nxl2', [':me_nxl2' => $uid]);
        }
        if ($has('certificate.deliver')) {
            $add('deliver', 'Hồ sơ đã nộp phí — chờ trả GCN', 'pi pi-box', ['Đã nộp phí']);
        }
        if ($canFinance && $has('invoice.confirm_paid')) {
            $stmt = $pdo->prepare(
                "SELECT COUNT(*) FROM cnhq_fee_notices fn
                 INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
                 WHERE {$base['sql']} AND fn.is_draft = 0
                   AND (fn.so_hoa_don IS NULL OR TRIM(fn.so_hoa_don) = '')"
            );
            $stmt->execute($base['params']);
            $tasks[] = [
                'key' => 'invoice',
                'label' => 'TBP chính thức chưa nhập hóa đơn / nộp phí',
                'icon' => 'pi pi-receipt',
                'count' => (int) $stmt->fetchColumn(),
                'route' => '/accounting/invoices',
                'query' => [],
            ];
        }

        return $tasks;
    }

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array<int, array<string, mixed>>
     */
    private function hotList(PDO $pdo, array $base, string $today, string $soon): array
    {
        $params = $base['params'];
        $in = $this->inList('hl', self::DEADLINE_ACTIVE, $params);
        $params[':hl_today'] = $today;
        $params[':hl_soon'] = $soon;
        $sql = "SELECT d.id, d.so_ho_so, d.ma_i, d.don_vi_de_nghi_cnhq_vn, d.nguoi_xu_ly, d.deadline,
                       DATEDIFF(d.deadline, :hl_today) AS days_left,
                       (SELECT GROUP_CONCAT(DISTINCT p2.trang_thai SEPARATOR ' | ') FROM cnhq_products p2 WHERE p2.dossier_id = d.id) AS trang_thai_summary
                FROM cnhq_dossiers d
                WHERE {$base['sql']}
                  AND d.deadline IS NOT NULL AND d.deadline <= :hl_soon
                  AND EXISTS (SELECT 1 FROM cnhq_products p WHERE p.dossier_id = d.id AND p.trang_thai IN ({$in}))
                ORDER BY d.deadline ASC, d.id ASC
                LIMIT 15";
        $stmt = $pdo->prepare($sql);
        $stmt->execute($params);
        $rows = $stmt->fetchAll();
        foreach ($rows as &$r) {
            $r['id'] = (int) $r['id'];
            $r['days_left'] = (int) $r['days_left'];
        }
        unset($r);
        return $rows;
    }

    /**
     * @param array{sql: string, params: array<string, mixed>} $base
     * @return array<string, mixed>
     */
    private function alerts(PDO $pdo, array $base, callable $has, int $year): array
    {
        $pendingExtension = $this->countInStatuses($pdo, $base, ['Chờ phê duyệt gia hạn xử lý']);
        $pendingTransfer = $this->countInStatuses($pdo, $base, ['Chờ luân chuyển']);
        $pendingStop = $this->countInStatuses($pdo, $base, ['Chờ phê duyệt dừng xử lý']);
        $pendingResume = $this->countInStatuses($pdo, $base, ['Chờ phê duyệt tiếp tục xử lý']);

        // Danh mục chưa duyệt (theo quyền duyệt danh mục của user)
        $catalogDefs = [
            ['perm' => 'catalog.dn.approve', 'table' => 'tbldn1', 'label' => 'Doanh nghiệp', 'route' => '/catalogs/enterprises'],
            ['perm' => 'catalog.product.approve', 'table' => 'tbltensp', 'label' => 'Tên sản phẩm', 'route' => '/catalogs/products'],
            ['perm' => 'catalog.iso.approve', 'table' => 'tblchungchi', 'label' => 'Chứng chỉ ISO / Nhà máy', 'route' => '/catalogs/iso-certificates'],
            ['perm' => 'catalog.manufacturer.approve', 'table' => 'tblhsx1', 'label' => 'Hãng sản xuất', 'route' => '/catalogs/manufacturers'],
            ['perm' => 'catalog.lab.approve', 'table' => 'tbldvdk', 'label' => 'Đơn vị đo kiểm', 'route' => '/catalogs/labs'],
        ];
        $catalogs = [];
        foreach ($catalogDefs as $def) {
            if (!$has($def['perm'])) {
                continue;
            }
            try {
                $cnt = (int) $pdo->query("SELECT COUNT(*) FROM `{$def['table']}` WHERE duyet = 'Chưa duyệt'")->fetchColumn();
            } catch (\Throwable) {
                $cnt = 0;
            }
            $catalogs[] = ['label' => $def['label'], 'count' => $cnt, 'route' => $def['route']];
        }

        // Cảnh báo lủng số GCN / TBP / Hồ sơ
        $gaps = null;
        if ($has('report.sequence_gaps')) {
            try {
                $g = (new ReportController())->computeSequenceGaps($pdo, $year);
                $gaps = [
                    'year' => $year,
                    'total' => (int) ($g['total_gaps'] ?? 0),
                    'dossier' => count((array) ($g['dossier_gaps'] ?? [])),
                    'gcn' => count((array) ($g['gcn_gaps'] ?? [])),
                    'tbp' => count((array) ($g['tbp_gaps'] ?? [])),
                ];
            } catch (\Throwable) {
                $gaps = null;
            }
        }

        // Chứng chỉ ISO sắp hết hạn (<50 ngày) / đã hết hạn
        $iso = null;
        if ($has('catalog.iso.view')) {
            try {
                $r = $pdo->query(
                    "SELECT
                        COALESCE(SUM(CASE WHEN DATEDIFF(ngay_het_han_iso_pt1, CURDATE()) < 0 THEN 1 ELSE 0 END), 0) AS expired,
                        COALESCE(SUM(CASE WHEN DATEDIFF(ngay_het_han_iso_pt1, CURDATE()) BETWEEN 0 AND 49 THEN 1 ELSE 0 END), 0) AS expiring
                     FROM tblchungchi
                     WHERE ngay_het_han_iso_pt1 IS NOT NULL"
                )->fetch() ?: [];
                $iso = ['expired' => (int) ($r['expired'] ?? 0), 'expiring' => (int) ($r['expiring'] ?? 0)];
            } catch (\Throwable) {
                $iso = null;
            }
        }

        return [
            'pending_extension' => $pendingExtension,
            'pending_transfer' => $pendingTransfer,
            'pending_stop' => $pendingStop,
            'pending_resume' => $pendingResume,
            'catalogs' => $catalogs,
            'gaps' => $gaps,
            'iso' => $iso,
        ];
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    /**
     * Sinh danh sách placeholder đặt tên duy nhất cho mệnh đề IN (...).
     *
     * @param array<int, string> $values
     * @param array<string, mixed> $params
     */
    private function inList(string $prefix, array $values, array &$params): string
    {
        $ph = [];
        foreach (array_values($values) as $i => $v) {
            $k = ':' . $prefix . '_' . $i;
            $ph[] = $k;
            $params[$k] = $v;
        }
        return implode(', ', $ph);
    }
}
