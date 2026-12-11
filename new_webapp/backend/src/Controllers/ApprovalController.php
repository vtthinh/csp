<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Database;
use App\Core\Request;
use App\Core\Response;
use App\Policies\PolicyGuard;
use App\Services\AuditLogService;
use App\Services\CertificateCodeService;
use App\Services\CommentLogService;
use App\Services\CounterService;
use App\Services\DeadlineService;
use App\Services\FeeCalculatorService;
use App\Services\NotificationService;
use App\Services\RequiredFieldValidator;
use PDO;

/**
 * Máy trạng thái Phê duyệt Đợt sản phẩm & Cấp số GCN/TBP nguyên tử (Giai đoạn 3):
 * - NXL gom SP chuyển TĐNB (tạo batch + TBP dự thảo /DT)
 * - Mở đợt (is_read=1 & auto Chờ ... -> Đang ...)
 * - NTĐ thẩm định nội bộ (Nhất trí / Chưa nhất trí)
 * - NXL chuyển PDNB / Thu hồi gửi PDNB
 * - LĐĐV phê duyệt nội bộ (Chuyển TĐTT / Không phê duyệt) / Thu hồi TĐTT
 * - Hàng đợi TĐTT (/approvals/tdtt-queue) & Duyệt cấp số GCN + TBP nguyên tử (CounterService FOR UPDATE)
 * - Thu hồi phê duyệt đã cấp số (chỉ khi chưa có số GCN/TBP lớn hơn; trả về số tạm/dự thảo & lùi bộ đếm)
 * - Chuyển Chờ nộp phí & Xác nhận Đã trả GCN (kiểm tra đã nộp phí + serial phôi)
 */
final class ApprovalController
{
    /**
     * Xem trước bảng tính phí (read-only, CHƯA đổi trạng thái / CHƯA ghi DB) trước khi NXL tick xác nhận chuyển TĐNB.
     */
    public function previewSubmitFee(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $productIds = array_values(array_unique(array_filter(array_map('intval', (array) $request->input('product_ids', [])))));
        $targetBatchId = (int) $request->input('target_batch_id', 0);

        if ($dossierId <= 0 || empty($productIds)) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn ít nhất 1 sản phẩm để tính phí và chuyển TĐNB.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);

        $allIds = $productIds;
        if ($targetBatchId > 0) {
            $exStmt = $pdo->prepare('SELECT id FROM cnhq_products WHERE dossier_id = :did AND batch_id = :bid');
            $exStmt->execute([':did' => $dossierId, ':bid' => $targetBatchId]);
            $allIds = array_values(array_unique(array_merge($allIds, array_map('intval', $exStmt->fetchAll(PDO::FETCH_COLUMN)))));
        }

        $in = implode(',', array_fill(0, count($allIds), '?'));
        $pStmt = $pdo->prepare("SELECT * FROM cnhq_products WHERE dossier_id = ? AND id IN ({$in}) ORDER BY stt ASC, id ASC");
        $pStmt->execute(array_merge([$dossierId], $allIds));
        $products = $pStmt->fetchAll();

        $allowedFrom = ['Chờ xử lý', 'Đang xử lý', 'Thẩm định chưa nhất trí', 'Không phê duyệt', 'Không nhất trí'];
        foreach ($products as $p) {
            if (in_array((int) $p['id'], $productIds, true)) {
                PolicyGuard::assertWorkflowTransition((string) $p['trang_thai'], $allowedFrom, 'Chuyển Thẩm định nội bộ');
                if (trim((string) ($p['quy_chuan_ky_thuat'] ?? '')) === '') {
                    Response::error('MISSING_QCVN', "Sản phẩm '{$p['ky_hieu']}' chưa có Quy chuẩn kỹ thuật (QCVN).", 422);
                }
                if (!CertificateCodeService::validateHsCode((string) ($p['ma_hs'] ?? ''))) {
                    Response::error('INVALID_HS_CODE', "Sản phẩm '{$p['ky_hieu']}' có Mã HS chưa đúng định dạng XXXX.XX.XX.", 422);
                }
            }
        }

        $selectedOnly = array_values(array_filter($products, static fn (array $p): bool => in_array((int) $p['id'], $productIds, true)));
        RequiredFieldValidator::validateForTdnb($pdo, $dossier, $selectedOnly);

        $productsWithRel = $this->hydrateProductsForFee($pdo, $products, true);
        try {
            $calc = FeeCalculatorService::calculate($pdo, $dossier, $productsWithRel);
        } catch (\DomainException $e) {
            Response::error('MISSING_ENTERPRISE_QUYMO', $e->getMessage(), 422);
        }

        Response::ok([
            'dossier' => [
                'id' => (int) $dossier['id'],
                'so_ho_so' => $dossier['so_ho_so'],
                'don_vi_de_nghi_cnhq_vn' => $dossier['don_vi_de_nghi_cnhq_vn'],
                'hinhthuc_combo' => $dossier['hinhthuc_combo'],
            ],
            'product_count' => count($products),
            'calculation' => $calc,
        ]);
    }

    public function submitTdnb(Request $request): void
    {
        $dossierId = (int) ($request->params['id'] ?? 0);
        $productIds = array_values(array_unique(array_filter(array_map('intval', (array) $request->input('product_ids', [])))));
        $note = trim((string) $request->input('reason', ''));
        $targetBatchId = (int) $request->input('target_batch_id', 0);
        $hasExplicitCapTbp = array_key_exists('cap_tbp', $request->body);
        $explicitCapTbp = $hasExplicitCapTbp ? (bool) $request->input('cap_tbp') : null;

        if ($dossierId <= 0 || empty($productIds)) {
            Response::error('VALIDATION_ERROR', 'Vui lòng chọn ít nhất 1 sản phẩm để chuyển Thẩm định nội bộ.', 422);
        }

        $pdo = Database::pdo();
        $dossier = $this->findAuthorizedDossier($pdo, $dossierId, $request->user ?? []);
        $this->assertAssignedNxlOrAdmin($dossier, $request->user ?? [], 'Chuyển Thẩm định nội bộ');

        $in = implode(',', array_fill(0, count($productIds), '?'));
        $pStmt = $pdo->prepare("SELECT * FROM cnhq_products WHERE dossier_id = ? AND id IN ({$in}) ORDER BY stt ASC");
        $pStmt->execute(array_merge([$dossierId], $productIds));
        $products = $pStmt->fetchAll();

        if (count($products) !== count($productIds)) {
            Response::error('INVALID_PRODUCTS', 'Một số sản phẩm không thuộc hồ sơ này.', 422);
        }

        $allowedFrom = ['Chờ xử lý', 'Đang xử lý', 'Thẩm định chưa nhất trí', 'Không phê duyệt', 'Không nhất trí'];
        $existingBatchIds = [];
        $needTbp = false;
        foreach ($products as $p) {
            PolicyGuard::assertWorkflowTransition((string) $p['trang_thai'], $allowedFrom, 'Chuyển Thẩm định nội bộ');
            if (trim((string) ($p['quy_chuan_ky_thuat'] ?? '')) === '') {
                Response::error('MISSING_QCVN', "Sản phẩm '{$p['ky_hieu']}' chưa có Quy chuẩn kỹ thuật (QCVN).", 422);
            }
            if (!CertificateCodeService::validateHsCode((string) ($p['ma_hs'] ?? ''))) {
                Response::error('INVALID_HS_CODE', "Sản phẩm '{$p['ky_hieu']}' có Mã HS chưa đúng định dạng XXXX.XX.XX.", 422);
            }
            if (!empty($p['batch_id'])) {
                $existingBatchIds[(int) $p['batch_id']] = true;
            }
            if ((int) $p['cap_tbp'] === 1) {
                $needTbp = true;
            }
        }
        RequiredFieldValidator::validateForTdnb($pdo, $dossier, $products);

        if ($hasExplicitCapTbp) {
            $needTbp = (bool) $explicitCapTbp;
        }
        $isFullComboPre = trim((string) ($dossier['hinhthuc_combo'] ?? 'Không Combo')) === 'Combo toàn phần';
        $feeConfirmed = filter_var($request->input('fee_confirmed', false), FILTER_VALIDATE_BOOLEAN);
        $customFeeItems = $request->input('fee_items');
        $customVatRate = $request->input('vat_rate');
        if ($needTbp && !$isFullComboPre && !$feeConfirmed) {
            Response::error(
                'FEE_CONFIRMATION_REQUIRED',
                'Vui lòng kiểm tra bảng tính phí và tick xác nhận đã kiểm tra phí trước khi chuyển Thẩm định nội bộ.',
                422
            );
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        $result = Database::transaction(function (PDO $db) use ($request, $dossierId, $dossier, $productIds, $existingBatchIds, $targetBatchId, $needTbp, $hasExplicitCapTbp, $customFeeItems, $customVatRate, $note, $actorId, $actorName): array {
            $mergeableStatuses = ['Đang xử lý', 'Chờ thẩm định', 'Đang thẩm định', 'Thẩm định nhất trí', 'Thẩm định chưa nhất trí', 'Không phê duyệt', 'Không nhất trí'];
            $batchId = null;
            $batchCode = '';
            $isMergedIntoExisting = false;

            // Ưu tiên 1: NXL chủ động chọn gộp vào 1 đợt phê duyệt đang mở (trước khi chuyển PDNB) để dùng chung idpheduyet & số TBP
            if ($targetBatchId > 0) {
                $bStmt = $db->prepare('SELECT id, dossier_id, batch_code, trang_thai FROM cnhq_approval_batches WHERE id = :bid FOR UPDATE');
                $bStmt->execute([':bid' => $targetBatchId]);
                $tb = $bStmt->fetch();
                if (!$tb || (int) $tb['dossier_id'] !== $dossierId) {
                    Response::error('INVALID_TARGET_BATCH', 'Đợt phê duyệt được chọn không tồn tại hoặc không thuộc hồ sơ này.', 422);
                }
                if (!in_array((string) $tb['trang_thai'], $mergeableStatuses, true)) {
                    Response::error('BATCH_LOCKED_FOR_MERGE', "Đợt {$tb['batch_code']} đang ở trạng thái \"{$tb['trang_thai']}\" (đã chuyển PDNB/TĐTT hoặc đã phê duyệt), không thể gộp thêm sản phẩm.", 409);
                }
                $chkOfficial = $db->prepare('SELECT id FROM cnhq_fee_notices WHERE batch_id = :bid AND is_draft = 0 LIMIT 1');
                $chkOfficial->execute([':bid' => $targetBatchId]);
                if ($chkOfficial->fetchColumn()) {
                    Response::error('BATCH_HAS_OFFICIAL_TBP', "Đợt {$tb['batch_code']} đã có số TBP chính thức, không thể gộp thêm sản phẩm.", 409);
                }

                $batchId = (int) $tb['id'];
                $batchCode = (string) $tb['batch_code'];
                $isMergedIntoExisting = true;
                $db->prepare(
                    "UPDATE cnhq_approval_batches
                     SET trang_thai = 'Chờ thẩm định',
                         ngay_de_nghi_cap_gcn = CURDATE(),
                         so_lan_chuyen_tdnb = so_lan_chuyen_tdnb + 1,
                         is_read = 0,
                         last_edit_by_id = :uid,
                         last_edit = :uname
                     WHERE id = :bid"
                )->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            }

            // Ưu tiên 2: Tái sử dụng batch cũ nếu tất cả SP cùng thuộc 1 batch chưa cấp số chính thức; ngược lại tạo batch mới
            if ($batchId === null && count($existingBatchIds) === 1) {
                $candId = array_key_first($existingBatchIds);
                $bStmt = $db->prepare('SELECT id, batch_code, trang_thai FROM cnhq_approval_batches WHERE id = :bid FOR UPDATE');
                $bStmt->execute([':bid' => $candId]);
                $b = $bStmt->fetch();
                if ($b && in_array((string) $b['trang_thai'], ['Đang xử lý', 'Thẩm định chưa nhất trí', 'Không phê duyệt', 'Không nhất trí'], true)) {
                    $batchId = (int) $b['id'];
                    $batchCode = (string) $b['batch_code'];
                    $db->prepare(
                        "UPDATE cnhq_approval_batches
                         SET trang_thai = 'Chờ thẩm định',
                             ngay_de_nghi_cap_gcn = CURDATE(),
                             so_lan_chuyen_tdnb = so_lan_chuyen_tdnb + 1,
                             is_read = 0,
                             last_edit_by_id = :uid,
                             last_edit = :uname
                         WHERE id = :bid"
                    )->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
                }
            }

            if ($batchId === null) {
                $batchCode = sprintf('B%d_%s_%s', $dossierId, date('YmdHis'), substr(bin2hex(random_bytes(2)), 0, 4));
                $db->prepare(
                    "INSERT INTO cnhq_approval_batches (
                        dossier_id, batch_code, trang_thai, ngay_de_nghi_cap_gcn,
                        so_lan_chuyen_tdnb, is_read, last_edit_by_id, last_edit
                     ) VALUES (:did, :code, 'Chờ thẩm định', CURDATE(), 1, 0, :uid, :uname)"
                )->execute([
                    ':did' => $dossierId,
                    ':code' => $batchCode,
                    ':uid' => $actorId > 0 ? $actorId : null,
                    ':uname' => $actorName,
                ]);
                $batchId = (int) $db->lastInsertId();
            }

            // Gắn batch_id, cập nhật cap_tbp (nếu NXL chọn tường minh) và chuyển trạng thái SP -> Chờ thẩm định
            $in = implode(',', array_fill(0, count($productIds), '?'));
            if ($hasExplicitCapTbp) {
                $updP = $db->prepare("UPDATE cnhq_products SET batch_id = ?, cap_tbp = ?, trang_thai = 'Chờ thẩm định', last_edit_by_id = ?, last_edit = ? WHERE id IN ({$in})");
                $updP->execute(array_merge([$batchId, $needTbp ? 1 : 0, $actorId > 0 ? $actorId : null, $actorName], $productIds));
            } else {
                $updP = $db->prepare("UPDATE cnhq_products SET batch_id = ?, trang_thai = 'Chờ thẩm định', last_edit_by_id = ?, last_edit = ? WHERE id IN ({$in})");
                $updP->execute(array_merge([$batchId, $actorId > 0 ? $actorId : null, $actorName], $productIds));
            }

            // Khởi tạo & TỰ ĐỘNG TÍNH Thông báo phí dự thảo ghép mã đợt ({so_ho_so}/DT-{batchId}) nếu cần cấp TBP
            $draftTbpNo = null;
            $isFullCombo = trim((string) ($dossier['hinhthuc_combo'] ?? 'Không Combo')) === 'Combo toàn phần';
            if ($needTbp && !$isFullCombo) {
                $chkFn = $db->prepare('SELECT id, so_thong_bao_nop_tien, is_draft FROM cnhq_fee_notices WHERE batch_id = :bid LIMIT 1');
                $chkFn->execute([':bid' => $batchId]);
                $existingFn = $chkFn->fetch();
                $draftNo = (string) $dossier['so_ho_so'] . '/DT-' . $batchId;

                $shouldAutoCalc = false;
                $fnId = 0;
                if (!$existingFn) {
                    $db->prepare(
                        'INSERT INTO cnhq_fee_notices (dossier_id, batch_id, so_thong_bao_nop_tien, is_draft, ngay_tbp)
                         VALUES (:did, :bid, :so, 1, CURDATE())'
                    )->execute([':did' => $dossierId, ':bid' => $batchId, ':so' => $draftNo]);
                    $fnId = (int) $db->lastInsertId();
                    $draftTbpNo = $draftNo;
                    $shouldAutoCalc = true;
                } else {
                    $fnId = (int) $existingFn['id'];
                    $draftTbpNo = (string) $existingFn['so_thong_bao_nop_tien'];
                    if ((int) $existingFn['is_draft'] === 1) {
                        $cntItems = (int) $db->query("SELECT COUNT(*) FROM cnhq_fee_notice_items WHERE fee_notice_id = {$fnId}")->fetchColumn();
                        // Khi gộp thêm sản phẩm mới vào đợt cũ -> tính lại TBP dự thảo để cập nhật đủ toàn bộ SP trong đợt
                        if ($cntItems === 0 || $isMergedIntoExisting) {
                            $shouldAutoCalc = true;
                        }
                    }
                }

                if ($fnId > 0 && is_array($customFeeItems) && !empty($customFeeItems)) {
                    $this->saveCustomFeeNoticeItems($db, $fnId, $customFeeItems, is_numeric($customVatRate) ? (float) $customVatRate : 10.0);
                } elseif ($shouldAutoCalc && $fnId > 0) {
                    $this->populateFeeNoticeFromCalculator($db, $fnId, $dossier, $batchId);
                }
            } elseif ($hasExplicitCapTbp && !$needTbp && !$isMergedIntoExisting) {
                // Nếu NXL bỏ tick cấp TBP khi tạo đợt riêng -> xóa bản dự thảo (is_draft = 1) chưa phát hành chính thức
                $db->prepare('DELETE FROM cnhq_fee_notices WHERE batch_id = :bid AND is_draft = 1')->execute([':bid' => $batchId]);
            }

            $actionMsg = $isMergedIntoExisting
                ? sprintf('Gộp thêm %d SP vào đợt %s (dùng chung đợt & TBP dự thảo)%s', count($productIds), $batchCode, $note !== '' ? ": {$note}" : '')
                : sprintf('Chuyển TĐNB đợt %s (%d SP)%s', $batchCode, count($productIds), $note !== '' ? ": {$note}" : '');
            $this->recordHistory($db, $dossierId, $batchId, null, 'Đang xử lý', 'Chờ thẩm định', 'SUBMIT_TDNB', $actorId, $actorName, $actionMsg);
            AuditLogService::record($request, "{$actionMsg} — HS {$dossier['so_ho_so']}", 'cnhq_approval_batches', $db);

            return [
                'batch_id' => $batchId,
                'batch_code' => $batchCode,
                'product_count' => count($productIds),
                'draft_tbp' => $draftTbpNo,
                'merged' => $isMergedIntoExisting,
            ];
        });

        $msg = !empty($result['merged'])
            ? "Đã gộp thêm {$result['product_count']} SP vào đợt {$result['batch_code']} (dùng chung số TBP)."
            : "Đã chuyển đợt {$result['batch_code']} ({$result['product_count']} SP) sang Thẩm định nội bộ.";
        Response::ok($result + ['message' => $msg], null, 201);
    }

    /**
     * Đánh dấu đã đọc (is_read=1) và tự động mở xử lý:
     * - Chờ thẩm định -> Đang thẩm định (nếu có quyền batch.review_tdnb)
     * - Chờ thẩm định tập trung -> Đang thẩm định tập trung (nếu có quyền batch.approve_tdtt)
     */
    public function openBatch(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);

        $perms = (array) ($request->user['permissions'] ?? []);
        $isAdmin = in_array('SUPER_ADMIN', (array) ($request->user['roles'] ?? []), true);
        $curStatus = (string) $batch['trang_thai'];
        $nextStatus = $curStatus;

        if ($curStatus === 'Chờ thẩm định' && ($isAdmin || in_array('batch.review_tdnb', $perms, true))) {
            $nextStatus = 'Đang thẩm định';
        } elseif ($curStatus === 'Chờ thẩm định tập trung' && ($isAdmin || in_array('batch.approve_tdtt', $perms, true))) {
            $nextStatus = 'Đang thẩm định tập trung';
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($batchId, $dossier, $curStatus, $nextStatus, $actorId, $actorName): void {
            $db->prepare('UPDATE cnhq_approval_batches SET is_read = 1, trang_thai = :st WHERE id = :bid')
                ->execute([':st' => $nextStatus, ':bid' => $batchId]);
            if ($nextStatus !== $curStatus) {
                $db->prepare('UPDATE cnhq_products SET trang_thai = :st WHERE batch_id = :bid')
                    ->execute([':st' => $nextStatus, ':bid' => $batchId]);
                $this->recordHistory($db, (int) $dossier['id'], $batchId, null, $curStatus, $nextStatus, 'OPEN_BATCH', $actorId, $actorName, 'Mở xử lý đợt phê duyệt');
            }
        });

        Response::ok(['trang_thai' => $nextStatus, 'is_read' => true]);
    }

    public function revokeTdnb(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $reason = trim((string) $request->input('reason', 'NXL thu hồi gửi TĐNB về Đang xử lý'));

        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);
        $this->assertAssignedNxlOrAdmin($dossier, $request->user ?? [], 'Thu hồi gửi TĐNB');
        PolicyGuard::assertWorkflowTransition((string) $batch['trang_thai'], ['Chờ thẩm định'], 'Thu hồi gửi TĐNB');

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $reason, $actorId, $actorName): void {
            $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Đang xử lý', is_read = 1, last_edit_by_id = :uid, last_edit = :uname WHERE id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Đang xử lý', last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, 'Chờ thẩm định', 'Đang xử lý', 'REVOKE_TDNB', $actorId, $actorName, $reason);
            AuditLogService::record($request, sprintf('Thu hồi gửi TĐNB đợt %s HS %s', $batch['batch_code'], $dossier['so_ho_so']), 'cnhq_approval_batches', $db);
        });

        Response::ok(['trang_thai' => 'Đang xử lý', 'message' => 'Đã thu hồi gửi TĐNB về trạng thái Đang xử lý.']);
    }

    public function reviewTdnb(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $decision = strtolower(trim((string) $request->input('decision', ''))); // approve | reject
        $reason = trim((string) $request->input('reason', ''));

        if (!in_array($decision, ['approve', 'reject'], true)) {
            Response::error('VALIDATION_ERROR', 'Quyết định thẩm định phải là approve hoặc reject.', 422);
        }
        if ($decision === 'reject' && $reason === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập lý do khi Thẩm định chưa nhất trí.', 422);
        }

        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);
        $this->assertAssignedNtdOrAdmin($dossier, $request->user ?? [], 'Thẩm định nội bộ');
        PolicyGuard::assertWorkflowTransition((string) $batch['trang_thai'], ['Chờ thẩm định', 'Đang thẩm định'], 'Thẩm định nội bộ');
        if ($decision === 'approve') {
            $this->assertFeeConfirmedIfNeeded($pdo, $batchId, $dossier, $request, 'Thẩm định nội bộ nhất trí');
        }

        $nextStatus = $decision === 'approve' ? 'Thẩm định nhất trí' : 'Thẩm định chưa nhất trí';
        $reviewAction = $decision === 'approve' ? 'REVIEW_TDNB_APPROVE' : 'REVIEW_TDNB_REJECT';
        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $nextStatus, $reviewAction, $reason, $actorId, $actorName): void {
            $db->prepare('UPDATE cnhq_approval_batches SET trang_thai = :st, is_read = 1, last_edit_by_id = :uid, last_edit = :uname WHERE id = :bid')
                ->execute([':st' => $nextStatus, ':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            $db->prepare('UPDATE cnhq_products SET trang_thai = :st, last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid')
                ->execute([':st' => $nextStatus, ':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, (string) $batch['trang_thai'], $nextStatus, $reviewAction, $actorId, $actorName, $reason !== '' ? $reason : $nextStatus);
            AuditLogService::record($request, sprintf('TĐNB đợt %s HS %s -> %s', $batch['batch_code'], $dossier['so_ho_so'], $nextStatus), 'cnhq_approval_batches', $db);
        });

        Response::ok(['trang_thai' => $nextStatus, 'message' => "Đã cập nhật kết quả TĐNB: \"{$nextStatus}\"."]);
    }

    public function submitPdnb(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $note = trim((string) $request->input('reason', ''));

        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);
        $this->assertAssignedNxlOrAdmin($dossier, $request->user ?? [], 'Chuyển Phê duyệt nội bộ');
        PolicyGuard::assertWorkflowTransition((string) $batch['trang_thai'], ['Thẩm định nhất trí'], 'Chuyển Phê duyệt nội bộ');
        $this->assertFeeConfirmedIfNeeded($pdo, $batchId, $dossier, $request, 'Chuyển Phê duyệt nội bộ');

        // Bắt buộc toàn bộ SP trong đợt đều đã Thẩm định nhất trí
        $chk = $pdo->prepare("SELECT COUNT(*) FROM cnhq_products WHERE batch_id = :bid AND trang_thai <> 'Thẩm định nhất trí'");
        $chk->execute([':bid' => $batchId]);
        if ((int) $chk->fetchColumn() > 0) {
            Response::error('NOT_ALL_APPROVED', 'Vẫn còn sản phẩm trong đợt chưa đạt "Thẩm định nhất trí".', 409);
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $note, $actorId, $actorName): void {
            $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Chờ phê duyệt nội bộ', is_read = 0, last_edit_by_id = :uid, last_edit = :uname WHERE id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Chờ phê duyệt nội bộ', last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, 'Thẩm định nhất trí', 'Chờ phê duyệt nội bộ', 'SUBMIT_PDNB', $actorId, $actorName, $note !== '' ? $note : 'Trình Lãnh đạo đơn vị phê duyệt nội bộ');
            AuditLogService::record($request, sprintf('Chuyển PDNB đợt %s HS %s', $batch['batch_code'], $dossier['so_ho_so']), 'cnhq_approval_batches', $db);
        });

        Response::ok(['trang_thai' => 'Chờ phê duyệt nội bộ', 'message' => 'Đã chuyển đợt sang "Chờ phê duyệt nội bộ".']);
    }

    public function revokePdnb(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $reason = trim((string) $request->input('reason', 'Thu hồi để chỉnh sửa hồ sơ'));

        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);
        $this->assertAssignedNxlOrAdmin($dossier, $request->user ?? [], 'Thu hồi gửi PDNB');
        PolicyGuard::assertWorkflowTransition((string) $batch['trang_thai'], ['Chờ phê duyệt nội bộ'], 'Thu hồi gửi PDNB');

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $reason, $actorId, $actorName): void {
            $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Đang xử lý', last_edit_by_id = :uid, last_edit = :uname WHERE id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Đang xử lý', last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, 'Chờ phê duyệt nội bộ', 'Đang xử lý', 'REVOKE_PDNB', $actorId, $actorName, $reason);
            AuditLogService::record($request, sprintf('Thu hồi gửi PDNB đợt %s HS %s', $batch['batch_code'], $dossier['so_ho_so']), 'cnhq_approval_batches', $db);
        });

        Response::ok(['trang_thai' => 'Đang xử lý', 'message' => 'Đã thu hồi gửi PDNB về trạng thái Đang xử lý.']);
    }

    public function approvePdnb(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $decision = strtolower(trim((string) $request->input('decision', ''))); // approve | reject
        $reason = trim((string) $request->input('reason', ''));

        if (!in_array($decision, ['approve', 'reject'], true)) {
            Response::error('VALIDATION_ERROR', 'Quyết định PDNB phải là approve hoặc reject.', 422);
        }
        if ($decision === 'reject' && $reason === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập lý do khi Không phê duyệt nội bộ.', 422);
        }

        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);
        PolicyGuard::assertWorkflowTransition((string) $batch['trang_thai'], ['Chờ phê duyệt nội bộ', 'Đang phê duyệt nội bộ'], 'Phê duyệt nội bộ');
        if ($decision === 'approve') {
            $this->assertFeeConfirmedIfNeeded($pdo, $batchId, $dossier, $request, 'Phê duyệt nội bộ & Chuyển TĐTT');
        }

        $nextStatus = $decision === 'approve' ? 'Chờ thẩm định tập trung' : 'Không phê duyệt';
        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $decision, $nextStatus, $reason, $actorId, $actorName): void {
            if ($decision === 'approve') {
                $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = :st, time_gui_tdtt = NOW(), is_read = 0, last_edit_by_id = :uid, last_edit = :uname WHERE id = :bid")
                    ->execute([':st' => $nextStatus, ':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            } else {
                $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = :st, is_read = 1, last_edit_by_id = :uid, last_edit = :uname WHERE id = :bid")
                    ->execute([':st' => $nextStatus, ':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            }
            $db->prepare('UPDATE cnhq_products SET trang_thai = :st, last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid')
                ->execute([':st' => $nextStatus, ':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, 'Chờ phê duyệt nội bộ', $nextStatus, 'APPROVE_PDNB', $actorId, $actorName, $reason !== '' ? $reason : $nextStatus);
            AuditLogService::record($request, sprintf('PDNB đợt %s HS %s -> %s', $batch['batch_code'], $dossier['so_ho_so'], $nextStatus), 'cnhq_approval_batches', $db);
        });

        Response::ok(['trang_thai' => $nextStatus, 'message' => "Đã cập nhật kết quả PDNB: \"{$nextStatus}\"."]);
    }

    public function revokeTdtt(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $reason = trim((string) $request->input('reason', 'Thu hồi gửi TĐTT'));

        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);
        PolicyGuard::assertWorkflowTransition((string) $batch['trang_thai'], ['Chờ thẩm định tập trung'], 'Thu hồi gửi TĐTT');

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $reason, $actorId, $actorName): void {
            $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Đang phê duyệt nội bộ', time_gui_tdtt = NULL, is_read = 1, last_edit_by_id = :uid, last_edit = :uname WHERE id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Đang phê duyệt nội bộ', last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, 'Chờ thẩm định tập trung', 'Đang phê duyệt nội bộ', 'REVOKE_TDTT', $actorId, $actorName, $reason);
            AuditLogService::record($request, sprintf('Thu hồi gửi TĐTT đợt %s HS %s', $batch['batch_code'], $dossier['so_ho_so']), 'cnhq_approval_batches', $db);
        });

        Response::ok(['trang_thai' => 'Đang phê duyệt nội bộ', 'message' => 'Đã thu hồi đợt từ TĐTT về Đang phê duyệt nội bộ.']);
    }

    public function tdttQueue(Request $request): void
    {
        $pdo = Database::pdo();
        $status = trim((string) $request->input('trang_thai', 'pending'));
        $maI = strtoupper(trim((string) $request->input('ma_i', '')));
        $q = trim((string) $request->input('q', ''));
        $page = max(1, (int) $request->input('page', 1));
        $perPage = max(10, min(100, (int) $request->input('per_page', 25)));
        $offset = ($page - 1) * $perPage;

        $where = ['1 = 1'];
        $params = [];

        if ($status === 'pending') {
            $where[] = "b.trang_thai IN ('Chờ thẩm định tập trung', 'Đang thẩm định tập trung')";
        } elseif ($status === 'approved') {
            $where[] = "b.trang_thai IN ('Cấp GCN, cấp TBP', 'Cấp GCN, không cấp TBP', 'Không cấp GCN, cấp TBP', 'Không cấp GCN, không cấp TBP', 'Đã phê duyệt', 'Chờ nộp phí', 'Đã nộp phí', 'Đã trả GCN')";
        } elseif ($status !== '' && $status !== 'all') {
            $where[] = 'b.trang_thai = :st';
            $params[':st'] = $status;
        }

        if ($maI !== '' && in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
            $where[] = 'd.ma_i = :ma_i';
            $params[':ma_i'] = $maI;
        }
        if ($q !== '') {
            $where[] = '(d.so_ho_so LIKE :q1 OR d.don_vi_de_nghi_cnhq_vn LIKE :q2 OR b.batch_code LIKE :q3 OR fn.so_thong_bao_nop_tien LIKE :q4)';
            $like = '%' . $q . '%';
            $params[':q1'] = $like;
            $params[':q2'] = $like;
            $params[':q3'] = $like;
            $params[':q4'] = $like;
        }

        $whereSql = implode(' AND ', $where);
        $cntStmt = $pdo->prepare(
            "SELECT COUNT(*) FROM cnhq_approval_batches b
             INNER JOIN cnhq_dossiers d ON d.id = b.dossier_id
             LEFT JOIN cnhq_fee_notices fn ON fn.batch_id = b.id
             WHERE {$whereSql}"
        );
        $cntStmt->execute($params);
        $total = (int) $cntStmt->fetchColumn();

        $sql = "SELECT
                    b.id AS batch_id, b.dossier_id, b.batch_code, b.trang_thai, b.time_gui_tdtt,
                    b.nguoi_tham_dinh_2_id, b.nguoi_tham_dinh_2, b.so_lan_chuyen_tdnb, b.so_lan_thu_hoi_pd, b.is_read,
                    d.so_ho_so, d.ma_i, d.don_vi_de_nghi_cnhq_vn, d.ma_so_dn, d.hinhthuc_combo,
                    d.nguoi_xu_ly, d.nguoi_tham_dinh, d.deadline,
                    fn.so_thong_bao_nop_tien, fn.is_draft AS tbp_is_draft, fn.ngay_tbp,
                    (SELECT COUNT(*) FROM cnhq_products p WHERE p.batch_id = b.id) AS product_count,
                    (SELECT GROUP_CONCAT(p.ky_hieu ORDER BY p.stt SEPARATOR '; ') FROM cnhq_products p WHERE p.batch_id = b.id) AS ky_hieu_summary,
                    (SELECT GROUP_CONCAT(DISTINCT p.phuong_thuc_chung_nhan SEPARATOR ', ') FROM cnhq_products p WHERE p.batch_id = b.id) AS methods_summary,
                    (SELECT COUNT(*) FROM cnhq_certificates c INNER JOIN cnhq_products p ON p.id = c.product_id WHERE p.batch_id = b.id AND c.is_temp_gcn = 0) AS official_gcn_count,
                    (SELECT GROUP_CONCAT(c.so_gcn ORDER BY p.stt SEPARATOR ', ') FROM cnhq_certificates c INNER JOIN cnhq_products p ON p.id = c.product_id WHERE p.batch_id = b.id AND c.is_temp_gcn = 0) AS gcn_numbers
                FROM cnhq_approval_batches b
                INNER JOIN cnhq_dossiers d ON d.id = b.dossier_id
                LEFT JOIN cnhq_fee_notices fn ON fn.batch_id = b.id
                WHERE {$whereSql}
                ORDER BY
                  CASE WHEN b.trang_thai = 'Chờ thẩm định tập trung' THEN 0 WHEN b.trang_thai = 'Đang thẩm định tập trung' THEN 1 ELSE 2 END,
                  COALESCE(b.time_gui_tdtt, b.created_at) ASC
                LIMIT :lim OFFSET :off";

        $stmt = $pdo->prepare($sql);
        foreach ($params as $k => $v) {
            $stmt->bindValue($k, $v);
        }
        $stmt->bindValue(':lim', $perPage, PDO::PARAM_INT);
        $stmt->bindValue(':off', $offset, PDO::PARAM_INT);
        $stmt->execute();

        $pendingCount = (int) $pdo->query("SELECT COUNT(*) FROM cnhq_approval_batches WHERE trang_thai IN ('Chờ thẩm định tập trung', 'Đang thẩm định tập trung')")->fetchColumn();

        Response::ok([
            'items' => $stmt->fetchAll(),
            'pending_count' => $pendingCount,
        ], [
            'page' => $page,
            'per_page' => $perPage,
            'total' => $total,
        ]);
    }

    /**
     * TĐTT Phê duyệt & Cấp số GCN + Số TBP NGUYÊN TỬ (SELECT ... FOR UPDATE).
     * Chống trùng số / lủng số tuyệt đối kể cả khi 10 cán bộ bấm duyệt cùng lúc.
     */
    public function approveTdtt(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $decision = strtolower(trim((string) $request->input('decision', 'approve'))); // approve | reject
        $reason = trim((string) $request->input('reason', ''));
        $ngayCap = trim((string) $request->input('ngay_cap_gcn', date('Y-m-d')));

        if (!in_array($decision, ['approve', 'reject'], true)) {
            Response::error('VALIDATION_ERROR', 'Quyết định TĐTT phải là approve hoặc reject.', 422);
        }
        if ($decision === 'reject' && $reason === '') {
            Response::error('VALIDATION_ERROR', 'Vui lòng nhập lý do khi Không nhất trí TĐTT.', 422);
        }
        if (!$this->isValidDate($ngayCap)) {
            Response::error('VALIDATION_ERROR', 'Ngày cấp GCN phải đúng định dạng YYYY-MM-DD.', 422);
        }

        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        if ($decision === 'approve') {
            $this->assertFeeConfirmedIfNeeded($pdo, $batchId, $dossier, $request, 'Phê duyệt TĐTT cấp số GCN & TBP');
        }

        if ($decision === 'reject') {
            PolicyGuard::assertWorkflowTransition((string) $batch['trang_thai'], ['Chờ thẩm định tập trung', 'Đang thẩm định tập trung'], 'Không nhất trí TĐTT');

            Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $reason, $actorId, $actorName): void {
                $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Không nhất trí', nguoi_tham_dinh_2_id = :uid, nguoi_tham_dinh_2 = :uname, is_read = 1 WHERE id = :bid")
                    ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
                $db->prepare("UPDATE cnhq_products SET trang_thai = 'Không nhất trí', last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid")
                    ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

                $this->recordHistory($db, (int) $dossier['id'], $batchId, null, (string) $batch['trang_thai'], 'Không nhất trí', 'REJECT_TDTT', $actorId, $actorName, $reason);
                AuditLogService::record($request, sprintf('TĐTT không nhất trí đợt %s HS %s: %s', $batch['batch_code'], $dossier['so_ho_so'], $reason), 'cnhq_approval_batches', $db);
            });

            Response::ok(['trang_thai' => 'Không nhất trí', 'message' => 'Đã trả đợt về trạng thái "Không nhất trí".']);
        }

        // APPROVE: Giao dịch nguyên tử khóa hàng batch + bộ đếm CounterService FOR UPDATE
        $issued = Database::transaction(function (PDO $db) use ($request, $batchId, $dossier, $ngayCap, $reason, $actorId, $actorName): array {
            $lockStmt = $db->prepare('SELECT * FROM cnhq_approval_batches WHERE id = :bid FOR UPDATE');
            $lockStmt->execute([':bid' => $batchId]);
            $lockedBatch = $lockStmt->fetch();
            if (!$lockedBatch) {
                Response::error('NOT_FOUND', 'Không tìm thấy đợt phê duyệt.', 404);
            }
            PolicyGuard::assertWorkflowTransition((string) $lockedBatch['trang_thai'], ['Chờ thẩm định tập trung', 'Đang thẩm định tập trung'], 'Phê duyệt TĐTT & Cấp số GCN/TBP');

            $pStmt = $db->prepare('SELECT * FROM cnhq_products WHERE batch_id = :bid ORDER BY stt ASC, id ASC FOR UPDATE');
            $pStmt->execute([':bid' => $batchId]);
            $products = $pStmt->fetchAll();
            if (empty($products)) {
                Response::error('EMPTY_BATCH', 'Đợt phê duyệt không có sản phẩm nào.', 422);
            }

            $counter = new CounterService($db);
            $maI = strtoupper(trim((string) ($dossier['ma_i'] ?? 'A')));
            if (!in_array($maI, ['A', 'B', 'C', 'Q'], true)) {
                $maI = 'A';
            }
            $mien = match ($maI) {
                'B' => 'MN',
                'C' => 'MT',
                default => 'MB',
            };
            $isTest = ($maI === 'Q');

            $dt = \DateTimeImmutable::createFromFormat('!Y-m-d', $ngayCap) ?: new \DateTimeImmutable('today');
            $year = (int) $dt->format('Y');
            $ddmmyy = $dt->format('dmy');

            // Nguyên tắc "Số bé tương ứng ngày bé": Ngày cấp GCN/TBP mới không được nhỏ hơn ngày cấp lớn nhất đã phát hành trong cùng năm
            $gcnRegionSql = ($maI === 'Q') ? "ma_i = 'Q'" : "ma_i IN ('A','B','C')";
            $maxGcnDateStmt = $db->prepare(
                "SELECT MAX(ngay_cap_gcn) FROM cnhq_certificates WHERE is_temp_gcn = 0 AND YEAR(ngay_cap_gcn) = :yr AND {$gcnRegionSql}"
            );
            $maxGcnDateStmt->execute([':yr' => $year]);
            $maxGcnDate = (string) ($maxGcnDateStmt->fetchColumn() ?: '');
            if ($maxGcnDate !== '' && $ngayCap < $maxGcnDate) {
                Response::error(
                    'INVALID_ISSUE_DATE_ORDER',
                    "Ngày cấp ({$ngayCap}) nhỏ hơn ngày cấp GCN lớn nhất đã phát hành ({$maxGcnDate}) trong năm {$year}. Nguyên tắc: số bé tương ứng ngày bé.",
                    422
                );
            }

            $tbpRegex = $isTest ? '^[0-9]+/[0-9]{4}/BP-TT$' : '^[0-9]+/[0-9]{4}/BP-(MB|MN|MT)$';
            $maxTbpDateStmt = $db->prepare(
                "SELECT MAX(ngay_tbp) FROM cnhq_fee_notices WHERE is_draft = 0 AND YEAR(ngay_tbp) = :yr AND so_thong_bao_nop_tien REGEXP :rgx"
            );
            $maxTbpDateStmt->execute([':yr' => $year, ':rgx' => $tbpRegex]);
            $maxTbpDate = (string) ($maxTbpDateStmt->fetchColumn() ?: '');
            if ($maxTbpDate !== '' && $ngayCap < $maxTbpDate) {
                Response::error(
                    'INVALID_ISSUE_DATE_ORDER',
                    "Ngày cấp ({$ngayCap}) nhỏ hơn ngày TBP lớn nhất đã phát hành ({$maxTbpDate}) trong năm {$year}. Nguyên tắc: số bé tương ứng ngày bé.",
                    422
                );
            }

            $issuedGcns = [];
            $needTbp = false;

            foreach ($products as $p) {
                $pid = (int) $p['id'];
                if ((int) $p['cap_tbp'] === 1) {
                    $needTbp = true;
                }
                if ((int) $p['cap_gcn'] !== 1) {
                    continue;
                }

                $cStmt = $db->prepare('SELECT * FROM cnhq_certificates WHERE product_id = :pid FOR UPDATE');
                $cStmt->execute([':pid' => $pid]);
                $cert = $cStmt->fetch();

                // Nếu sản phẩm đã có số GCN chính thức đang hiệu lực thì giữ nguyên, ngược lại cấp số mới từ bộ đếm nguyên tử
                if ($cert && (int) $cert['is_temp_gcn'] === 0 && !empty($cert['so_gcn'])) {
                    $issuedGcns[] = (string) $cert['so_gcn'];
                    continue;
                }

                $qStmt = $db->prepare('SELECT qcvn_code FROM cnhq_product_qcvns WHERE product_id = :pid');
                $qStmt->execute([':pid' => $pid]);
                $qList = $qStmt->fetchAll(PDO::FETCH_COLUMN);

                $maS = strtoupper(trim((string) ($p['ma_loai_hinh_s'] ?? 'A'))) ?: 'A';
                $ppp = trim((string) ($p['ma_nhom_san_pham_ppp'] ?? ''));
                if ($ppp === '') {
                    $ppp = CertificateCodeService::calculatePpp($db, (string) ($p['ten_san_pham_vn'] ?? ''), $qList) ?: '000';
                }
                $tl = trim((string) ($p['ma_nguon_goc_tl'] ?? ''));
                if ($tl === '') {
                    $fCnt = (int) $db->query("SELECT COUNT(*) FROM cnhq_product_factories WHERE product_id = {$pid} AND nha_may_san_xuat IS NOT NULL AND nha_may_san_xuat <> ''")->fetchColumn();
                    $tl = CertificateCodeService::calculateTl(
                        (string) ($p['phuong_thuc_chung_nhan'] ?? '3'),
                        (string) ($p['nguon_goc_nhap_khau_sxtn'] ?? ''),
                        (string) ($dossier['don_vi_de_nghi_cnhq_vn'] ?? ''),
                        (string) ($p['hang_san_xuat_vn'] ?? ''),
                        $fCnt > 0
                    );
                }

                $gcnData = $counter->nextGcnNumber($maI, $ddmmyy, $maS, $ppp, $tl, $year);
                $ngayHetHan = DeadlineService::calculateCertificateExpiry((string) ($p['phuong_thuc_chung_nhan'] ?? ''), $ngayCap);

                if ($cert) {
                    $db->prepare(
                        'UPDATE cnhq_certificates SET
                            ma_i = :ma_i, ma_nnnn = :nnnn, so_gcn = :gcn, is_temp_gcn = 0,
                            ngay_cap_gcn = :nc, ngay_het_han_gcn = :nhh
                         WHERE id = :cid'
                    )->execute([
                        ':ma_i' => $maI,
                        ':nnnn' => $gcnData['ma_nnnn'],
                        ':gcn' => $gcnData['so_gcn'],
                        ':nc' => $ngayCap,
                        ':nhh' => $ngayHetHan,
                        ':cid' => (int) $cert['id'],
                    ]);
                } else {
                    $db->prepare(
                        'INSERT INTO cnhq_certificates (product_id, ma_i, ma_nnnn, so_gcn, is_temp_gcn, ngay_cap_gcn, ngay_het_han_gcn)
                         VALUES (:pid, :ma_i, :nnnn, :gcn, 0, :nc, :nhh)'
                    )->execute([
                        ':pid' => $pid,
                        ':ma_i' => $maI,
                        ':nnnn' => $gcnData['ma_nnnn'],
                        ':gcn' => $gcnData['so_gcn'],
                        ':nc' => $ngayCap,
                        ':nhh' => $ngayHetHan,
                    ]);
                }

                $issuedGcns[] = $gcnData['so_gcn'];
            }

            // Cấp số Thông báo nộp tiền chính thức (nếu có sản phẩm cần TBP và chưa có số chính thức)
            // Phương án 1: Lưu snapshot toàn bộ bản Dự thảo vào cnhq_status_history.meta_json để LĐ đối chiếu,
            // rồi chuyển bản ghi cnhq_fee_notices sang Chính thức (is_draft = 0) giữ nguyên chi tiết phí NXL đã sửa.
            $issuedTbp = null;
            $draftTbpSnapshot = null;
            if ($needTbp && (string) ($dossier['hinhthuc_combo'] ?? 'Không Combo') !== 'Combo toàn phần') {
                $fnStmt = $db->prepare('SELECT * FROM cnhq_fee_notices WHERE batch_id = :bid FOR UPDATE');
                $fnStmt->execute([':bid' => $batchId]);
                $fn = $fnStmt->fetch();

                if ($fn && (int) $fn['is_draft'] === 0 && !empty($fn['so_thong_bao_nop_tien'])) {
                    $issuedTbp = (string) $fn['so_thong_bao_nop_tien'];
                } else {
                    $issuedTbp = $counter->nextTbpNumber($mien, $year, $isTest);
                    $fnId = 0;
                    if ($fn) {
                        $fnId = (int) $fn['id'];
                        $cntItems = (int) $db->query("SELECT COUNT(*) FROM cnhq_fee_notice_items WHERE fee_notice_id = {$fnId}")->fetchColumn();
                        if ($cntItems === 0) {
                            $this->populateFeeNoticeFromCalculator($db, $fnId, $dossier, $batchId);
                            $fnStmt->execute([':bid' => $batchId]);
                            $fn = $fnStmt->fetch();
                        }

                        // Chụp snapshot bất biến bản Dự thảo trước khi đổi sang số Chính thức
                        $itStmt = $db->prepare('SELECT is_active, stt, loaiphi, dongia, soluong, thanhtien, ghichu FROM cnhq_fee_notice_items WHERE fee_notice_id = :fid ORDER BY id ASC');
                        $itStmt->execute([':fid' => $fnId]);
                        $draftItems = $itStmt->fetchAll();
                        $draftTbpSnapshot = [
                            'so_thong_bao_du_thao' => (string) ($fn['so_thong_bao_nop_tien'] ?? ''),
                            'so_thong_bao_chinh_thuc' => $issuedTbp,
                            'ngay_tbp' => (string) ($fn['ngay_tbp'] ?? $ngayCap),
                            'tong_truoc_vat' => (float) ($fn['tong_truoc_vat'] ?? 0),
                            'vat_rate' => (float) ($fn['vat_rate'] ?? 10),
                            'tien_vat' => (float) ($fn['tien_vat'] ?? 0),
                            'tong_sau_vat' => (float) ($fn['tong_sau_vat'] ?? 0),
                            'ghi_chu_tbp' => (string) ($fn['ghi_chu_tbp'] ?? ''),
                            'captured_at' => date('Y-m-d H:i:s'),
                            'approved_by' => $actorName,
                            'items' => array_map(static fn (array $r): array => [
                                'is_active' => (bool) $r['is_active'],
                                'stt' => (string) ($r['stt'] ?? ''),
                                'loaiphi' => (string) ($r['loaiphi'] ?? ''),
                                'dongia' => $r['dongia'] !== null ? (float) $r['dongia'] : null,
                                'soluong' => $r['soluong'] !== null ? (float) $r['soluong'] : null,
                                'thanhtien' => $r['thanhtien'] !== null ? (float) $r['thanhtien'] : null,
                                'ghichu' => (string) ($r['ghichu'] ?? ''),
                            ], $draftItems),
                        ];

                        $db->prepare('UPDATE cnhq_fee_notices SET so_thong_bao_nop_tien = :so, is_draft = 0, ngay_tbp = :ngay WHERE id = :id')
                            ->execute([':so' => $issuedTbp, ':ngay' => $ngayCap, ':id' => $fnId]);
                    } else {
                        $db->prepare(
                            'INSERT INTO cnhq_fee_notices (dossier_id, batch_id, so_thong_bao_nop_tien, is_draft, ngay_tbp)
                             VALUES (:did, :bid, :so, 0, :ngay)'
                        )->execute([':did' => (int) $dossier['id'], ':bid' => $batchId, ':so' => $issuedTbp, ':ngay' => $ngayCap]);
                        $fnId = (int) $db->lastInsertId();
                        $calc = $this->populateFeeNoticeFromCalculator($db, $fnId, $dossier, $batchId);
                        $draftTbpSnapshot = [
                            'so_thong_bao_du_thao' => (string) $dossier['so_ho_so'] . '/DT-' . $batchId,
                            'so_thong_bao_chinh_thuc' => $issuedTbp,
                            'ngay_tbp' => $ngayCap,
                            'tong_truoc_vat' => (float) $calc['subtotal'],
                            'vat_rate' => (float) $calc['vat_rate'],
                            'tien_vat' => (float) $calc['vat_amount'],
                            'tong_sau_vat' => (float) $calc['total_after_vat'],
                            'ghi_chu_tbp' => '',
                            'captured_at' => date('Y-m-d H:i:s'),
                            'approved_by' => $actorName,
                            'items' => $calc['items'],
                        ];
                    }
                }
            }

            $isFullCombo = (string) ($dossier['hinhthuc_combo'] ?? 'Không Combo') === 'Combo toàn phần';
            $updProdSt = $db->prepare('UPDATE cnhq_products SET trang_thai = :st, last_edit_by_id = :uid, last_edit = :uname WHERE id = :pid');
            $productStatuses = [];
            foreach ($products as $p) {
                $pCapGcn = (int) $p['cap_gcn'] === 1;
                $pCapTbp = (int) $p['cap_tbp'] === 1 && !$isFullCombo;
                if ($pCapGcn && $pCapTbp) {
                    $pStatus = 'Cấp GCN, cấp TBP';
                } elseif ($pCapGcn && !$pCapTbp) {
                    $pStatus = 'Cấp GCN, không cấp TBP';
                } elseif (!$pCapGcn && $pCapTbp) {
                    $pStatus = 'Không cấp GCN, cấp TBP';
                } else {
                    $pStatus = 'Không cấp GCN, không cấp TBP';
                }
                $updProdSt->execute([
                    ':st' => $pStatus,
                    ':uid' => $actorId > 0 ? $actorId : null,
                    ':uname' => $actorName,
                    ':pid' => (int) $p['id'],
                ]);
                $productStatuses[$pStatus] = true;
            }

            $uniqueStatuses = array_keys($productStatuses);
            $batchStatus = count($uniqueStatuses) === 1
                ? $uniqueStatuses[0]
                : (in_array('Cấp GCN, cấp TBP', $uniqueStatuses, true) ? 'Cấp GCN, cấp TBP' : ($uniqueStatuses[0] ?? 'Cấp GCN, cấp TBP'));

            $db->prepare(
                'UPDATE cnhq_approval_batches
                 SET trang_thai = :bst,
                     nguoi_tham_dinh_2_id = :uid,
                     nguoi_tham_dinh_2 = :uname,
                     is_read = 1,
                     last_edit_by_id = :uid2,
                     last_edit = :uname2
                 WHERE id = :bid'
            )->execute([
                ':bst' => $batchStatus,
                ':uid' => $actorId > 0 ? $actorId : null,
                ':uname' => $actorName,
                ':uid2' => $actorId > 0 ? $actorId : null,
                ':uname2' => $actorName,
                ':bid' => $batchId,
            ]);

            $detail = sprintf('Phê duyệt TĐTT (%s) cấp %d GCN (%s)%s', $batchStatus, count($issuedGcns), implode(', ', array_slice($issuedGcns, 0, 5)), $issuedTbp ? " & TBP {$issuedTbp}" : '');
            if ($reason !== '') {
                $detail .= " — {$reason}";
            }
            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, (string) $lockedBatch['trang_thai'], $batchStatus, 'APPROVE_TDTT', $actorId, $actorName, $detail, [
                'gcns' => $issuedGcns,
                'tbp' => $issuedTbp,
                'draft_tbp_snapshot' => $draftTbpSnapshot,
                'tdtt_note' => $reason,
            ]);
            AuditLogService::record($request, "{$detail} cho HS {$dossier['so_ho_so']}", 'cnhq_certificates', $db);

            return ['batch_status' => $batchStatus, 'issued_gcns' => $issuedGcns, 'issued_tbp' => $issuedTbp];
        });

        Response::ok([
            'trang_thai' => $issued['batch_status'],
            'issued_gcns' => $issued['issued_gcns'],
            'issued_tbp' => $issued['issued_tbp'],
            'message' => sprintf(
                'Đã phê duyệt (%s) — cấp %d số GCN%s thành công.',
                $issued['batch_status'],
                count($issued['issued_gcns']),
                $issued['issued_tbp'] ? " và TBP {$issued['issued_tbp']}" : ''
            ),
        ]);
    }

    /**
     * Thu hồi phê duyệt đã cấp số GCN/TBP (chỉ THAM_DINH_TT / LANH_DAO_TT / SUPER_ADMIN).
     * Chỉ cho phép khi chưa có số GCN hoặc TBP nào lớn hơn được cấp trong cùng năm;
     * trả GCN về tạm, trả TBP về dự thảo và lùi bộ đếm cnhq_counters (không dùng so_lan_thu_hoi_pd).
     */
    public function revokeApproval(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $reason = trim((string) $request->input('reason', ''));
        if ($reason === '') {
            Response::error('VALIDATION_ERROR', 'Bắt buộc nhập lý do thu hồi phê duyệt.', 422);
        }

        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);
        PolicyGuard::assertWorkflowTransition(
            (string) $batch['trang_thai'],
            ['Cấp GCN, cấp TBP', 'Cấp GCN, không cấp TBP', 'Không cấp GCN, cấp TBP', 'Không cấp GCN, không cấp TBP', 'Đã phê duyệt', 'Chờ nộp phí'],
            'Thu hồi phê duyệt đã cấp số'
        );

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        // Chỉ đúng người đã phê duyệt cấp số đợt này mới được thu hồi phê duyệt
        $approverId = (int) ($batch['nguoi_tham_dinh_2_id'] ?? 0);
        $approverName = trim((string) ($batch['nguoi_tham_dinh_2'] ?? ''));
        $isApprover = ($approverId > 0 && $approverId === $actorId)
            || ($approverName !== '' && $actorName !== '' && mb_strtolower($approverName, 'UTF-8') === mb_strtolower($actorName, 'UTF-8'));
        if (!$isApprover) {
            $who = $approverName !== '' ? $approverName : 'người đã phê duyệt';
            Response::error(
                'ONLY_APPROVER_CAN_REVOKE',
                "Chỉ người đã phê duyệt cấp số ({$who}) mới có quyền thu hồi phê duyệt đợt này.",
                403
            );
        }

        Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $reason, $actorId, $actorName): void {
            // 1. Kiểm tra nguyên tắc thu hồi: CHỈ cho thu hồi khi chưa có số GCN hoặc TBP nào lớn hơn được cấp
            $pStmt = $db->prepare('SELECT id, ma_loai_hinh_s, ma_nhom_san_pham_ppp, ma_nguon_goc_tl FROM cnhq_products WHERE batch_id = :bid FOR UPDATE');
            $pStmt->execute([':bid' => $batchId]);
            $batchProducts = $pStmt->fetchAll();
            $batchProdIds = array_map(static fn (array $r): int => (int) $r['id'], $batchProducts);
            $batchProdMap = [];
            foreach ($batchProducts as $bp) {
                $batchProdMap[(int) $bp['id']] = $bp;
            }

            $rolledBackGcns = [];
            $gcnGroupsToSync = [];
            if (!empty($batchProdIds)) {
                $in = implode(',', array_fill(0, count($batchProdIds), '?'));
                $cStmt = $db->prepare("SELECT id, product_id, ma_i, ma_nnnn, so_gcn, ngay_cap_gcn FROM cnhq_certificates WHERE is_temp_gcn = 0 AND product_id IN ({$in}) FOR UPDATE");
                $cStmt->execute($batchProdIds);
                $batchCerts = $cStmt->fetchAll();

                foreach ($batchCerts as $cert) {
                    $maI = strtoupper((string) ($cert['ma_i'] ?? 'A'));
                    $nnnn = (int) ($cert['ma_nnnn'] ?? 0);
                    $yr = !empty($cert['ngay_cap_gcn']) ? (int) substr((string) $cert['ngay_cap_gcn'], 0, 4) : (int) date('Y');
                    if ($nnnn <= 0) {
                        continue;
                    }
                    $regionCond = ($maI === 'Q') ? "ma_i = 'Q'" : "ma_i IN ('A','B','C')";
                    $higherStmt = $db->prepare(
                        "SELECT MAX(ma_nnnn) FROM cnhq_certificates
                         WHERE is_temp_gcn = 0 AND YEAR(ngay_cap_gcn) = ? AND {$regionCond} AND product_id NOT IN ({$in})"
                    );
                    $higherStmt->execute(array_merge([$yr], $batchProdIds));
                    $maxOtherGcn = (int) ($higherStmt->fetchColumn() ?: 0);
                    if ($maxOtherGcn > $nnnn) {
                        Response::error(
                            'HIGHER_NUMBER_ALREADY_ISSUED',
                            "Không thể thu hồi phê duyệt vì đã có số GCN lớn hơn ({$maxOtherGcn} > {$nnnn}) được cấp trong năm {$yr}.",
                            409
                        );
                    }
                    $gcnGroupsToSync[($maI === 'Q' ? 'SO_GCN:Q' : 'SO_GCN:ALL') . '|' . $yr] = [$maI === 'Q' ? 'SO_GCN:Q' : 'SO_GCN:ALL', $yr, $regionCond];
                }

                // Trả toàn bộ GCN chính thức trong đợt về GCN tạm
                foreach ($batchCerts as $cert) {
                    $pid = (int) $cert['product_id'];
                    $bp = $batchProdMap[$pid] ?? [];
                    $tempGcn = CertificateCodeService::generateTempGcn(
                        $pid,
                        (string) ($bp['ma_loai_hinh_s'] ?? 'A'),
                        (string) ($bp['ma_nhom_san_pham_ppp'] ?? ''),
                        (string) ($bp['ma_nguon_goc_tl'] ?? '')
                    );
                    $db->prepare(
                        'UPDATE cnhq_certificates
                         SET is_temp_gcn = 1, ma_nnnn = NULL, so_gcn = :gcn, ngay_cap_gcn = NULL, ngay_het_han_gcn = NULL
                         WHERE id = :cid'
                    )->execute([':gcn' => $tempGcn, ':cid' => (int) $cert['id']]);
                    $rolledBackGcns[] = (string) $cert['so_gcn'];
                }
            }

            // 2. Kiểm tra & thu hồi số TBP chính thức nếu chưa có số TBP lớn hơn
            $rolledBackTbp = null;
            $fnStmt = $db->prepare('SELECT id, so_thong_bao_nop_tien, is_draft FROM cnhq_fee_notices WHERE batch_id = :bid FOR UPDATE');
            $fnStmt->execute([':bid' => $batchId]);
            $fn = $fnStmt->fetch();
            if ($fn && (int) $fn['is_draft'] === 0 && !empty($fn['so_thong_bao_nop_tien'])) {
                $soTbp = (string) $fn['so_thong_bao_nop_tien'];
                if (preg_match('/^(\d+)\/(\d{4})\/BP-(MB|MN|MT|TT)$/i', $soTbp, $m) === 1) {
                    $tbpSeq = (int) $m[1];
                    $tbpYear = (int) $m[2];
                    $tbpSuffix = strtoupper($m[3]);
                    $isTestTbp = ($tbpSuffix === 'TT');
                    $tbpRegex = $isTestTbp ? '^[0-9]+/[0-9]{4}/BP-TT$' : '^[0-9]+/[0-9]{4}/BP-(MB|MN|MT)$';

                    $higherTbpStmt = $db->prepare(
                        "SELECT MAX(CAST(SUBSTRING_INDEX(so_thong_bao_nop_tien, '/', 1) AS UNSIGNED))
                         FROM cnhq_fee_notices
                         WHERE is_draft = 0 AND id <> :fid
                           AND so_thong_bao_nop_tien REGEXP :rgx
                           AND CAST(SUBSTRING_INDEX(SUBSTRING_INDEX(so_thong_bao_nop_tien, '/', 2), '/', -1) AS UNSIGNED) = :yr"
                    );
                    $higherTbpStmt->execute([':fid' => (int) $fn['id'], ':rgx' => $tbpRegex, ':yr' => $tbpYear]);
                    $maxOtherTbp = (int) ($higherTbpStmt->fetchColumn() ?: 0);
                    if ($maxOtherTbp > $tbpSeq) {
                        Response::error(
                            'HIGHER_NUMBER_ALREADY_ISSUED',
                            "Không thể thu hồi phê duyệt vì đã có số TBP lớn hơn ({$maxOtherTbp} > {$tbpSeq}) được cấp trong năm {$tbpYear}.",
                            409
                        );
                    }

                    // Trả TBP về Dự thảo và lùi bộ đếm về maxOtherTbp
                    $draftNo = (string) $dossier['so_ho_so'] . '/DT-' . $batchId;
                    $db->prepare('UPDATE cnhq_fee_notices SET is_draft = 1, so_thong_bao_nop_tien = :so WHERE id = :id')
                        ->execute([':so' => $draftNo, ':id' => (int) $fn['id']]);
                    $rolledBackTbp = $soTbp;

                    $tbpKey = $isTestTbp ? 'SO_TBP:TT' : 'SO_TBP:ALL';
                    $db->prepare('UPDATE cnhq_counters SET current_value = :v WHERE counter_key = :k AND nam = :y')
                        ->execute([':v' => $maxOtherTbp, ':k' => $tbpKey, ':y' => $tbpYear]);
                }
            }

            // Đồng bộ lùi bộ đếm GCN về giá trị lớn nhất còn lại
            foreach ($gcnGroupsToSync as [$gcnKey, $yr, $regionCond]) {
                $remMax = (int) ($db->query(
                    "SELECT COALESCE(MAX(ma_nnnn), 0) FROM cnhq_certificates WHERE is_temp_gcn = 0 AND YEAR(ngay_cap_gcn) = {$yr} AND {$regionCond}"
                )->fetchColumn() ?: 0);
                $db->prepare('UPDATE cnhq_counters SET current_value = :v WHERE counter_key = :k AND nam = :y')
                    ->execute([':v' => $remMax, ':k' => $gcnKey, ':y' => $yr]);
            }

            $db->prepare(
                "UPDATE cnhq_approval_batches
                 SET trang_thai = 'Đang xử lý',
                     ghichu_update = :gc,
                     last_edit_by_id = :uid,
                     last_edit = :uname
                 WHERE id = :bid"
            )->execute([
                ':gc' => 'Thu hồi PD: ' . $reason,
                ':uid' => $actorId > 0 ? $actorId : null,
                ':uname' => $actorName,
                ':bid' => $batchId,
            ]);
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Đang xử lý', last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, (string) $batch['trang_thai'], 'Đang xử lý', 'REVOKE_APPROVAL', $actorId, $actorName, $reason, [
                'rolled_back_gcns' => $rolledBackGcns,
                'rolled_back_tbp' => $rolledBackTbp,
            ]);
            AuditLogService::record($request, sprintf('Thu hồi phê duyệt đợt %s HS %s (trả lại %d GCN%s). Lý do: %s', $batch['batch_code'], $dossier['so_ho_so'], count($rolledBackGcns), $rolledBackTbp ? " & TBP {$rolledBackTbp}" : '', $reason), 'cnhq_approval_batches', $db);
        });

        Response::ok(['trang_thai' => 'Đang xử lý', 'message' => 'Đã thu hồi phê duyệt, trả lại số GCN/TBP chưa có số lớn hơn và chuyển về Đang xử lý.']);
    }

    public function sendPaymentNotice(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);
        $this->assertAssignedNxlOrAdmin($dossier, $request->user ?? [], 'Chuyển Chờ nộp phí');
        PolicyGuard::assertWorkflowTransition(
            (string) $batch['trang_thai'],
            ['Cấp GCN, cấp TBP', 'Không cấp GCN, cấp TBP', 'Đã phê duyệt'],
            'Chuyển Chờ nộp phí'
        );

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $actorId, $actorName): void {
            $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Chờ nộp phí', last_edit_by_id = :uid, last_edit = :uname WHERE id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Chờ nộp phí', last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, (string) $batch['trang_thai'], 'Chờ nộp phí', 'SEND_PAYMENT_NOTICE', $actorId, $actorName, 'Đã gửi Thông báo nộp tiền cho doanh nghiệp');
            AuditLogService::record($request, sprintf('Chuyển Chờ nộp phí đợt %s HS %s', $batch['batch_code'], $dossier['so_ho_so']), 'cnhq_approval_batches', $db);
        });

        Response::ok(['trang_thai' => 'Chờ nộp phí', 'message' => 'Đã chuyển đợt sang trạng thái "Chờ nộp phí".']);
    }

    public function deliverCertificate(Request $request): void
    {
        $batchId = (int) ($request->params['batchId'] ?? 0);
        $note = trim((string) $request->input('reason', ''));

        $pdo = Database::pdo();
        [$batch, $dossier] = $this->findAuthorizedBatch($pdo, $batchId, $request->user ?? []);

        $isFullCombo = (string) ($dossier['hinhthuc_combo'] ?? 'Không Combo') === 'Combo toàn phần';
        $allowed = $isFullCombo
            ? ['Cấp GCN, cấp TBP', 'Cấp GCN, không cấp TBP', 'Đã phê duyệt', 'Đã nộp phí']
            : ['Cấp GCN, không cấp TBP', 'Đã nộp phí'];
        PolicyGuard::assertWorkflowTransition((string) $batch['trang_thai'], $allowed, 'Xác nhận Đã trả GCN');

        // Bắt buộc mọi sản phẩm cap_gcn=1 trong đợt đã được gán serial phôi GCN
        $missingSerialStmt = $pdo->prepare(
            "SELECT p.ky_hieu
             FROM cnhq_products p
             LEFT JOIN cnhq_certificates c ON c.product_id = p.id
             WHERE p.batch_id = :bid AND p.cap_gcn = 1
               AND (c.so_serial_phoi_gcn IS NULL OR TRIM(c.so_serial_phoi_gcn) = '')"
        );
        $missingSerialStmt->execute([':bid' => $batchId]);
        $missing = $missingSerialStmt->fetchAll(PDO::FETCH_COLUMN);
        if (!empty($missing)) {
            Response::error(
                'MISSING_SERIAL_PHOI',
                'Chưa thể xác nhận trả GCN vì còn sản phẩm chưa gán số Serial phôi GCN: ' . implode(', ', array_slice($missing, 0, 5)),
                409
            );
        }

        $actorId = (int) ($request->user['id'] ?? 0);
        $actorName = (string) ($request->user['hoten'] ?? '');

        Database::transaction(function (PDO $db) use ($request, $batchId, $batch, $dossier, $note, $actorId, $actorName): void {
            $db->prepare("UPDATE cnhq_approval_batches SET trang_thai = 'Đã trả GCN', last_edit_by_id = :uid, last_edit = :uname WHERE id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);
            $db->prepare("UPDATE cnhq_products SET trang_thai = 'Đã trả GCN', last_edit_by_id = :uid, last_edit = :uname WHERE batch_id = :bid")
                ->execute([':uid' => $actorId > 0 ? $actorId : null, ':uname' => $actorName, ':bid' => $batchId]);

            $this->recordHistory($db, (int) $dossier['id'], $batchId, null, (string) $batch['trang_thai'], 'Đã trả GCN', 'DELIVER_GCN', $actorId, $actorName, $note !== '' ? $note : 'Đã bàn giao GCN cho doanh nghiệp');
            AuditLogService::record($request, sprintf('Xác nhận Đã trả GCN đợt %s HS %s', $batch['batch_code'], $dossier['so_ho_so']), 'cnhq_approval_batches', $db);
        });

        Response::ok(['trang_thai' => 'Đã trả GCN', 'message' => 'Đã xác nhận bàn giao Giấy chứng nhận (Đã trả GCN).']);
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
        $stmt = $pdo->prepare('SELECT * FROM cnhq_dossiers WHERE id = :id LIMIT 1');
        $stmt->execute([':id' => $dossierId]);
        $dossier = $stmt->fetch();
        if (!$dossier) {
            Response::error('NOT_FOUND', 'Không tìm thấy hồ sơ.', 404);
        }
        if (!PolicyGuard::canAccessDossier($user, $dossier)) {
            Response::error('FORBIDDEN', 'Bạn không có quyền thao tác trên hồ sơ này.', 403);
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

    /** @param array<string, mixed>|null $meta */
    private function recordHistory(
        PDO $db,
        int $dossierId,
        ?int $batchId,
        ?int $productId,
        ?string $from,
        string $to,
        string $action,
        int $actorId,
        string $actorName,
        ?string $reason = null,
        ?array $meta = null
    ): void {
        $db->prepare(
            'INSERT INTO cnhq_status_history (dossier_id, batch_id, product_id, from_status, to_status, action, actor_id, actor_name, reason, meta_json)
             VALUES (:did, :bid, :pid, :f, :t, :act, :uid, :uname, :reason, :meta)'
        )->execute([
            ':did' => $dossierId,
            ':bid' => $batchId,
            ':pid' => $productId,
            ':f' => $from,
            ':t' => $to,
            ':act' => $action,
            ':uid' => $actorId > 0 ? $actorId : null,
            ':uname' => $actorName,
            ':reason' => $reason,
            ':meta' => $meta !== null ? json_encode($meta, JSON_UNESCAPED_UNICODE) : null,
        ]);

        // Tự động ghi ý kiến xử lý vào cnhq_comments (tblykienxl) theo từng sản phẩm trong đợt (khớp VB.NET)
        $this->recordApprovalComment($db, $dossierId, $batchId, $action, $actorName, $reason, $meta);

        // Tự động phát thông báo tới các tài khoản liên quan cho mọi thay đổi trạng thái phê duyệt
        $this->dispatchApprovalNotification($db, $dossierId, $to, $action, $actorId, $actorName, $reason);
    }

    /** @param array<string, mixed>|null $meta */
    private function recordApprovalComment(
        PDO $db,
        int $dossierId,
        ?int $batchId,
        string $action,
        string $actorName,
        ?string $reason,
        ?array $meta = null
    ): void {
        if ($batchId === null || $batchId <= 0) {
            return;
        }
        $shsStmt = $db->prepare('SELECT so_ho_so FROM cnhq_dossiers WHERE id = :id LIMIT 1');
        $shsStmt->execute([':id' => $dossierId]);
        $soHoSo = (string) ($shsStmt->fetchColumn() ?: '');
        if ($soHoSo === '') {
            return;
        }

        $r = trim((string) ($reason ?? ''));
        $commentText = match ($action) {
            'SUBMIT_TDNB' => $r !== '' ? $r : 'Chuyển thẩm định nội bộ',
            'REVOKE_TDNB' => $r !== '' ? "Thu hồi gửi TĐNB: {$r}" : 'Thu hồi gửi thẩm định nội bộ',
            'REVIEW_TDNB_APPROVE' => $r !== '' ? $r : 'Nhất trí với nội dung đánh giá',
            'REVIEW_TDNB_REJECT' => $r !== '' ? $r : 'Chưa nhất trí với nội dung đánh giá',
            'SUBMIT_PDNB' => $r !== '' ? $r : 'Chuyển phê duyệt nội bộ',
            'REVOKE_PDNB' => $r !== '' ? "Thu hồi gửi PDNB: {$r}" : 'Thu hồi gửi phê duyệt nội bộ',
            'APPROVE_PDNB' => 'Chuyển thẩm định tập trung',
            'REJECT_PDNB' => "Không phê duyệt, lý do: {$r}",
            'REVOKE_TDTT' => $r !== '' ? "Thu hồi gửi TĐTT: {$r}" : 'Thu hồi gửi thẩm định tập trung',
            'APPROVE_TDTT' => trim((string) ($meta['tdtt_note'] ?? '')) !== ''
                ? ('Nhất trí. ' . trim((string) $meta['tdtt_note']))
                : 'Nhất trí',
            'REJECT_TDTT' => "Không nhất trí. {$r}",
            'REVOKE_APPROVAL' => "Thu hồi phê duyệt, lý do: {$r}",
            'SEND_PAYMENT_NOTICE' => 'Chuyển chờ nộp phí',
            'DELIVER_GCN' => $r !== '' ? $r : 'Đã trả GCN cho doanh nghiệp',
            default => '',
        };

        if ($commentText !== '') {
            CommentLogService::recordForBatch($db, $dossierId, $batchId, $soHoSo, $commentText, $actorName, null, 0);
        }
    }

    private function dispatchApprovalNotification(
        PDO $db,
        int $dossierId,
        string $toStatus,
        string $action,
        int $actorId,
        string $actorName,
        ?string $reason
    ): void {
        try {
            $dStmt = $db->prepare('SELECT id, so_ho_so, ma_i, nguoi_xu_ly_id, nguoi_tham_dinh_id FROM cnhq_dossiers WHERE id = :id LIMIT 1');
            $dStmt->execute([':id' => $dossierId]);
            $d = $dStmt->fetch();
            if (!$d) {
                return;
            }
            $soHoSo = (string) ($d['so_ho_so'] ?? ('#' . $dossierId));
            $maI = (string) ($d['ma_i'] ?? 'A');
            $nxlId = $d['nguoi_xu_ly_id'] !== null ? (int) $d['nguoi_xu_ly_id'] : 0;
            $ntdId = $d['nguoi_tham_dinh_id'] !== null ? (int) $d['nguoi_tham_dinh_id'] : 0;

            $recipients = [];
            $category = 'dossier';
            $link = "/dossiers/{$dossierId}";
            $title = "Cập nhật HS {$soHoSo}: {$toStatus}";

            switch ($action) {
                case 'SUBMIT_TDNB':
                case 'REVOKE_TDNB':
                    $recipients = [$ntdId];
                    $title = $action === 'SUBMIT_TDNB'
                        ? "Chờ thẩm định nội bộ: {$soHoSo}"
                        : "Thu hồi gửi TĐNB: {$soHoSo}";
                    break;
                case 'REVIEW_TDNB_APPROVE':
                case 'REVIEW_TDNB_REJECT':
                    $recipients = [$nxlId];
                    $title = $action === 'REVIEW_TDNB_APPROVE'
                        ? "TĐNB đã nhất trí: {$soHoSo}"
                        : "TĐNB chưa nhất trí: {$soHoSo}";
                    break;
                case 'SUBMIT_PDNB':
                case 'REVOKE_PDNB':
                    $recipients = NotificationService::findRegionLeaders($db, $maI, true);
                    $title = $action === 'SUBMIT_PDNB'
                        ? "Chờ phê duyệt nội bộ: {$soHoSo}"
                        : "Thu hồi gửi PDNB: {$soHoSo}";
                    break;
                case 'APPROVE_PDNB':
                    $recipients = array_merge(NotificationService::findTdttApprovers($db), [$nxlId]);
                    $category = 'approval';
                    $link = '/approvals';
                    $title = "Chờ thẩm định tập trung: {$soHoSo}";
                    break;
                case 'REJECT_PDNB':
                    $recipients = [$nxlId];
                    $title = "PDNB không phê duyệt: {$soHoSo}";
                    break;
                case 'REVOKE_TDTT':
                    $recipients = array_merge(NotificationService::findTdttApprovers($db), [$nxlId]);
                    $category = 'approval';
                    $title = "Thu hồi gửi TĐTT: {$soHoSo}";
                    break;
                case 'APPROVE_TDTT':
                case 'REJECT_TDTT':
                case 'REVOKE_APPROVAL':
                    $recipients = array_merge([$nxlId], NotificationService::findRegionLeaders($db, $maI, true));
                    $title = match ($action) {
                        'APPROVE_TDTT' => "TĐTT đã phê duyệt & cấp số: {$soHoSo}",
                        'REJECT_TDTT' => "TĐTT không nhất trí: {$soHoSo}",
                        default => "Thu hồi phê duyệt cấp số: {$soHoSo}",
                    };
                    break;
                default:
                    $recipients = [$nxlId];
                    break;
            }

            $msg = "{$actorName} chuyển trạng thái sang \"{$toStatus}\"" . ($reason ? ". {$reason}" : '.');
            NotificationService::notifyUsers(
                $db,
                $recipients,
                $action,
                $title,
                $msg,
                $dossierId,
                $soHoSo,
                $link,
                $category,
                $actorId,
                $actorName
            );
        } catch (\Throwable) {
        }
    }

    /**
     * Tự động tính toán biểu phí cho đợt bằng FeeCalculatorService và lưu vào cnhq_fee_notices + cnhq_fee_notice_items.
     *
     * @param array<string, mixed> $dossier
     * @return array<string, mixed>
     */
    private function populateFeeNoticeFromCalculator(PDO $db, int $feeNoticeId, array $dossier, int $batchId): array
    {
        $pStmt = $db->prepare('SELECT * FROM cnhq_products WHERE batch_id = :bid ORDER BY stt ASC, id ASC');
        $pStmt->execute([':bid' => $batchId]);
        $products = $this->hydrateProductsForFee($db, $pStmt->fetchAll(), false);

        try {
            $calc = FeeCalculatorService::calculate($db, $dossier, $products);
        } catch (\DomainException $e) {
            Response::error('MISSING_ENTERPRISE_QUYMO', $e->getMessage(), 422);
        }

        $db->prepare(
            'UPDATE cnhq_fee_notices
             SET tong_truoc_vat = :sub, vat_rate = :vr, tien_vat = :vat, tong_sau_vat = :tot
             WHERE id = :id'
        )->execute([
            ':sub' => $calc['subtotal'],
            ':vr' => $calc['vat_rate'],
            ':vat' => $calc['vat_amount'],
            ':tot' => $calc['total_after_vat'],
            ':id' => $feeNoticeId,
        ]);

        $db->prepare('DELETE FROM cnhq_fee_notice_items WHERE fee_notice_id = :fid')->execute([':fid' => $feeNoticeId]);
        $ins = $db->prepare(
            'INSERT INTO cnhq_fee_notice_items (fee_notice_id, is_active, stt, loaiphi, dongia, soluong, thanhtien, ghichu)
             VALUES (:fid, :act, :stt, :lp, :dg, :sl, :tt, :gc)'
        );
        foreach ($calc['items'] as $it) {
            $ins->execute([
                ':fid' => $feeNoticeId,
                ':act' => !empty($it['is_active']) ? 1 : 0,
                ':stt' => (string) ($it['stt'] ?? ''),
                ':lp' => (string) ($it['loaiphi'] ?? ''),
                ':dg' => $it['dongia'] !== null ? (float) $it['dongia'] : null,
                ':sl' => $it['soluong'] !== null ? (float) $it['soluong'] : null,
                ':tt' => $it['thanhtien'] !== null ? (float) $it['thanhtien'] : null,
                ':gc' => (string) ($it['ghichu'] ?? '') !== '' ? (string) $it['ghichu'] : null,
            ]);
        }

        return $calc;
    }

    /**
     * @param array<int, array<string, mixed>> $products
     * @return array<int, array<string, mixed>>
     */
    private function hydrateProductsForFee(PDO $db, array $products, bool $forceCapTbp): array
    {
        if (empty($products)) {
            return [];
        }
        $pids = array_map(static fn (array $r): int => (int) $r['id'], $products);
        $in = implode(',', array_fill(0, count($pids), '?'));

        $qMap = [];
        $sQ = $db->prepare("SELECT * FROM cnhq_product_qcvns WHERE product_id IN ({$in}) ORDER BY sort_order ASC");
        $sQ->execute($pids);
        foreach ($sQ->fetchAll() as $r) {
            $qMap[(int) $r['product_id']][] = $r;
        }

        $fMap = [];
        $sF = $db->prepare("SELECT * FROM cnhq_product_factories WHERE product_id IN ({$in}) ORDER BY sort_order ASC");
        $sF->execute($pids);
        foreach ($sF->fetchAll() as $r) {
            $fMap[(int) $r['product_id']][] = $r;
        }

        $lMap = [];
        $sL = $db->prepare("SELECT * FROM cnhq_product_pt7_lots WHERE product_id IN ({$in})");
        $sL->execute($pids);
        foreach ($sL->fetchAll() as $r) {
            $lMap[(int) $r['product_id']] = $r;
        }

        foreach ($products as &$p) {
            $pid = (int) $p['id'];
            $p['cap_tbp'] = $forceCapTbp ? true : (bool) $p['cap_tbp'];
            $p['qcvns'] = $qMap[$pid] ?? [];
            $p['factories'] = $fMap[$pid] ?? [];
            $p['pt7_lot'] = $lMap[$pid] ?? null;
        }
        unset($p);

        return $products;
    }

    /**
     * Lưu các dòng phí do NXL xác nhận/chỉnh sửa ngay trong trang kiểm tra phí trước khi chuyển TĐNB.
     *
     * @param array<int, array<string, mixed>> $items
     */
    private function saveCustomFeeNoticeItems(PDO $db, int $feeNoticeId, array $items, float $vatRate): void
    {
        $subtotal = 0.0;
        $db->prepare('DELETE FROM cnhq_fee_notice_items WHERE fee_notice_id = :fid')->execute([':fid' => $feeNoticeId]);
        $ins = $db->prepare(
            'INSERT INTO cnhq_fee_notice_items (fee_notice_id, is_active, stt, loaiphi, dongia, soluong, thanhtien, ghichu)
             VALUES (:fid, :act, :stt, :lp, :dg, :sl, :tt, :gc)'
        );
        foreach ($items as $it) {
            if (!is_array($it)) {
                continue;
            }
            $isActive = !isset($it['is_active']) || (bool) $it['is_active'];
            $isHeader = ($it['dongia'] === null && $it['soluong'] === null);
            $dg = $isHeader ? null : (float) ($it['dongia'] ?? 0);
            $sl = $isHeader ? null : (float) ($it['soluong'] ?? 0);
            $tt = $isHeader ? null : round($dg * $sl, 0);
            if ($isActive && $tt !== null) {
                $subtotal += $tt;
            }
            $ins->execute([
                ':fid' => $feeNoticeId,
                ':act' => $isActive ? 1 : 0,
                ':stt' => (string) ($it['stt'] ?? ''),
                ':lp' => (string) ($it['loaiphi'] ?? ''),
                ':dg' => $dg,
                ':sl' => $sl,
                ':tt' => $tt,
                ':gc' => trim((string) ($it['ghichu'] ?? '')) !== '' ? trim((string) ($it['ghichu']) ) : null,
            ]);
        }
        $subtotal = round($subtotal, 0);
        $vatAmount = round($subtotal * ($vatRate / 100.0), 0);
        $totalAfter = $subtotal + $vatAmount;

        $db->prepare(
            'UPDATE cnhq_fee_notices SET tong_truoc_vat = :sub, vat_rate = :vr, tien_vat = :vat, tong_sau_vat = :tot WHERE id = :id'
        )->execute([
            ':sub' => $subtotal,
            ':vr' => $vatRate,
            ':vat' => $vatAmount,
            ':tot' => $totalAfter,
            ':id' => $feeNoticeId,
        ]);
    }

    /**
     * Bắt buộc tick xác nhận đã kiểm tra phí (fee_confirmed = true) nếu đợt có cấp TBP.
     *
     * @param array<string, mixed> $dossier
     */
    private function assertFeeConfirmedIfNeeded(PDO $pdo, int $batchId, array $dossier, Request $request, string $stepLabel): void
    {
        if (trim((string) ($dossier['hinhthuc_combo'] ?? 'Không Combo')) === 'Combo toàn phần') {
            return;
        }
        $stmt = $pdo->prepare('SELECT id FROM cnhq_fee_notices WHERE batch_id = :bid LIMIT 1');
        $stmt->execute([':bid' => $batchId]);
        if (!$stmt->fetchColumn()) {
            return;
        }
        $confirmed = filter_var($request->input('fee_confirmed', false), FILTER_VALIDATE_BOOLEAN);
        if (!$confirmed) {
            Response::error(
                'FEE_CONFIRMATION_REQUIRED',
                "Vui lòng xem bảng tính phí và tick xác nhận đã kiểm tra phí trước khi thực hiện \"{$stepLabel}\".",
                422
            );
        }
    }

    /**
     * @param array<string, mixed> $dossier
     * @param array<string, mixed> $user
     */
    private function assertAssignedNxlOrAdmin(array $dossier, array $user, string $actionLabel): void
    {
        if (in_array('SUPER_ADMIN', (array) ($user['roles'] ?? []), true)) {
            return;
        }
        $uid = (int) ($user['id'] ?? 0);
        $hoten = mb_strtolower(trim((string) ($user['hoten'] ?? '')), 'UTF-8');
        $nxlId = (int) ($dossier['nguoi_xu_ly_id'] ?? 0);
        $nxlName = mb_strtolower(trim((string) ($dossier['nguoi_xu_ly'] ?? '')), 'UTF-8');
        $isAssigned = ($nxlId > 0 && $nxlId === $uid) || ($nxlName !== '' && $hoten !== '' && $nxlName === $hoten);
        if (!$isAssigned) {
            Response::error('FORBIDDEN', "Chỉ Người xử lý (NXL) được phân công hồ sơ này mới được thực hiện \"{$actionLabel}\".", 403);
        }
    }

    /**
     * @param array<string, mixed> $dossier
     * @param array<string, mixed> $user
     */
    private function assertAssignedNtdOrAdmin(array $dossier, array $user, string $actionLabel): void
    {
        if (in_array('SUPER_ADMIN', (array) ($user['roles'] ?? []), true)) {
            return;
        }
        $uid = (int) ($user['id'] ?? 0);
        $hoten = mb_strtolower(trim((string) ($user['hoten'] ?? '')), 'UTF-8');
        $ntdId = (int) ($dossier['nguoi_tham_dinh_id'] ?? 0);
        $ntdName = mb_strtolower(trim((string) ($dossier['nguoi_tham_dinh'] ?? '')), 'UTF-8');
        $isAssigned = ($ntdId > 0 && $ntdId === $uid) || ($ntdName !== '' && $hoten !== '' && $ntdName === $hoten);
        if (!$isAssigned) {
            Response::error('FORBIDDEN', "Chỉ Cán bộ thẩm định nội bộ (NTĐ) được phân công hồ sơ này mới được thực hiện \"{$actionLabel}\".", 403);
        }
    }

    private function isValidDate(string $val): bool
    {
        $dt = \DateTimeImmutable::createFromFormat('!Y-m-d', $val);
        return $dt instanceof \DateTimeImmutable && $dt->format('Y-m-d') === $val;
    }
}
