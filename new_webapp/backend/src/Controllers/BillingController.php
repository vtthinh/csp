<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Policies\PolicyGuard;
use App\Services\AuditLogService;
use App\Services\DocxTemplateService;
use App\Services\FeeCalculatorService;
use App\Services\NotificationService;
use PDO;

/**
 * Giai đoạn 4: Báo giá, Thông báo nộp tiền (TBP), Hóa đơn VAT & Xác nhận nộp phí, Xuất GCN (.docx / .zip).
 * - Dùng chung FeeCalculatorService duy nhất cho cả Báo giá & TBP.
 * - Tôn trọng tài khoản ngân hàng MSB Hà Nội thống nhất 3 miền & pt7_method_fee_mode từ cnhq_settings.
 */
final class BillingController
{
    public function previewQuote(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);
        $products = $this->loadProductsWithRelations($pdo, $id);
        $refDate = trim((string) $request->input('reference_date', '')) ?: null;

        try {
            $calc = FeeCalculatorService::calculate($pdo, $dossier, $products, $refDate);
        } catch (\DomainException $e) {
            Response::error('MISSING_ENTERPRISE_QUYMO', $e->getMessage(), 422);
        }
        Response::ok([
            'dossier' => [
                'id' => (int) $dossier['id'],
                'so_ho_so' => $dossier['so_ho_so'],
                'so_tbg' => $dossier['so_tbg'],
                'don_vi_de_nghi_cnhq_vn' => $dossier['don_vi_de_nghi_cnhq_vn'],
                'ten_don_vi_bao_phi' => $dossier['ten_don_vi_bao_phi'],
                'hinhthuc_combo' => $dossier['hinhthuc_combo'],
            ],
            'product_count' => count($products),
            'calculation' => $calc,
        ]);
    }

    public function exportQuote(Request $request): void
    {
        $id = (int) ($request->params['id'] ?? 0);
        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $id, $request->user ?? []);
        $products = $this->loadProductsWithRelations($pdo, $id);
        $refDate = trim((string) $request->input('reference_date', '')) ?: null;

        try {
            $calc = FeeCalculatorService::calculate($pdo, $dossier, $products, $refDate);
        } catch (\DomainException $e) {
            Response::error('MISSING_ENTERPRISE_QUYMO', $e->getMessage(), 422);
        }
        $binary = DocxTemplateService::generateQuoteDocx($dossier, $products, $calc);
        $safe = preg_replace('/[^A-Za-z0-9_-]/', '_', (string) $dossier['so_ho_so']) ?: ('HS_' . $id);

        AuditLogService::record($request, "Xuất Thông báo giá (.docx) cho HS {$dossier['so_ho_so']}", 'cnhq_dossiers', $pdo);
        $this->streamBinary($binary, 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', "Thong_Bao_Gia_{$safe}.docx");
    }

    public function getFeeNotice(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);

        $fnStmt = $pdo->prepare('SELECT * FROM cnhq_fee_notices WHERE batch_id = :bid LIMIT 1');
        $fnStmt->execute([':bid' => $batchId]);
        $feeNotice = $fnStmt->fetch();

        $items = [];
        if ($feeNotice) {
            $iStmt = $pdo->prepare('SELECT * FROM cnhq_fee_notice_items WHERE fee_notice_id = :fid ORDER BY id ASC');
            $iStmt->execute([':fid' => (int) $feeNotice['id']]);
            $items = $iStmt->fetchAll();
            foreach ($items as &$it) {
                $it['is_active'] = (bool) $it['is_active'];
                $it['dongia'] = $it['dongia'] !== null ? (float) $it['dongia'] : null;
                $it['soluong'] = $it['soluong'] !== null ? (float) $it['soluong'] : null;
                $it['thanhtien'] = $it['thanhtien'] !== null ? (float) $it['thanhtien'] : null;
            }
            unset($it);
        }

        // Lấy bản snapshot Dự thảo tại thời điểm TĐTT phê duyệt (Phương án 1) để LĐ đối chiếu
        $draftSnapshot = null;
        $hasChangedSinceApproval = false;
        $hStmt = $pdo->prepare(
            "SELECT meta_json FROM cnhq_status_history
             WHERE batch_id = :bid AND action = 'APPROVE_TDTT'
             ORDER BY id DESC LIMIT 1"
        );
        $hStmt->execute([':bid' => $batchId]);
        $rawMeta = $hStmt->fetchColumn();
        if (is_string($rawMeta) && $rawMeta !== '') {
            $meta = json_decode($rawMeta, true);
            if (is_array($meta) && !empty($meta['draft_tbp_snapshot']) && is_array($meta['draft_tbp_snapshot'])) {
                $draftSnapshot = $meta['draft_tbp_snapshot'];
                if ($feeNotice) {
                    $curTotal = round((float) ($feeNotice['tong_sau_vat'] ?? 0), 0);
                    $snapTotal = round((float) ($draftSnapshot['tong_sau_vat'] ?? 0), 0);
                    $snapItems = is_array($draftSnapshot['items'] ?? null) ? $draftSnapshot['items'] : [];
                    if ($curTotal !== $snapTotal || count($items) !== count($snapItems)) {
                        $hasChangedSinceApproval = true;
                    } else {
                        foreach ($items as $idx => $curIt) {
                            $sIt = $snapItems[$idx] ?? [];
                            if (
                                (string) ($curIt['loaiphi'] ?? '') !== (string) ($sIt['loaiphi'] ?? '')
                                || (bool) ($curIt['is_active'] ?? true) !== (bool) ($sIt['is_active'] ?? true)
                                || round((float) ($curIt['thanhtien'] ?? 0), 0) !== round((float) ($sIt['thanhtien'] ?? 0), 0)
                            ) {
                                $hasChangedSinceApproval = true;
                                break;
                            }
                        }
                    }
                }
            }
        }

        $settings = FeeCalculatorService::loadBillingSettings($pdo);
        $feeAccess = $this->evaluateFeeEditAccess($batch, $dossier, $feeNotice ?: null, $request->user ?? []);

        Response::ok([
            'batch' => $batch,
            'dossier' => [
                'id' => (int) $dossier['id'],
                'so_ho_so' => $dossier['so_ho_so'],
                'don_vi_de_nghi_cnhq_vn' => $dossier['don_vi_de_nghi_cnhq_vn'],
                'ten_don_vi_bao_phi' => $dossier['ten_don_vi_bao_phi'],
                'ma_so_dn_bao_phi' => $dossier['ma_so_dn_bao_phi'],
                'hinhthuc_combo' => $dossier['hinhthuc_combo'],
            ],
            'fee_notice' => $feeNotice ?: null,
            'items' => $items,
            'can_edit_fee' => $feeAccess['allowed'],
            'fee_lock_reason' => $feeAccess['reason'],
            'draft_snapshot' => $draftSnapshot,
            'has_changed_since_approval' => $hasChangedSinceApproval,
            'settings' => [
                'bank_account_unified' => $settings['bank_account_unified'],
                'fee_vat_rate' => $settings['fee_vat_rate'],
                'pt7_method_fee_mode' => $settings['pt7_method_fee_mode'],
            ],
        ]);
    }

    public function recalculateFeeNotice(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);

        $fnStmt = $pdo->prepare('SELECT * FROM cnhq_fee_notices WHERE batch_id = :bid LIMIT 1');
        $fnStmt->execute([':bid' => $batchId]);
        $existing = $fnStmt->fetch();
        $this->assertCanEditFee($batch, $dossier, $existing ?: null, $request->user ?? []);

        $products = $this->loadProductsWithRelations($pdo, (int) $dossier['id'], $batchId);
        try {
            $calc = FeeCalculatorService::calculate($pdo, $dossier, $products);
        } catch (\DomainException $e) {
            Response::error('MISSING_ENTERPRISE_QUYMO', $e->getMessage(), 422);
        }

        $feeNoticeId = Database::transaction(static function (PDO $db) use ($request, $batchId, $dossier, $existing, $calc): int {
            if ($existing) {
                $fnId = (int) $existing['id'];
                $db->prepare(
                    'UPDATE cnhq_fee_notices SET tong_truoc_vat = :sub, vat_rate = :vr, tien_vat = :vat, tong_sau_vat = :tot WHERE id = :id'
                )->execute([
                    ':sub' => $calc['subtotal'],
                    ':vr' => $calc['vat_rate'],
                    ':vat' => $calc['vat_amount'],
                    ':tot' => $calc['total_after_vat'],
                    ':id' => $fnId,
                ]);
            } else {
                $db->prepare(
                    'INSERT INTO cnhq_fee_notices (dossier_id, batch_id, so_thong_bao_nop_tien, is_draft, ngay_tbp, tong_truoc_vat, vat_rate, tien_vat, tong_sau_vat)
                     VALUES (:did, :bid, :so, 1, CURDATE(), :sub, :vr, :vat, :tot)'
                )->execute([
                    ':did' => (int) $dossier['id'],
                    ':bid' => $batchId,
                    ':so' => (string) $dossier['so_ho_so'] . '/DT-' . $batchId,
                    ':sub' => $calc['subtotal'],
                    ':vr' => $calc['vat_rate'],
                    ':vat' => $calc['vat_amount'],
                    ':tot' => $calc['total_after_vat'],
                ]);
                $fnId = (int) $db->lastInsertId();
            }

            $db->prepare('DELETE FROM cnhq_fee_notice_items WHERE fee_notice_id = :fid')->execute([':fid' => $fnId]);
            $ins = $db->prepare(
                'INSERT INTO cnhq_fee_notice_items (fee_notice_id, is_active, stt, loaiphi, dongia, soluong, thanhtien, ghichu)
                 VALUES (:fid, :act, :stt, :lp, :dg, :sl, :tt, :gc)'
            );
            foreach ($calc['items'] as $it) {
                $ins->execute([
                    ':fid' => $fnId,
                    ':act' => !empty($it['is_active']) ? 1 : 0,
                    ':stt' => (string) ($it['stt'] ?? ''),
                    ':lp' => (string) ($it['loaiphi'] ?? ''),
                    ':dg' => $it['dongia'] !== null ? (float) $it['dongia'] : null,
                    ':sl' => $it['soluong'] !== null ? (float) $it['soluong'] : null,
                    ':tt' => $it['thanhtien'] !== null ? (float) $it['thanhtien'] : null,
                    ':gc' => $it['ghichu'] !== '' ? (string) $it['ghichu'] : null,
                ]);
            }

            AuditLogService::record($request, sprintf('Tính lại TBP đợt #%d HS %s -> Tổng sau VAT: %s đ', $batchId, $dossier['so_ho_so'], number_format((float) $calc['total_after_vat'], 0, ',', '.')), 'cnhq_fee_notices', $db);
            return $fnId;
        });

        Response::ok([
            'fee_notice_id' => $feeNoticeId,
            'calculation' => $calc,
            'message' => 'Đã tính lại toàn bộ khoản phí Thông báo nộp tiền theo FeeCalculatorService.',
        ]);
    }

    public function updateFeeNotice(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);

        $fnStmt = $pdo->prepare('SELECT * FROM cnhq_fee_notices WHERE batch_id = :bid LIMIT 1');
        $fnStmt->execute([':bid' => $batchId]);
        $existing = $fnStmt->fetch();
        $this->assertCanEditFee($batch, $dossier, $existing ?: null, $request->user ?? []);

        $itemsInput = (array) $request->input('items', []);
        $ghiChuTbp = trim((string) $request->input('ghi_chu_tbp', ''));
        $vatRate = is_numeric($request->input('vat_rate')) ? max(0.0, min(30.0, (float) $request->input('vat_rate'))) : 10.0;

        $totals = Database::transaction(static function (PDO $db) use ($request, $batchId, $dossier, $existing, $itemsInput, $ghiChuTbp, $vatRate): array {
            if ($existing) {
                $fnId = (int) $existing['id'];
            } else {
                $db->prepare(
                    'INSERT INTO cnhq_fee_notices (dossier_id, batch_id, so_thong_bao_nop_tien, is_draft, ngay_tbp, vat_rate)
                     VALUES (:did, :bid, :so, 1, CURDATE(), :vr)'
                )->execute([':did' => (int) $dossier['id'], ':bid' => $batchId, ':so' => (string) $dossier['so_ho_so'] . '/DT', ':vr' => $vatRate]);
                $fnId = (int) $db->lastInsertId();
            }

            $db->prepare('DELETE FROM cnhq_fee_notice_items WHERE fee_notice_id = :fid')->execute([':fid' => $fnId]);
            $ins = $db->prepare(
                'INSERT INTO cnhq_fee_notice_items (fee_notice_id, is_active, stt, loaiphi, dongia, soluong, thanhtien, ghichu)
                 VALUES (:fid, :act, :stt, :lp, :dg, :sl, :tt, :gc)'
            );

            $subtotal = 0.0;
            $idx = 0;
            foreach ($itemsInput as $it) {
                $lp = trim((string) ($it['loaiphi'] ?? ''));
                if ($lp === '') {
                    continue;
                }
                $idx++;
                $active = !isset($it['is_active']) || (bool) $it['is_active'];
                $dg = is_numeric($it['dongia'] ?? null) ? round((float) $it['dongia'], 2) : 0.0;
                $sl = is_numeric($it['soluong'] ?? null) ? round((float) $it['soluong'], 2) : 1.0;
                $tt = round($dg * $sl, 0);
                if ($active) {
                    $subtotal += $tt;
                }
                $ins->execute([
                    ':fid' => $fnId,
                    ':act' => $active ? 1 : 0,
                    ':stt' => trim((string) ($it['stt'] ?? (string) $idx)),
                    ':lp' => $lp,
                    ':dg' => $dg,
                    ':sl' => $sl,
                    ':tt' => $tt,
                    ':gc' => trim((string) ($it['ghichu'] ?? '')) ?: null,
                ]);
            }

            $subtotal = round($subtotal, 0);
            $tienVat = round($subtotal * ($vatRate / 100.0), 0);
            $tongSauVat = $subtotal + $tienVat;

            $db->prepare(
                'UPDATE cnhq_fee_notices
                 SET ghi_chu_tbp = :gc, vat_rate = :vr, tong_truoc_vat = :sub, tien_vat = :vat, tong_sau_vat = :tot
                 WHERE id = :id'
            )->execute([
                ':gc' => $ghiChuTbp !== '' ? $ghiChuTbp : null,
                ':vr' => $vatRate,
                ':sub' => $subtotal,
                ':vat' => $tienVat,
                ':tot' => $tongSauVat,
                ':id' => $fnId,
            ]);

            AuditLogService::record($request, sprintf('Cập nhật TBP đợt #%d HS %s (%d dòng, tổng sau VAT: %s đ)', $batchId, $dossier['so_ho_so'], $idx, number_format($tongSauVat, 0, ',', '.')), 'cnhq_fee_notices', $db);
            return ['tong_truoc_vat' => $subtotal, 'tien_vat' => $tienVat, 'tong_sau_vat' => $tongSauVat];
        });

        Response::ok($totals + ['message' => 'Đã lưu Thông báo nộp tiền thành công.']);
    }

    public function exportFeeNotice(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);

        $fnStmt = $pdo->prepare('SELECT * FROM cnhq_fee_notices WHERE batch_id = :bid LIMIT 1');
        $fnStmt->execute([':bid' => $batchId]);
        $feeNotice = $fnStmt->fetch();
        if (!$feeNotice) {
            Response::error('NOT_FOUND', 'Đợt này chưa có Thông báo phí. Hãy nhấn "Tính lại phí" trước khi xuất.', 404);
        }

        $iStmt = $pdo->prepare('SELECT * FROM cnhq_fee_notice_items WHERE fee_notice_id = :fid ORDER BY id ASC');
        $iStmt->execute([':fid' => (int) $feeNotice['id']]);
        $items = $iStmt->fetchAll();

        $gStmt = $pdo->prepare(
            'SELECT c.so_gcn FROM cnhq_certificates c INNER JOIN cnhq_products p ON p.id = c.product_id WHERE p.batch_id = :bid AND c.so_gcn IS NOT NULL ORDER BY p.stt ASC'
        );
        $gStmt->execute([':bid' => $batchId]);
        $gcnNumbers = $gStmt->fetchAll(PDO::FETCH_COLUMN);

        $settings = FeeCalculatorService::loadBillingSettings($pdo);
        $binary = DocxTemplateService::generateFeeNoticeDocx($dossier, $feeNotice, $items, $settings, array_map('strval', $gcnNumbers));
        $safe = preg_replace('/[^A-Za-z0-9_-]/', '_', (string) ($feeNotice['so_thong_bao_nop_tien'] ?? $dossier['so_ho_so'])) ?: ('TBP_' . $batchId);

        AuditLogService::record($request, "Xuất Thông báo nộp tiền (.docx) {$feeNotice['so_thong_bao_nop_tien']}", 'cnhq_fee_notices', $pdo);
        $this->streamBinary($binary, 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', "TBP_{$safe}.docx");
    }

    // =========================================================================
    // XUẤT GIẤY CHỨNG NHẬN (MẪU CŨ / TT14-2026, PREVIEW, DOCX, ZIP)
    // =========================================================================

    public function exportCertificate(Request $request): void
    {
        $productId = (int) ($request->params['productId'] ?? 0);
        $templateMode = strtolower(trim((string) $request->input('template', 'auto')));
        $format = strtolower(trim((string) $request->input('format', 'docx')));
        if (!in_array($templateMode, ['auto', 'tt14', 'legacy'], true)) {
            $templateMode = 'auto';
        }

        $pdo = Database::pdo();
        $pStmt = $pdo->prepare('SELECT * FROM cnhq_products WHERE id = :pid LIMIT 1');
        $pStmt->execute([':pid' => $productId]);
        $product = $pStmt->fetch();
        if (!$product) {
            Response::error('NOT_FOUND', 'Không tìm thấy sản phẩm.', 404);
        }

        $dossier = $this->findAuthorizedDossier($pdo, (int) $product['dossier_id'], $request->user ?? []);
        $enriched = $this->loadProductsWithRelations($pdo, (int) $dossier['id'], null, $productId);
        if (empty($enriched)) {
            Response::error('NOT_FOUND', 'Không nạp được chi tiết sản phẩm.', 404);
        }
        $prodFull = $enriched[0];
        $settings = FeeCalculatorService::loadBillingSettings($pdo);

        if ($format === 'preview') {
            $ngayCap = (string) ($prodFull['certificate']['ngay_cap_gcn'] ?? '');
            $autoMode = ($ngayCap === '' || $ngayCap >= '2026-07-01') ? 'tt14' : 'legacy';
            Response::ok([
                'dossier' => $dossier,
                'product' => $prodFull,
                'template_resolved' => $templateMode === 'auto' ? $autoMode : $templateMode,
                'signing_leader' => [
                    'name' => $settings['signing_leader_name'],
                    'title_gcn' => $settings['signing_leader_title_gcn'],
                ],
                'qr_url' => (string) ($settings['qr_api_endpoint'] ?? '') . '?gcn=' . rawurlencode((string) ($prodFull['certificate']['so_gcn'] ?? '')),
            ]);
        }

        $binary = DocxTemplateService::generateCertificateDocx($dossier, $prodFull, $settings, $templateMode);
        $soGcn = (string) ($prodFull['certificate']['so_gcn'] ?? ('SP_' . $prodFull['stt']));
        $safe = preg_replace('/[^A-Za-z0-9_-]/', '_', $soGcn . '_' . (string) ($prodFull['ky_hieu'] ?? '')) ?: ('GCN_' . $productId);

        AuditLogService::record($request, "Xuất GCN (.docx, mode={$templateMode}) {$soGcn} HS {$dossier['so_ho_so']}", 'cnhq_certificates', $pdo);
        $this->streamBinary($binary, 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', "GCN_{$safe}.docx");
    }

    public function exportDossierCertificatesZip(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $templateMode = strtolower(trim((string) $request->input('template', 'auto')));
        if (!in_array($templateMode, ['auto', 'tt14', 'legacy'], true)) {
            $templateMode = 'auto';
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $products = $this->loadProductsWithRelations($pdo, $dossierId);
        $gcnProducts = array_values(array_filter($products, static fn (array $p): bool => (bool) $p['cap_gcn']));
        if (empty($gcnProducts)) {
            Response::error('EMPTY_GCN', 'Hồ sơ không có sản phẩm nào cần xuất GCN.', 422);
        }

        $settings = FeeCalculatorService::loadBillingSettings($pdo);
        $zipBinary = DocxTemplateService::generateCertificatesZip($dossier, $gcnProducts, $settings, $templateMode);
        $safe = preg_replace('/[^A-Za-z0-9_-]/', '_', (string) $dossier['so_ho_so']) ?: ('HS_' . $dossierId);

        AuditLogService::record($request, sprintf('Xuất ZIP %d GCN cho HS %s', count($gcnProducts), $dossier['so_ho_so']), 'cnhq_certificates', $pdo);
        $this->streamBinary($zipBinary, 'application/zip', "GCN_BoHoSo_{$safe}.zip");
    }

    // =========================================================================
    // HÓA ĐƠN VAT & XÁC NHẬN NỘP PHÍ (/invoices)
    // =========================================================================

    public function listInvoices(Request $request): void
    {
        $pdo = Database::pdo();
        $scope = PolicyGuard::buildDossierScopeWhere($request->user ?? [], 'd');

        $q = trim((string) $request->input('q', ''));
        $paidFilter = strtolower(trim((string) $request->input('paid', 'unpaid'))); // unpaid | paid | all
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));
        $year = (int) $request->input('year', 0);
        $page = max(1, (int) $request->input('page', 1));
        $perPage = max(10, min(100, (int) $request->input('per_page', 30)));
        $offset = ($page - 1) * $perPage;

        $where = [$scope['sql'], 'fn.is_draft = 0'];
        $params = $scope['params'];

        if ($paidFilter === 'unpaid') {
            $where[] = "(fn.so_hoa_don IS NULL OR TRIM(fn.so_hoa_don) = '')";
        } elseif ($paidFilter === 'paid') {
            $where[] = "fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> ''";
        } elseif ($paidFilter === 'partial') {
            $where[] = "(fn.so_hoa_don IS NOT NULL AND TRIM(fn.so_hoa_don) <> '' AND fn.so_tien_da_thu IS NOT NULL AND fn.so_tien_da_thu < fn.tong_sau_vat)";
        }
        if ($maI !== '' && in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
            $where[] = 'd.ma_i = :ma_i';
            $params[':ma_i'] = $maI;
        }
        if ($year > 2000 && $year < 2100) {
            $where[] = 'YEAR(COALESCE(fn.ngay_tbp, d.ngay_dang_ky)) = :yr';
            $params[':yr'] = $year;
        }
        if ($q !== '') {
            $where[] = '(fn.so_thong_bao_nop_tien LIKE :q1 OR fn.so_hoa_don LIKE :q2 OR d.so_ho_so LIKE :q3 OR d.don_vi_de_nghi_cnhq_vn LIKE :q4 OR d.ten_don_vi_bao_phi LIKE :q5 OR d.ma_so_dn_bao_phi LIKE :q6)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
            $params[':q3'] = $like;
            $params[':q4'] = $like;
            $params[':q5'] = $like;
            $params[':q6'] = $like;
        }

        $whereSql = implode(' AND ', $where);
        $cntStmt = $pdo->prepare(
            "SELECT COUNT(*) FROM cnhq_fee_notices fn INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id WHERE {$whereSql}"
        );
        $cntStmt->execute($params);
        $total = (int) $cntStmt->fetchColumn();

        $sql = "SELECT
                    fn.id, fn.dossier_id, fn.batch_id, fn.so_thong_bao_nop_tien, fn.ngay_tbp,
                    fn.tong_truoc_vat, fn.vat_rate, fn.tien_vat, fn.tong_sau_vat,
                    fn.so_hoa_don, fn.ngay_hoa_don, fn.thanhtoan, fn.paid_at, fn.so_tien_da_thu, fn.ghi_chu_tbp,
                    d.so_ho_so, d.ma_i, d.don_vi_de_nghi_cnhq_vn, d.ten_don_vi_bao_phi,
                    d.ma_so_dn_bao_phi, d.ma_so_dn, d.email_dvbp,
                    d.hinhthuc_combo, d.combo_hd, d.combo_dg, d.combo_so_hoa_don, d.combo_ngay_thu,
                    b.batch_code, b.trang_thai AS batch_status
                FROM cnhq_fee_notices fn
                INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
                LEFT JOIN cnhq_approval_batches b ON b.id = fn.batch_id
                WHERE {$whereSql}
                ORDER BY COALESCE(fn.ngay_tbp, fn.created_at) DESC, fn.id DESC
                LIMIT :lim OFFSET :off";

        $stmt = $pdo->prepare($sql);
        foreach ($params as $k => $v) {
            $stmt->bindValue($k, $v);
        }
        $stmt->bindValue(':lim', $perPage, PDO::PARAM_INT);
        $stmt->bindValue(':off', $offset, PDO::PARAM_INT);
        $stmt->execute();

        $rows = $stmt->fetchAll();
        foreach ($rows as &$r) {
            $r['id'] = (int) $r['id'];
            $r['dossier_id'] = (int) $r['dossier_id'];
            $r['batch_id'] = $r['batch_id'] !== null ? (int) $r['batch_id'] : null;
            $r['tong_truoc_vat'] = (float) $r['tong_truoc_vat'];
            $r['vat_rate'] = (float) $r['vat_rate'];
            $r['tien_vat'] = (float) $r['tien_vat'];
            $r['tong_sau_vat'] = (float) $r['tong_sau_vat'];
            $r['so_tien_da_thu'] = $r['so_tien_da_thu'] !== null ? (float) $r['so_tien_da_thu'] : null;
            $r['combo_dg'] = $r['combo_dg'] !== null ? (float) $r['combo_dg'] : null;
        }
        unset($r);

        Response::ok([
            'items' => $rows,
        ], [
            'page' => $page,
            'per_page' => $perPage,
            'total' => $total,
        ]);
    }

    public function confirmPaid(Request $request): void
    {
        $rawEntries = $request->input('entries', null);
        $entriesById = [];

        if (is_array($rawEntries) && !empty($rawEntries)) {
            foreach ($rawEntries as $e) {
                if (!is_array($e)) {
                    continue;
                }
                $fid = (int) ($e['id'] ?? $e['fee_notice_id'] ?? 0);
                $soHd = trim((string) ($e['so_hoa_don'] ?? ''));
                $ngayHd = trim((string) ($e['ngay_hoa_don'] ?? date('Y-m-d')));
                $httt = trim((string) ($e['thanhtoan'] ?? 'Chuyển khoản')) ?: 'Chuyển khoản';
                $rawTien = $e['so_tien_da_thu'] ?? null;
                $soTienDaThu = null;
                if ($rawTien !== null && $rawTien !== '') {
                    if (!is_numeric($rawTien) || (float) $rawTien < 0) {
                        Response::error('VALIDATION_ERROR', 'Số tiền đã thu phải là số không âm.', 422);
                    }
                    $soTienDaThu = round((float) $rawTien, 2);
                }
                if ($fid <= 0 || $soHd === '') {
                    Response::error('VALIDATION_ERROR', 'Mỗi dòng được lưu bắt buộc phải có đầy đủ Số hóa đơn VAT.', 422);
                }
                if (!$this->isValidDate($ngayHd)) {
                    Response::error('VALIDATION_ERROR', "Ngày hóa đơn '{$ngayHd}' phải đúng định dạng YYYY-MM-DD.", 422);
                }
                $entriesById[$fid] = [
                    'id' => $fid,
                    'so_hoa_don' => $soHd,
                    'ngay_hoa_don' => $ngayHd,
                    'thanhtoan' => $httt,
                    'so_tien_da_thu' => $soTienDaThu,
                ];
            }
        } else {
            $ids = array_values(array_unique(array_filter(array_map('intval', (array) $request->input('fee_notice_ids', [])))));
            $soHoaDon = trim((string) $request->input('so_hoa_don', ''));
            $ngayHoaDon = trim((string) $request->input('ngay_hoa_don', date('Y-m-d')));
            $thanhtoan = trim((string) $request->input('thanhtoan', 'Chuyển khoản')) ?: 'Chuyển khoản';

            if (empty($ids) || $soHoaDon === '') {
                Response::error('VALIDATION_ERROR', 'Vui lòng nhập Số hóa đơn VAT cho ít nhất 1 Thông báo phí.', 422);
            }
            if (!$this->isValidDate($ngayHoaDon)) {
                Response::error('VALIDATION_ERROR', 'Ngày hóa đơn phải đúng định dạng YYYY-MM-DD.', 422);
            }
            $rawTien = $request->input('so_tien_da_thu', null);
            $soTienDaThu = null;
            if ($rawTien !== null && $rawTien !== '') {
                if (!is_numeric($rawTien) || (float) $rawTien < 0) {
                    Response::error('VALIDATION_ERROR', 'Số tiền đã thu phải là số không âm.', 422);
                }
                $soTienDaThu = round((float) $rawTien, 2);
            }
            foreach ($ids as $fid) {
                $entriesById[$fid] = [
                    'id' => $fid,
                    'so_hoa_don' => $soHoaDon,
                    'ngay_hoa_don' => $ngayHoaDon,
                    'thanhtoan' => $thanhtoan,
                    'so_tien_da_thu' => $soTienDaThu,
                ];
            }
        }

        if (empty($entriesById)) {
            Response::error('VALIDATION_ERROR', 'Không có dòng hóa đơn hợp lệ nào để lưu.', 422);
        }

        $ids = array_keys($entriesById);
        $pdo = Database::pdo();
        $user = $request->user ?? [];
        $actorId = (int) ($user['id'] ?? 0);
        $actorName = (string) ($user['hoten'] ?? '');

        $updated = Database::transaction(function (PDO $db) use ($request, $ids, $entriesById, $user, $actorId, $actorName): int {
            $in = implode(',', array_fill(0, count($ids), '?'));
            $stmt = $db->prepare(
                "SELECT fn.*, d.ma_i, d.so_ho_so, d.nguoi_xu_ly_id, d.nguoi_tham_dinh_id, d.nguoi_tiep_nhan_id,
                        b.trang_thai AS batch_trang_thai
                 FROM cnhq_fee_notices fn
                 INNER JOIN cnhq_dossiers d ON d.id = fn.dossier_id
                 LEFT JOIN cnhq_approval_batches b ON b.id = fn.batch_id
                 WHERE fn.id IN ({$in}) FOR UPDATE"
            );
            $stmt->execute($ids);
            $rows = $stmt->fetchAll();

            if (count($rows) !== count($ids)) {
                Response::error('NOT_FOUND', 'Một số Thông báo phí không tồn tại.', 404);
            }

            $allowedPaidStatuses = ['Chờ nộp phí', 'Cấp GCN, cấp TBP', 'Không cấp GCN, cấp TBP', 'Đã phê duyệt', 'Đã nộp phí', 'Đã trả GCN'];
            foreach ($rows as $r) {
                if (!PolicyGuard::canAccessDossier($user, $r)) {
                    Response::error('FORBIDDEN', "Bạn không có quyền xác nhận nộp phí cho hồ sơ {$r['so_ho_so']}.", 403);
                }
                if ((int) ($r['is_draft'] ?? 1) === 1) {
                    Response::error('DRAFT_TBP_NOT_PAYABLE', "Thông báo phí của hồ sơ {$r['so_ho_so']} vẫn là bản dự thảo, chưa được cấp số chính thức.", 409);
                }
                $bSt = (string) ($r['batch_trang_thai'] ?? '');
                if ($bSt !== '' && !in_array($bSt, $allowedPaidStatuses, true)) {
                    Response::error('INVALID_STATE_TRANSITION', "Không thể xác nhận nộp phí cho hồ sơ {$r['so_ho_so']} khi đợt đang ở trạng thái \"{$bSt}\".", 409);
                }
            }

            $updFn = $db->prepare(
                'UPDATE cnhq_fee_notices
                 SET so_hoa_don = :hd,
                     ngay_hoa_don = :nhd,
                     thanhtoan = :tt,
                     so_tien_da_thu = :tien,
                     paid_at = COALESCE(paid_at, NOW())
                 WHERE id = :id'
            );
            $updBatch = $db->prepare(
                "UPDATE cnhq_approval_batches SET trang_thai = 'Đã nộp phí', last_edit_by_id = :uid, last_edit = :uname
                 WHERE id = :bid AND trang_thai IN ('Cấp GCN, cấp TBP', 'Không cấp GCN, cấp TBP', 'Đã phê duyệt', 'Chờ nộp phí')"
            );
            $updProd = $db->prepare(
                "UPDATE cnhq_products SET trang_thai = 'Đã nộp phí', last_edit_by_id = :uid, last_edit = :uname
                 WHERE batch_id = :bid AND trang_thai IN ('Cấp GCN, cấp TBP', 'Không cấp GCN, cấp TBP', 'Đã phê duyệt', 'Chờ nộp phí')"
            );
            $insHist = $db->prepare(
                "INSERT INTO cnhq_status_history (dossier_id, batch_id, from_status, to_status, action, actor_id, actor_name, reason)
                 VALUES (:did, :bid, :from_st, 'Đã nộp phí', 'CONFIRM_PAID', :uid, :uname, :reason)"
            );

            $summaryParts = [];
            foreach ($rows as $r) {
                $fid = (int) $r['id'];
                $entry = $entriesById[$fid];
                $updFn->execute([
                    ':hd' => $entry['so_hoa_don'],
                    ':nhd' => $entry['ngay_hoa_don'],
                    ':tt' => $entry['thanhtoan'],
                    ':tien' => $entry['so_tien_da_thu'],
                    ':id' => $fid,
                ]);
                if (!empty($r['batch_id'])) {
                    $bid = (int) $r['batch_id'];
                    $updBatch->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $bid]);
                    $updProd->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $bid]);
                }
                $paidText = '';
                if ($entry['so_tien_da_thu'] !== null) {
                    $paidAmt = (float) $entry['so_tien_da_thu'];
                    $diff = round((float) $r['tong_sau_vat'] - $paidAmt, 0);
                    $statusCompare = $diff > 0
                        ? 'Còn thiếu ' . number_format($diff, 0, ',', '.') . ' đ'
                        : ($diff < 0 ? 'Dư ' . number_format(abs($diff), 0, ',', '.') . ' đ' : 'Thu đủ');
                    $paidText = ' — Đã thu: ' . number_format($paidAmt, 0, ',', '.') . ' đ (' . $statusCompare . ')';
                }
                $insHist->execute([
                    ':did' => (int) $r['dossier_id'],
                    ':bid' => !empty($r['batch_id']) ? (int) $r['batch_id'] : null,
                    ':from_st' => (string) ($r['batch_trang_thai'] ?: 'Chờ nộp phí'),
                    ':uid' => $actorId > 0 ? $actorId : null,
                    ':uname' => $actorName,
                    ':reason' => "Xác nhận nộp phí — HĐ {$entry['so_hoa_don']} ngày {$entry['ngay_hoa_don']} ({$entry['thanhtoan']}){$paidText}",
                ]);
                NotificationService::notifyUsers(
                    $db,
                    [$r['nguoi_xu_ly_id'] ?? null, $r['nguoi_tiep_nhan_id'] ?? null],
                    'CONFIRM_PAID',
                    "Đã xác nhận nộp phí: {$r['so_ho_so']}",
                    "{$actorName} đã cập nhật HĐ {$entry['so_hoa_don']} ({$entry['ngay_hoa_don']}) cho TBP {$r['so_thong_bao_nop_tien']}{$paidText}.",
                    (int) $r['dossier_id'],
                    (string) $r['so_ho_so'],
                    '/dossiers/' . (int) $r['dossier_id'],
                    'dossier',
                    $actorId,
                    $actorName
                );
                $summaryParts[] = ($r['so_thong_bao_nop_tien'] ?: $r['so_ho_so']) . ' (HĐ ' . $entry['so_hoa_don'] . $paidText . ')';
            }

            AuditLogService::record($request, sprintf('Cập nhật hóa đơn & xác nhận nộp phí %d TBP: %s', count($rows), implode(', ', array_slice($summaryParts, 0, 10))), 'cnhq_fee_notices', $db);
            return count($rows);
        });

        Response::ok(['updated' => $updated, 'message' => "Đã lưu hóa đơn & xác nhận nộp phí thành công cho {$updated} Thông báo phí."]);
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    /**
     * @param array<string, mixed> $user
     * @return array<string, mixed>
     */
    private function findAuthorizedDossier(PDO $pdo, int $dossierId, array $user): array
    {
        if ($dossierId <= 0) {
            Response::error('INVALID_ID', 'ID hồ sơ không hợp lệ.', 422);
        }
        $stmt = $pdo->prepare('SELECT * FROM cnhq_dossiers WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $dossierId]);
        $dossier = $stmt->fetch();
        if (!$dossier) {
            Response::error('NOT_FOUND', 'Không tìm thấy hồ sơ.', 404);
        }
        if (!PolicyGuard::canAccessDossier($user, $dossier)) {
            Response::error('FORBIDDEN', 'Bạn không có quyền truy cập hồ sơ này.', 403);
        }
        return $dossier;
    }

    /**
     * @param array<string, mixed> $user
     * @return array{0: array<string, mixed>, 1: array<string, mixed>}
     */
    private function findAuthorizedBatch(PDO $pdo, int $batchId, array $user): array
    {
        if ($batchId <= 0) {
            Response::error('INVALID_ID', 'ID đợt phê duyệt không hợp lệ.', 422);
        }
        $stmt = $pdo->prepare('SELECT * FROM cnhq_approval_batches WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $batchId]);
        $batch = $stmt->fetch();
        if (!$batch) {
            Response::error('NOT_FOUND', 'Không tìm thấy đợt phê duyệt.', 404);
        }
        $dossier = $this->findAuthorizedDossier($pdo, (int) $batch['dossier_id'], $user);
        return [$batch, $dossier];
    }

    /** @return array<int, array<string, mixed>> */
    private function loadProductsWithRelations(PDO $pdo, int $dossierId, ?int $batchId = null, ?int $onlyProductId = null): array
    {
        $where = ['dossier_id = :did'];
        $params = [':did' => $dossierId];
        if ($batchId !== null) {
            $where[] = 'batch_id = :bid';
            $params[':bid'] = $batchId;
        }
        if ($onlyProductId !== null) {
            $where[] = 'id = :pid';
            $params[':pid'] = $onlyProductId;
        }

        $stmt = $pdo->prepare('SELECT * FROM cnhq_products WHERE ' . implode(' AND ', $where) . ' ORDER BY stt ASC, id ASC');
        $stmt->execute($params);
        $products = $stmt->fetchAll();
        if (empty($products)) {
            return [];
        }

        // Lấy mã dấu hợp quy CODE (maquanly) từ tbldn1 theo dn1_id hoặc khớp tên DN / MST
        // Khớp frmExportGcn.vb dòng 31-32: chỉ in dấu hợp quy khi maquanly <> '' VÀ (ngayindau IS NULL OR ngayindau <= CURDATE())
        $codeStmt = $pdo->prepare(
            "SELECT dn.maquanly, dn.ngayindau
             FROM cnhq_dossiers d
             INNER JOIN tbldn1 dn ON (
                 (d.dn1_id IS NOT NULL AND dn.id = d.dn1_id)
                 OR (d.dn1_id IS NULL AND d.don_vi_de_nghi_cnhq_vn IS NOT NULL AND TRIM(dn.don_vi_de_nghi_cnhq_vn) = TRIM(d.don_vi_de_nghi_cnhq_vn))
                 OR (d.dn1_id IS NULL AND d.ma_so_dn IS NOT NULL AND d.ma_so_dn <> '' AND TRIM(dn.ma_so_dn) = TRIM(d.ma_so_dn))
             )
             WHERE d.id = :did
               AND dn.maquanly IS NOT NULL
               AND LENGTH(TRIM(dn.maquanly)) > 0
               AND (dn.ngayindau IS NULL OR dn.ngayindau <= CURDATE())
             ORDER BY (dn.id = d.dn1_id) DESC, dn.id ASC
             LIMIT 1"
        );
        $codeStmt->execute([':did' => $dossierId]);
        $crRow = $codeStmt->fetch();
        $crCode = $crRow ? trim((string) ($crRow['maquanly'] ?? '')) : '';

        $pids = array_map(static fn (array $r): int => (int) $r['id'], $products);
        $in = implode(',', array_fill(0, count($pids), '?'));

        $qMap = [];
        $sQ = $pdo->prepare("SELECT * FROM cnhq_product_qcvns WHERE product_id IN ({$in}) ORDER BY sort_order ASC");
        $sQ->execute($pids);
        foreach ($sQ->fetchAll() as $r) {
            $qMap[(int) $r['product_id']][] = $r;
        }

        $fMap = [];
        $sF = $pdo->prepare("SELECT * FROM cnhq_product_factories WHERE product_id IN ({$in}) ORDER BY sort_order ASC");
        $sF->execute($pids);
        foreach ($sF->fetchAll() as $r) {
            $fMap[(int) $r['product_id']][] = $r;
        }

        $tMap = [];
        $sT = $pdo->prepare("SELECT * FROM cnhq_product_test_reports WHERE product_id IN ({$in}) ORDER BY sort_order ASC");
        $sT->execute($pids);
        foreach ($sT->fetchAll() as $r) {
            $tMap[(int) $r['product_id']][] = $r;
        }

        $lMap = [];
        $sL = $pdo->prepare("SELECT * FROM cnhq_product_pt7_lots WHERE product_id IN ({$in})");
        $sL->execute($pids);
        $lotRows = $sL->fetchAll();
        $lotIds = array_map(static fn (array $r): int => (int) $r['id'], $lotRows);
        $lotDocsMap = [];
        if (!empty($lotIds)) {
            $inLots = implode(',', array_fill(0, count($lotIds), '?'));
            $sLd = $pdo->prepare("SELECT * FROM cnhq_product_pt7_docs WHERE pt7_lot_id IN ({$inLots}) ORDER BY sort_order ASC, id ASC");
            $sLd->execute($lotIds);
            foreach ($sLd->fetchAll() as $dr) {
                $lotDocsMap[(int) $dr['pt7_lot_id']][] = $dr;
            }
        }
        foreach ($lotRows as $r) {
            $r['docs'] = $lotDocsMap[(int) $r['id']] ?? [];
            $lMap[(int) $r['product_id']] = $r;
        }

        $cMap = [];
        $sC = $pdo->prepare("SELECT * FROM cnhq_certificates WHERE product_id IN ({$in})");
        $sC->execute($pids);
        foreach ($sC->fetchAll() as $r) {
            $cMap[(int) $r['product_id']] = $r;
        }

        foreach ($products as &$p) {
            $pid = (int) $p['id'];
            $p['id'] = $pid;
            $p['cap_gcn'] = (bool) $p['cap_gcn'];
            $p['cap_tbp'] = (bool) $p['cap_tbp'];
            $p['qcvns'] = $qMap[$pid] ?? [];
            $p['factories'] = $fMap[$pid] ?? [];
            $p['test_reports'] = $tMap[$pid] ?? [];
            $p['pt7_lot'] = $lMap[$pid] ?? null;
            $p['certificate'] = $cMap[$pid] ?? null;
            $p['maquanly_code'] = $crCode;
        }
        unset($p);

        return $products;
    }

    private function streamBinary(string $binary, string $mime, string $filename): void
    {
        http_response_code(200);
        header('Content-Type: ' . $mime);
        header('Content-Disposition: attachment; filename="' . $filename . '"');
        header('Content-Length: ' . strlen($binary));
        echo $binary;
        exit;
    }

    /**
     * Đánh giá quyền tính / sửa Thông báo phí (khớp quy định VB.NET frmBaoPhi.vb):
     * - Chỉ cho phép tài khoản có quyenxl = 1 (và là NXL được phân công của hồ sơ) HOẶC SUPER_ADMIN.
     * - Thông báo phí phải đang ở bản Dự thảo (is_draft = 1).
     * - Trạng thái đợt phải là "Đang xử lý" hoặc bị trả về ("Thẩm định chưa/không nhất trí", "Không phê duyệt", "Không nhất trí").
     *
     * @param array<string, mixed> $batch
     * @param array<string, mixed> $dossier
     * @param array<string, mixed>|null $existingFeeNotice
     * @param array<string, mixed> $user
     * @return array{allowed: bool, reason: string}
     */
    private function evaluateFeeEditAccess(array $batch, array $dossier, ?array $existingFeeNotice, array $user): array
    {
        $isAdmin = in_array('SUPER_ADMIN', (array) ($user['roles'] ?? []), true);
        if ($existingFeeNotice && (int) ($existingFeeNotice['is_draft'] ?? 1) === 0 && !$isAdmin) {
            return [
                'allowed' => false,
                'reason' => 'Thông báo phí đã ban hành chính thức, không được chỉnh sửa.',
            ];
        }
        if ($isAdmin) {
            return ['allowed' => true, 'reason' => ''];
        }

        $hasQuyenXl = !empty($user['quyenxl']);
        if (!$hasQuyenXl) {
            return [
                'allowed' => false,
                'reason' => 'Chỉ cán bộ có quyền xử lý (quyenxl = 1) mới được tính / sửa Thông báo phí.',
            ];
        }

        $uid = (int) ($user['id'] ?? 0);
        $hoten = mb_strtolower(trim((string) ($user['hoten'] ?? '')), 'UTF-8');
        $nxlId = (int) ($dossier['nguoi_xu_ly_id'] ?? 0);
        $nxlName = mb_strtolower(trim((string) ($dossier['nguoi_xu_ly'] ?? '')), 'UTF-8');
        $isAssignedNxl = ($nxlId > 0 && $nxlId === $uid) || ($nxlName !== '' && $hoten !== '' && $nxlName === $hoten);
        if (!$isAssignedNxl) {
            return [
                'allowed' => false,
                'reason' => 'Chỉ Người xử lý (NXL) được phân công hồ sơ này mới được tính / sửa Thông báo phí.',
            ];
        }

        $batchStatus = trim((string) ($batch['trang_thai'] ?? ''));
        $allowedStatuses = ['Đang xử lý', 'Thẩm định chưa nhất trí', 'Thẩm định không nhất trí', 'Không phê duyệt', 'Không nhất trí'];
        if (!in_array($batchStatus, $allowedStatuses, true)) {
            return [
                'allowed' => false,
                'reason' => "Chỉ được tính / sửa Thông báo phí khi đợt ở trạng thái \"Đang xử lý\" hoặc bị trả về (hiện tại: \"{$batchStatus}\").",
            ];
        }

        return ['allowed' => true, 'reason' => ''];
    }

    /**
     * @param array<string, mixed> $batch
     * @param array<string, mixed> $dossier
     * @param array<string, mixed>|null $existingFeeNotice
     * @param array<string, mixed> $user
     */
    private function assertCanEditFee(array $batch, array $dossier, ?array $existingFeeNotice, array $user): void
    {
        $check = $this->evaluateFeeEditAccess($batch, $dossier, $existingFeeNotice, $user);
        if (!$check['allowed']) {
            Response::error('FEE_EDIT_LOCKED', $check['reason'], 403);
        }
    }

    private function isValidDate(string $val): bool
    {
        $dt = \DateTimeImmutable::createFromFormat('!Y-m-d', $val);
        return $dt instanceof \DateTimeImmutable && $dt->format('Y-m-d') === $val;
    }
}
