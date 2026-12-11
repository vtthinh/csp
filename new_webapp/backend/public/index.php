<?php
declare(strict_types=1);

use App\Controllers\Admin\AuditLogController;
use App\Controllers\Admin\CutoverController;
use App\Controllers\Admin\HolidayController;
use App\Controllers\Admin\RbacController;
use App\Controllers\Admin\SettingsController;
use App\Controllers\Admin\UserController;
use App\Controllers\ApprovalController;
use App\Controllers\AuthController;
use App\Controllers\BillingController;
use App\Controllers\DossierController;
use App\Controllers\DashboardController;
use App\Controllers\DelegationController;
use App\Controllers\FeedbackController;
use App\Controllers\NotificationController;
use App\Controllers\PortalAuthController;
use App\Controllers\PortalDossierController;
use App\Controllers\ReportController;
use App\Controllers\SearchController;
use App\Controllers\WorkflowController;
use App\Controllers\Catalog\EnterpriseController;
use App\Controllers\Catalog\IsoController;
use App\Controllers\Catalog\LabController;
use App\Controllers\Catalog\ManufacturerController;
use App\Controllers\Catalog\ProductCatalogController;
use App\Controllers\Catalog\QcvnController;
use App\Controllers\Catalog\SerialGcnController;
use App\Controllers\HealthController;
use App\Core\Autoloader;
use App\Core\Config;
use App\Core\Request;
use App\Core\Response;
use App\Core\Router;
use App\Middleware\AuthMiddleware;
use App\Middleware\CorsMiddleware;
use App\Middleware\CsrfMiddleware;
use App\Middleware\PermissionMiddleware;
use App\Middleware\PortalAuthMiddleware;

require_once __DIR__ . '/../src/Core/Autoloader.php';
Autoloader::register(__DIR__ . '/../src');

$config = require __DIR__ . '/../config/app.php';
Config::load($config);

date_default_timezone_set((string) Config::get('app.timezone', 'Asia/Ho_Chi_Minh'));
// Không in warning/deprecated dạng HTML làm hỏng JSON API response
@ini_set('display_errors', '0');

// Xử lý CORS & Preflight OPTIONS trước tiên
CorsMiddleware::handle();

// Xử lý ngoại lệ toàn cục trả JSON nhất quán
set_exception_handler(static function (Throwable $e): void {
    $debug = (bool) Config::get('app.debug', false);
    $logDir = __DIR__ . '/../storage/logs';
    if (is_dir($logDir) && is_writable($logDir)) {
        $line = sprintf("[%s] %s in %s:%d\n", date('Y-m-d H:i:s'), $e->getMessage(), $e->getFile(), $e->getLine());
        @file_put_contents($logDir . '/error-' . date('Y-m-d') . '.log', $line, FILE_APPEND);
    }

    Response::error(
        'INTERNAL_SERVER_ERROR',
        $debug ? ($e->getMessage() . ' (' . basename($e->getFile()) . ':' . $e->getLine() . ')') : 'Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.',
        500
    );
});

// Chặn Fatal Error PHP trả về HTML 200 khiến Frontend đọc JSON bị null
register_shutdown_function(static function (): void {
    $err = error_get_last();
    if ($err === null || !in_array($err['type'], [E_ERROR, E_PARSE, E_CORE_ERROR, E_COMPILE_ERROR], true)) {
        return;
    }
    $logDir = __DIR__ . '/../storage/logs';
    if (is_dir($logDir) && is_writable($logDir)) {
        $line = sprintf("[%s] FATAL: %s in %s:%d\n", date('Y-m-d H:i:s'), $err['message'], $err['file'], $err['line']);
        @file_put_contents($logDir . '/error-' . date('Y-m-d') . '.log', $line, FILE_APPEND);
    }
    if (!headers_sent()) {
        $debug = (bool) Config::get('app.debug', false);
        if (http_response_code() === 200) {
            @http_response_code(500);
        }
        header('Content-Type: application/json; charset=utf-8');
        $msg = $debug
            ? sprintf('%s (%s:%d)', $err['message'], basename($err['file']), $err['line'])
            : 'Lỗi thực thi máy chủ PHP (Fatal Error).';
        echo json_encode([
            'success' => false,
            'error' => ['code' => 'PHP_FATAL_ERROR', 'message' => $msg],
        ], JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES | JSON_INVALID_UTF8_SUBSTITUTE);
    }
});

$router = new Router();

// ===== Middlewares =====
$auth = AuthMiddleware::handle();
$csrf = CsrfMiddleware::handle();
$perm = static fn (string|array $p, bool $all = false): callable => PermissionMiddleware::require($p, $all);

// ===== Public endpoints =====
$healthController = new HealthController();
$authController = new AuthController();

$router->get('/health', [$healthController, 'check']);
$router->post('/auth/login', [$authController, 'login']);

// ===== Auth (Protected) =====
$router->get('/auth/me', [$authController, 'me'], [$auth]);
$router->post('/auth/logout', [$authController, 'logout'], [$auth, $csrf]);
$router->post('/auth/keep-alive', [$authController, 'keepAlive'], [$auth, $csrf]);
$router->post('/auth/change-password', [$authController, 'changePassword'], [$auth, $csrf]);
$router->get('/auth/2fa/status', [$authController, 'get2faStatus'], [$auth]);
$router->post('/auth/2fa/setup', [$authController, 'setup2fa'], [$auth, $csrf]);
$router->post('/auth/2fa/enable', [$authController, 'enable2fa'], [$auth, $csrf]);
$router->post('/auth/2fa/disable', [$authController, 'disable2fa'], [$auth, $csrf]);
$router->post('/auth/2fa/sync-clock', [$authController, 'sync2faClock'], [$auth, $csrf]);

// ===== Thông báo (Notifications) =====
$notifCtrl = new NotificationController();
$router->get('/notifications', [$notifCtrl, 'index'], [$auth]);
$router->post('/notifications/{id}/read', [$notifCtrl, 'markRead'], [$auth, $csrf]);
$router->post('/notifications/read-all', [$notifCtrl, 'markAllRead'], [$auth, $csrf]);

// ===== Ủy quyền / Trao quyền tạm thời (< 30 ngày) =====
$delegCtrl = new DelegationController();
$router->get('/delegations', [$delegCtrl, 'index'], [$auth]);
$router->post('/delegations', [$delegCtrl, 'store'], [$auth, $csrf]);
$router->post('/delegations/{id}/return', [$delegCtrl, 'returnDelegation'], [$auth, $csrf]);
$router->post('/delegations/{id}/revoke', [$delegCtrl, 'revokeDelegation'], [$auth, $csrf]);

// ===== Dashboard Tổng quan (1 API tổng hợp, tự lọc theo Data Scope & quyền tài chính) =====
$dashCtrl = new DashboardController();
$router->get('/dashboard/overview', [$dashCtrl, 'overview'], [$auth]);

// ===== Giai đoạn 2: Hồ sơ, Tiếp nhận, Chi tiết 1-N, Phiếu nhận & Tra cứu 55 trường =====
$dossierCtrl = new DossierController();
$router->get('/dossiers/status-counts', [$dossierCtrl, 'statusCounts'], [$auth, $perm('dossier.view')]);
$router->get('/dossiers/intake-options', [$dossierCtrl, 'intakeOptions'], [$auth, $perm(['dossier.view', 'dossier.create'])]);
$router->get('/dossiers', [$dossierCtrl, 'index'], [$auth, $perm('dossier.view')]);
$router->post('/dossiers', [$dossierCtrl, 'store'], [$auth, $csrf, $perm('dossier.create')]);
$router->get('/dossiers/import-excel/template', [$dossierCtrl, 'importExcelTemplate'], [$auth, $perm('dossier.create')]);
$router->post('/dossiers/import-excel/parse-file', [$dossierCtrl, 'parseImportFile'], [$auth, $csrf, $perm('dossier.create')]);
$router->post('/dossiers/import-excel', [$dossierCtrl, 'importExcel'], [$auth, $csrf, $perm('dossier.create')]);
$router->get('/dossiers/{id}', [$dossierCtrl, 'show'], [$auth, $perm('dossier.view')]);
$router->put('/dossiers/{id}', [$dossierCtrl, 'update'], [$auth, $csrf, $perm('dossier.edit_detail')]);
$router->delete('/dossiers/{id}', [$dossierCtrl, 'destroy'], [$auth, $csrf, $perm('dossier.delete')]);
$router->post('/dossiers/{id}/receive', [$dossierCtrl, 'receive'], [$auth, $csrf, $perm('dossier.receive')]);
$router->post('/dossiers/{id}/return-online', [$dossierCtrl, 'returnOnlineToCustomer'], [$auth, $csrf, $perm('dossier.receive')]);
$router->get('/dossiers/{id}/attachments/{attId}/download', [$dossierCtrl, 'downloadAttachment'], [$auth, $perm('dossier.view')]);
$router->patch('/dossiers/{id}/combo', [$dossierCtrl, 'setCombo'], [$auth, $csrf, $perm(['dossier.set_combo', 'dossier.receive', 'dossier.create'])]);
$router->post('/dossiers/{id}/products', [$dossierCtrl, 'storeProduct'], [$auth, $csrf, $perm(['dossier.create', 'dossier.edit_detail'])]);
$router->put('/dossiers/{id}/products/{productId}', [$dossierCtrl, 'updateProduct'], [$auth, $csrf, $perm('dossier.edit_detail')]);
$router->post('/dossiers/{id}/products/{productId}/copy', [$dossierCtrl, 'copyProduct'], [$auth, $csrf, $perm('dossier.edit_detail')]);
$router->delete('/dossiers/{id}/products/{productId}', [$dossierCtrl, 'destroyProduct'], [$auth, $csrf, $perm('dossier.edit_detail')]);
$router->post('/dossiers/{id}/recalculate-codes', [$dossierCtrl, 'recalculateCodes'], [$auth, $csrf, $perm('dossier.edit_detail')]);
$router->get('/dossiers/{id}/exports/receipt', [$dossierCtrl, 'exportReceipt'], [$auth, $perm('dossier.export_receipt')]);
$router->get('/dossiers/{id}/qr-codes', [$dossierCtrl, 'qrCodes'], [$auth, $perm('dossier.view')]);
$router->post('/dossiers/{id}/comments', [$dossierCtrl, 'storeComment'], [$auth, $csrf, $perm(['comment.internal.create', 'comment.external.create'])]);
$router->put('/dossiers/{id}/comments/{commentId}', [$dossierCtrl, 'updateComment'], [$auth, $csrf, $perm(['comment.internal.edit', 'comment.external.edit'])]);
$router->delete('/dossiers/{id}/comments/{commentId}', [$dossierCtrl, 'destroyComment'], [$auth, $csrf, $perm(['comment.internal.delete', 'comment.external.delete'])]);

$searchCtrl = new SearchController();
$router->get('/search/dossiers', [$searchCtrl, 'dossiers'], [$auth, $perm('search.view')]);
$router->get('/search/dossiers/export-55', [$searchCtrl, 'export55Fields'], [$auth, $perm('search.export_55')]);

// ===== Giai đoạn 3: Workflow xử lý, Phân công, Gia hạn, Luân chuyển, Đánh giá, Lấy mẫu PT7 & Phê duyệt TĐTT =====
$wfCtrl = new WorkflowController();
$router->get('/workflow/workload', [$wfCtrl, 'workload'], [$auth, $perm('dossier.assign')]);
$router->post('/dossiers/{id}/assign', [$wfCtrl, 'assign'], [$auth, $csrf, $perm('dossier.assign')]);
$router->post('/dossiers/{id}/deadline/request', [$wfCtrl, 'requestDeadline'], [$auth, $csrf, $perm('deadline.request')]);
$router->post('/dossiers/{id}/deadline/decision', [$wfCtrl, 'decideDeadline'], [$auth, $csrf, $perm('deadline.approve')]);
$router->get('/workflow/transfers', [$wfCtrl, 'listTransfers'], [$auth, $perm(['transfer.request', 'transfer.approve'])]);
$router->post('/dossiers/{id}/transfer/request', [$wfCtrl, 'requestTransfer'], [$auth, $csrf, $perm('transfer.request')]);
$router->post('/dossiers/{id}/transfer/decision', [$wfCtrl, 'decideTransfer'], [$auth, $csrf, $perm('transfer.approve')]);
$router->get('/dossiers/{id}/evaluation', [$wfCtrl, 'getEvaluation'], [$auth, $perm(['evaluation.manage', 'dossier.view'])]);
$router->put('/dossiers/{id}/evaluation', [$wfCtrl, 'saveEvaluation'], [$auth, $csrf, $perm('evaluation.manage')]);
$router->get('/dossiers/{id}/exports/evaluation/{docType}', [$wfCtrl, 'exportEvaluationDoc'], [$auth, $perm('evaluation.manage')]);
$router->get('/dossiers/{id}/sampling-pt7', [$wfCtrl, 'getSamplingPt7'], [$auth, $perm(['sampling.manage', 'dossier.view'])]);
$router->put('/dossiers/{id}/sampling-pt7', [$wfCtrl, 'saveSamplingPt7'], [$auth, $csrf, $perm('sampling.manage')]);
$router->get('/dossiers/{id}/exports/sampling/{docType}', [$wfCtrl, 'exportSamplingDoc'], [$auth, $perm('sampling.manage')]);
$router->get('/dossiers/{id}/exports/pdg', [$wfCtrl, 'exportPdg'], [$auth, $perm('dossier.export_pdg')]);
$router->get('/dossiers/{id}/exports/dxpd', [$wfCtrl, 'exportDxpd'], [$auth, $perm('dossier.export_pdg')]);
$router->post('/dossiers/{id}/stop', [$wfCtrl, 'stopDossier'], [$auth, $csrf, $perm(['dossier.stop', 'dossier.edit_detail'])]);
$router->post('/dossiers/{id}/stop/decision', [$wfCtrl, 'decideStop'], [$auth, $csrf]);
$router->post('/dossiers/{id}/resume', [$wfCtrl, 'resumeDossier'], [$auth, $csrf, $perm(['dossier.resume', 'dossier.edit_detail'])]);
$router->post('/dossiers/{id}/resume/decision', [$wfCtrl, 'decideResume'], [$auth, $csrf]);

$appCtrl = new ApprovalController();
$router->post('/dossiers/{id}/batches/preview-fee', [$appCtrl, 'previewSubmitFee'], [$auth, $csrf, $perm('batch.submit_tdnb')]);
$router->post('/dossiers/{id}/batches/submit-tdnb', [$appCtrl, 'submitTdnb'], [$auth, $csrf, $perm('batch.submit_tdnb')]);
$router->post('/batches/{batchId}/revoke-tdnb', [$appCtrl, 'revokeTdnb'], [$auth, $csrf, $perm('batch.submit_tdnb')]);
$router->post('/batches/{batchId}/open', [$appCtrl, 'openBatch'], [$auth, $csrf]);
$router->post('/batches/{batchId}/review-tdnb', [$appCtrl, 'reviewTdnb'], [$auth, $csrf, $perm('batch.review_tdnb')]);
$router->post('/batches/{batchId}/submit-pdnb', [$appCtrl, 'submitPdnb'], [$auth, $csrf, $perm('batch.submit_pdnb')]);
$router->post('/batches/{batchId}/revoke-pdnb', [$appCtrl, 'revokePdnb'], [$auth, $csrf, $perm('batch.revoke_pdnb')]);
$router->post('/batches/{batchId}/approve-pdnb', [$appCtrl, 'approvePdnb'], [$auth, $csrf, $perm('batch.approve_pdnb')]);
$router->post('/batches/{batchId}/revoke-tdtt', [$appCtrl, 'revokeTdtt'], [$auth, $csrf, $perm('batch.revoke_tdtt')]);
$router->get('/approvals/tdtt-queue', [$appCtrl, 'tdttQueue'], [$auth, $perm(['batch.approve_tdtt', 'batch.revoke_approval'])]);
$router->post('/batches/{batchId}/approve-tdtt', [$appCtrl, 'approveTdtt'], [$auth, $csrf, $perm('batch.approve_tdtt')]);
$router->post('/batches/{batchId}/revoke-approval', [$appCtrl, 'revokeApproval'], [$auth, $csrf, $perm('batch.revoke_approval')]);
$router->post('/batches/{batchId}/send-payment-notice', [$appCtrl, 'sendPaymentNotice'], [$auth, $csrf, $perm('fee.send_payment_notice')]);
$router->post('/batches/{batchId}/deliver-certificate', [$appCtrl, 'deliverCertificate'], [$auth, $csrf, $perm('certificate.deliver')]);

// ===== Giai đoạn 4: Báo giá, Thông báo phí, Hóa đơn, Xuất GCN & Báo cáo =====
$billCtrl = new BillingController();
$router->post('/dossiers/{id}/quote/preview', [$billCtrl, 'previewQuote'], [$auth, $csrf, $perm('quote.export')]);
$router->get('/dossiers/{id}/quote/export', [$billCtrl, 'exportQuote'], [$auth, $perm('quote.export')]);
$router->get('/batches/{batchId}/fee-notice', [$billCtrl, 'getFeeNotice'], [$auth, $perm('fee.view')]);
$router->post('/batches/{batchId}/fee-notice/recalculate', [$billCtrl, 'recalculateFeeNotice'], [$auth, $csrf, $perm('fee.edit')]);
$router->put('/batches/{batchId}/fee-notice', [$billCtrl, 'updateFeeNotice'], [$auth, $csrf, $perm('fee.edit')]);
$router->get('/batches/{batchId}/fee-notice/export', [$billCtrl, 'exportFeeNotice'], [$auth, $perm('fee.export')]);
$router->get('/certificates/{productId}/export', [$billCtrl, 'exportCertificate'], [$auth, $perm('certificate.export')]);
$router->get('/dossiers/{id}/certificates/export-zip', [$billCtrl, 'exportDossierCertificatesZip'], [$auth, $perm('certificate.export')]);
$router->get('/invoices', [$billCtrl, 'listInvoices'], [$auth, $perm('invoice.confirm_paid')]);
$router->post('/invoices/confirm-paid', [$billCtrl, 'confirmPaid'], [$auth, $csrf, $perm('invoice.confirm_paid')]);

$repCtrl = new ReportController();
$router->get('/reports/accounting/summary', [$repCtrl, 'accountingSummary'], [$auth, $perm('report.accounting')]);
$router->get('/reports/accounting/invoices-excel', [$repCtrl, 'exportInvoicesExcel'], [$auth, $perm('report.accounting')]);
$router->get('/reports/accounting/fee-tracking-excel', [$repCtrl, 'exportFeeTrackingExcel'], [$auth, $perm('report.accounting')]);
$router->get('/reports/pending-gcn', [$repCtrl, 'pendingGcn'], [$auth, $perm(['report.pending_gcn', 'report.accounting'])]);
$router->get('/reports/pending-gcn/export', [$repCtrl, 'exportPendingGcnExcel'], [$auth, $perm('report.pending_gcn')]);
$router->get('/reports/export-pcn', [$repCtrl, 'exportPcnExcel'], [$auth, $perm('report.export_pcn')]);
$router->get('/reports/sequence-gaps', [$repCtrl, 'sequenceGaps'], [$auth, $perm('report.sequence_gaps')]);

// ===== Admin: Cán bộ, RBAC, Cấu hình, Ngày lễ, Nhật ký =====
$userCtrl = new UserController();
$router->get('/admin/users', [$userCtrl, 'index'], [$auth, $perm(['system.user.manage', 'system.rbac.manage'])]);
$router->post('/admin/users', [$userCtrl, 'store'], [$auth, $csrf, $perm('system.user.manage')]);
$router->put('/admin/users/{id}', [$userCtrl, 'update'], [$auth, $csrf, $perm('system.user.manage')]);
$router->delete('/admin/users/{id}', [$userCtrl, 'destroy'], [$auth, $csrf, $perm('system.user.manage')]);
$router->post('/admin/users/{id}/reset-password', [$userCtrl, 'resetPassword'], [$auth, $csrf, $perm('system.user.manage')]);
$router->post('/admin/users/{id}/reset-2fa', [$userCtrl, 'reset2fa'], [$auth, $csrf, $perm('system.user.manage')]);
$router->post('/admin/users/{id}/unlock', [$userCtrl, 'unlock'], [$auth, $csrf, $perm('system.user.manage')]);
$router->post('/admin/users/transfer-super-admin', [$userCtrl, 'transferSuperAdmin'], [$auth, $csrf, $perm('system.user.manage')]);

$rbacCtrl = new RbacController();
$router->get('/admin/rbac/overview', [$rbacCtrl, 'overview'], [$auth, $perm('system.rbac.manage')]);
$router->put('/admin/rbac/roles/{roleId}/permissions', [$rbacCtrl, 'updateRolePermissions'], [$auth, $csrf, $perm('system.rbac.manage')]);
$router->post('/admin/rbac/roles/{roleId}/2fa', [$rbacCtrl, 'toggleRole2fa'], [$auth, $csrf, $perm('system.rbac.manage')]);
$router->put('/admin/rbac/users/{canboId}/overrides', [$rbacCtrl, 'updateUserOverrides'], [$auth, $csrf, $perm('system.rbac.manage')]);
$router->post('/admin/rbac/sync-from-legacy', [$rbacCtrl, 'syncFromLegacy'], [$auth, $csrf, $perm('system.rbac.manage')]);

$settingsCtrl = new SettingsController();
$router->get('/admin/settings', [$settingsCtrl, 'index'], [$auth, $perm('system.config.manage')]);
$router->put('/admin/settings', [$settingsCtrl, 'update'], [$auth, $csrf, $perm('system.config.manage')]);
$router->post('/admin/settings/test-nas', [$settingsCtrl, 'testNasConnection'], [$auth, $csrf, $perm('system.config.manage')]);
$router->post('/admin/settings/test-email', [$settingsCtrl, 'testEmail'], [$auth, $csrf, $perm('system.config.manage')]);

$holidayCtrl = new HolidayController();
$router->get('/admin/holidays', [$holidayCtrl, 'index'], [$auth, $perm('system.holiday.view')]);
$router->post('/admin/holidays', [$holidayCtrl, 'store'], [$auth, $csrf, $perm('system.holiday.manage')]);
$router->post('/admin/holidays/seed-year', [$holidayCtrl, 'seedYear'], [$auth, $csrf, $perm('system.holiday.manage')]);
$router->put('/admin/holidays/{id}', [$holidayCtrl, 'update'], [$auth, $csrf, $perm('system.holiday.manage')]);
$router->delete('/admin/holidays/{id}', [$holidayCtrl, 'destroy'], [$auth, $csrf, $perm('system.holiday.manage')]);

$auditCtrl = new AuditLogController();
$router->get('/admin/audit-logs', [$auditCtrl, 'index'], [$auth, $perm('system.audit_log.view')]);

$cutoverCtrl = new CutoverController();
$router->get('/admin/cutover/reconcile', [$cutoverCtrl, 'reconcile'], [$auth, $perm('system.config.manage')]);
$router->post('/admin/cutover/sync-counters', [$cutoverCtrl, 'syncCounters'], [$auth, $csrf, $perm('system.config.manage')]);
$router->get('/admin/templates', [$cutoverCtrl, 'listTemplates'], [$auth, $perm('system.config.manage')]);
$router->post('/admin/templates/{key}', [$cutoverCtrl, 'uploadTemplate'], [$auth, $csrf, $perm('system.config.manage')]);
$router->get('/admin/templates/{key}', [$cutoverCtrl, 'downloadTemplate'], [$auth, $perm('system.config.manage')]);
$router->delete('/admin/templates/{key}', [$cutoverCtrl, 'deleteTemplate'], [$auth, $csrf, $perm('system.config.manage')]);

// ===== Catalog 1: Doanh nghiệp 3 cấp (tbldn1 -> tbldn2 -> tbldn3) & Cấp CODE =====
$dnCtrl = new EnterpriseController();
$router->get('/catalogs/enterprises', [$dnCtrl, 'index'], [$auth, $perm('catalog.dn.view')]);
$router->post('/catalogs/enterprises', [$dnCtrl, 'store'], [$auth, $csrf, $perm('catalog.dn.create')]);
$router->put('/catalogs/enterprises/{id}', [$dnCtrl, 'update'], [$auth, $csrf, $perm('catalog.dn.edit')]);
$router->delete('/catalogs/enterprises/{id}', [$dnCtrl, 'destroy'], [$auth, $csrf, $perm('catalog.dn.delete')]);
$router->post('/catalogs/enterprises/{id}/approve', [$dnCtrl, 'approve'], [$auth, $csrf, $perm('catalog.dn.approve')]);
$router->post('/catalogs/enterprises/{id}/request-code', [$dnCtrl, 'requestCode'], [$auth, $csrf, $perm('catalog.dn.request_code')]);
$router->get('/catalogs/enterprises/{id}/code-preview', [$dnCtrl, 'previewCode'], [$auth, $perm('catalog.dn.issue_code')]);
$router->post('/catalogs/enterprises/{id}/code', [$dnCtrl, 'issueOrUpdateCode'], [$auth, $csrf, $perm('catalog.dn.issue_code')]);
$router->delete('/catalogs/enterprises/{id}/code', [$dnCtrl, 'deleteCode'], [$auth, $csrf, $perm('catalog.dn.issue_code')]);
$router->post('/catalogs/enterprises/{id}/portal-account', [$dnCtrl, 'assignPortalAccount'], [$auth, $csrf, $perm(['catalog.dn.edit', 'system.user.manage'])]);

// ===== Cổng Khách hàng Nộp hồ sơ Online (/portal/*) =====
$portalAuth = PortalAuthMiddleware::handle();
$portalCsrf = PortalAuthMiddleware::csrf();
$portalAuthCtrl = new PortalAuthController();
$portalDossierCtrl = new PortalDossierController();

$router->post('/portal/auth/login', [$portalAuthCtrl, 'login']);
$router->get('/portal/auth/me', [$portalAuthCtrl, 'me'], [$portalAuth]);
$router->post('/portal/auth/change-password', [$portalAuthCtrl, 'changePassword'], [$portalAuth, $portalCsrf]);
$router->post('/portal/auth/logout', [$portalAuthCtrl, 'logout'], [$portalAuth, $portalCsrf]);

$router->get('/portal/dossiers/bootstrap', [$portalDossierCtrl, 'bootstrap'], [$portalAuth]);
$router->get('/portal/dossiers/input-template', [$portalDossierCtrl, 'inputTemplate'], [$portalAuth]);
$router->post('/portal/dossiers/parse-input-xlsx', [$portalDossierCtrl, 'parseInputXlsx'], [$portalAuth, $portalCsrf]);
$router->get('/portal/dossiers', [$portalDossierCtrl, 'index'], [$portalAuth]);
$router->post('/portal/dossiers', [$portalDossierCtrl, 'store'], [$portalAuth, $portalCsrf]);
$router->get('/portal/dossiers/{id}', [$portalDossierCtrl, 'show'], [$portalAuth]);
$router->put('/portal/dossiers/{id}', [$portalDossierCtrl, 'update'], [$portalAuth, $portalCsrf]);
$router->post('/portal/dossiers/{id}/attachments', [$portalDossierCtrl, 'uploadAttachments'], [$portalAuth, $portalCsrf]);
$router->get('/portal/dossiers/{id}/attachments/{attId}/download', [$portalDossierCtrl, 'downloadAttachment'], [$portalAuth]);
$router->delete('/portal/dossiers/{id}/attachments/{attId}', [$portalDossierCtrl, 'deleteAttachment'], [$portalAuth, $portalCsrf]);

// ===== Góp ý & Báo lỗi gửi ADMIN (Cán bộ, Doanh nghiệp & Quản trị) =====
$fbCtrl = new FeedbackController();
$router->post('/feedbacks', [$fbCtrl, 'storeStaff'], [$auth, $csrf]);
$router->get('/feedbacks/my', [$fbCtrl, 'myStaff'], [$auth]);
$router->get('/feedbacks/{id}/screenshot', [$fbCtrl, 'screenshotStaff'], [$auth]);

$router->post('/portal/feedbacks', [$fbCtrl, 'storePortal'], [$portalAuth, $portalCsrf]);
$router->get('/portal/feedbacks/my', [$fbCtrl, 'myPortal'], [$portalAuth]);
$router->get('/portal/feedbacks/{id}/screenshot', [$fbCtrl, 'screenshotPortal'], [$portalAuth]);

$router->get('/admin/feedbacks/summary', [$fbCtrl, 'adminSummary'], [$auth, $perm('system.feedback.manage')]);
$router->get('/admin/feedbacks', [$fbCtrl, 'adminIndex'], [$auth, $perm('system.feedback.manage')]);
$router->patch('/admin/feedbacks/{id}', [$fbCtrl, 'adminUpdate'], [$auth, $csrf, $perm('system.feedback.manage')]);
$router->delete('/admin/feedbacks/{id}', [$fbCtrl, 'adminDestroy'], [$auth, $csrf, $perm('system.feedback.manage')]);

$router->get('/catalogs/enterprises/{id}/billing-units', [$dnCtrl, 'listBillingUnits'], [$auth, $perm(['catalog.dn.view', 'dossier.create', 'dossier.edit_detail'])]);
$router->post('/catalogs/enterprises/{id}/billing-units', [$dnCtrl, 'storeBillingUnit'], [$auth, $csrf, $perm('catalog.dn.create')]);
$router->put('/catalogs/billing-units/{dn2Id}', [$dnCtrl, 'updateBillingUnit'], [$auth, $csrf, $perm('catalog.dn.edit')]);
$router->delete('/catalogs/billing-units/{dn2Id}', [$dnCtrl, 'destroyBillingUnit'], [$auth, $csrf, $perm('catalog.dn.delete')]);

$router->get('/catalogs/billing-units/{dn2Id}/contacts', [$dnCtrl, 'listContacts'], [$auth, $perm(['catalog.dn.view', 'dossier.create', 'dossier.edit_detail'])]);
$router->post('/catalogs/billing-units/{dn2Id}/contacts', [$dnCtrl, 'storeContact'], [$auth, $csrf, $perm('catalog.dn.create')]);
$router->put('/catalogs/contacts/{dn3Id}', [$dnCtrl, 'updateContact'], [$auth, $csrf, $perm('catalog.dn.edit')]);
$router->delete('/catalogs/contacts/{dn3Id}', [$dnCtrl, 'destroyContact'], [$auth, $csrf, $perm('catalog.dn.delete')]);

// ===== Catalog 2: Tên sản phẩm (tbltensp) & Nhóm SP (tblnhomsp) =====
$prodCtrl = new ProductCatalogController();
$router->get('/catalogs/products', [$prodCtrl, 'index'], [$auth, $perm('catalog.product.view')]);
$router->post('/catalogs/products', [$prodCtrl, 'store'], [$auth, $csrf, $perm('catalog.product.create')]);
$router->put('/catalogs/products/{id}', [$prodCtrl, 'update'], [$auth, $csrf, $perm('catalog.product.edit')]);
$router->delete('/catalogs/products/{id}', [$prodCtrl, 'destroy'], [$auth, $csrf, $perm('catalog.product.delete')]);
$router->post('/catalogs/products/{id}/approve', [$prodCtrl, 'approve'], [$auth, $csrf, $perm('catalog.product.approve')]);
$router->post('/catalogs/product-groups', [$prodCtrl, 'storeGroup'], [$auth, $csrf, $perm('catalog.product.edit')]);
$router->put('/catalogs/product-groups/{groupId}', [$prodCtrl, 'updateGroup'], [$auth, $csrf, $perm('catalog.product.edit')]);
$router->delete('/catalogs/product-groups/{groupId}', [$prodCtrl, 'destroyGroup'], [$auth, $csrf, $perm('catalog.product.delete')]);

// ===== Catalog 3: Quy chuẩn kỹ thuật (tblqcvn — quyền quyenqc) =====
$qcvnCtrl = new QcvnController();
$router->get('/catalogs/qcvn', [$qcvnCtrl, 'index'], [$auth, $perm('catalog.qcvn.view')]);
$router->post('/catalogs/qcvn', [$qcvnCtrl, 'store'], [$auth, $csrf, $perm('catalog.qcvn.create')]);
$router->put('/catalogs/qcvn/{id}', [$qcvnCtrl, 'update'], [$auth, $csrf, $perm('catalog.qcvn.edit')]);
$router->delete('/catalogs/qcvn/{id}', [$qcvnCtrl, 'destroy'], [$auth, $csrf, $perm('catalog.qcvn.delete')]);

// ===== Catalog 4: Chứng chỉ ISO / Nhà máy (tblchungchi — quyền quyeniso) =====
$isoCtrl = new IsoController();
$router->get('/catalogs/iso-certificates', [$isoCtrl, 'index'], [$auth, $perm('catalog.iso.view')]);
$router->post('/catalogs/iso-certificates', [$isoCtrl, 'store'], [$auth, $csrf, $perm('catalog.iso.create')]);
$router->put('/catalogs/iso-certificates/{id}', [$isoCtrl, 'update'], [$auth, $csrf, $perm('catalog.iso.edit')]);
$router->delete('/catalogs/iso-certificates/{id}', [$isoCtrl, 'destroy'], [$auth, $csrf, $perm('catalog.iso.delete')]);
$router->post('/catalogs/iso-certificates/{id}/approve', [$isoCtrl, 'approve'], [$auth, $csrf, $perm('catalog.iso.approve')]);

// ===== Catalog 5: Hãng sản xuất (tblhsx1 — quyền quyenhsx) =====
$hsxCtrl = new ManufacturerController();
$router->get('/catalogs/manufacturers', [$hsxCtrl, 'index'], [$auth, $perm('catalog.manufacturer.view')]);
$router->post('/catalogs/manufacturers', [$hsxCtrl, 'store'], [$auth, $csrf, $perm('catalog.manufacturer.create')]);
$router->put('/catalogs/manufacturers/{id}', [$hsxCtrl, 'update'], [$auth, $csrf, $perm('catalog.manufacturer.edit')]);
$router->delete('/catalogs/manufacturers/{id}', [$hsxCtrl, 'destroy'], [$auth, $csrf, $perm('catalog.manufacturer.delete')]);
$router->post('/catalogs/manufacturers/{id}/approve', [$hsxCtrl, 'approve'], [$auth, $csrf, $perm('catalog.manufacturer.approve')]);

// ===== Catalog 6: Đơn vị đo kiểm (tbldvdk — quyền quyendvdk) =====
$labCtrl = new LabController();
$router->get('/catalogs/labs', [$labCtrl, 'index'], [$auth, $perm('catalog.lab.view')]);
$router->post('/catalogs/labs', [$labCtrl, 'store'], [$auth, $csrf, $perm('catalog.lab.create')]);
$router->put('/catalogs/labs/{id}', [$labCtrl, 'update'], [$auth, $csrf, $perm('catalog.lab.edit')]);
$router->delete('/catalogs/labs/{id}', [$labCtrl, 'destroy'], [$auth, $csrf, $perm('catalog.lab.delete')]);
$router->post('/catalogs/labs/{id}/approve', [$labCtrl, 'approve'], [$auth, $csrf, $perm('catalog.lab.approve')]);

// ===== Catalog 7: Kho Serial phôi GCN (tblserialgcn — quyền quyenseri) =====
$serialCtrl = new SerialGcnController();
$router->get('/catalogs/serials', [$serialCtrl, 'index'], [$auth, $perm('catalog.serial.view')]);
$router->post('/catalogs/serials/generate', [$serialCtrl, 'generate'], [$auth, $csrf, $perm('catalog.serial.generate')]);
$router->post('/catalogs/serials/assign', [$serialCtrl, 'assign'], [$auth, $csrf, $perm('catalog.serial.assign')]);
$router->post('/catalogs/serials/delete-selected', [$serialCtrl, 'destroySelected'], [$auth, $csrf, $perm('catalog.serial.delete')]);
$router->delete('/catalogs/serials/{id}', [$serialCtrl, 'destroy'], [$auth, $csrf, $perm('catalog.serial.delete')]);

$request = Request::capture();
$router->dispatch($request);
