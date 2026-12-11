-- ============================================================================
-- 02_seed_rbac.sql
-- Khởi tạo:
--   1. Cấu hình hệ thống mặc định (cnhq_settings)
--   2. 9 Vai trò chuẩn (sys_roles)
--   3. Toàn bộ mã quyền chi tiết theo RBAC_MATRIX.md (sys_permissions)
--   4. Gán quyền cho từng vai trò (sys_role_permissions)
--   5. Tự động ánh xạ khởi tạo từ 16 cờ của bảng tblcanbo -> sys_user_roles & sys_user_permission_overrides
-- ============================================================================

SET NAMES utf8mb4;

-- ============================================================================
-- 1. CẤU HÌNH HỆ THỐNG MẶC ĐỊNH (cnhq_settings)
-- ============================================================================
INSERT INTO `cnhq_settings` (`setting_key`, `setting_value`, `value_type`, `group_name`, `description`) VALUES
('gcn_expiry_rules', '{"1":null,"3":{"years":5,"days":-1},"5":null,"7":null}', 'json', 'certificate', 'Quy tắc tính hạn GCN: PT3 = +5 năm - 1 ngày; PT7 = NULL; PT1/PT5 ngừng sử dụng'),
('active_methods', '["3","7"]', 'json', 'certificate', 'Các phương thức chứng nhận đang áp dụng (PT1 và PT5 đã ngừng sử dụng)'),
('deadline_workdays', '{"1":7,"3":5,"5":15,"7":15}', 'json', 'workflow', 'Số ngày làm việc tính deadline theo phương thức'),
('fee_effective_date_v2', '2026-07-30', 'string', 'billing', 'Mốc ngày hiệu lực áp dụng đơn giá dongia2 và quyết định 192/QĐ-TTĐLCL'),
('fee_sxtn_sample_price_v2', '2100000', 'decimal', 'billing', 'Đơn giá Phí đánh giá mẫu sản phẩm SXTN từ 30/07/2026'),
('fee_vat_rate', '10', 'decimal', 'billing', 'Thuế suất VAT mặc định (%)'),
('pt7_method_fee_mode', 'lot_count', 'string', 'billing', 'Cách tính SL Phí xem xét phương thức PT7: lot_count (ModBaoPhi) | dk_ktcl_distinct (frmTbp)'),
('bank_account_unified', '{"bank_name":"Ngân hàng TMCP Hàng Hải Việt Nam (MSB) - Chi nhánh Hà Nội","account_name":"Trung tâm Đo lường Chất lượng Viễn thông","account_number":""}', 'json', 'billing', 'Tài khoản ngân hàng thống nhất 3 miền trên Báo giá & Thông báo phí'),
('signing_leader_name', '', 'string', 'document', 'Họ tên lãnh đạo Trung tâm ký GCN/TBP'),
('signing_leader_title_gcn', '', 'string', 'document', 'Chức danh ký trên GCN'),
('signing_leader_title_tbp', '', 'string', 'document', 'Chức danh ký trên Thông báo phí'),
('qr_api_endpoint', 'https://api-dashboard.tqc.gov.vn/api/qr/generate', 'string', 'integration', 'Endpoint API tạo mã QR tra cứu GCN')
ON DUPLICATE KEY UPDATE `description` = VALUES(`description`);

-- ============================================================================
-- 2. 9 VAI TRÒ CHUẨN (sys_roles)
-- ============================================================================
INSERT INTO `sys_roles` (`code`, `name`, `description`, `default_data_scope`, `is_system`) VALUES
('SUPER_ADMIN',    'Quản trị hệ thống',                    'Toàn quyền hệ thống (thay level=0 & hardcode cũ)',                'ALL',          1),
('TIEP_NHAN',      'Cán bộ Tiếp nhận & Trả kết quả',       'Đăng ký mới, tiếp nhận chính thức, xuất phiếu nhận, trả GCN',     'REGION',       1),
('CHUYEN_VIEN_XL', 'Chuyên viên Xử lý hồ sơ',              'Xử lý kỹ thuật hồ sơ, đề nghị gia hạn, chuyển TĐNB/PDNB',         'OWN',          1),
('THAM_DINH_NB',   'Cán bộ Thẩm định nội bộ',              'Thẩm định kỹ thuật hồ sơ được phân công',                         'OWN',          1),
('LANH_DAO_DV',    'Lãnh đạo đơn vị (Phân công & PDNB)',   'Phân công NXL/NTĐ, duyệt chuyển TĐTT, đề xuất luân chuyển',       'REGION',       1),
('THAM_DINH_TT',   'Cán bộ Thẩm định tập trung',           'Thẩm định tập trung toàn quốc, cấp số GCN & TBP',                 'ALL',          1),
('LANH_DAO_TT',    'Lãnh đạo Trung tâm',                   'Duyệt luân chuyển giữa các miền, duyệt gia hạn, giám sát toàn hệ thống', 'ALL',    1),
('KE_TOAN',        'Kế toán',                              'Cập nhật hóa đơn VAT, xác nhận nộp phí, báo cáo doanh thu',       'REGION',       1),
('QUAN_LY_DM',     'Quản trị Danh mục, Phôi & CODE',       'Vai trò nền cho các cán bộ quản lý danh mục đặc thù',             'ALL',          1)
ON DUPLICATE KEY UPDATE
  `name` = VALUES(`name`),
  `description` = VALUES(`description`),
  `default_data_scope` = VALUES(`default_data_scope`);

-- ============================================================================
-- 3. DANH MỤC MÃ QUYỀN CHI TIẾT (sys_permissions)
-- ============================================================================
INSERT INTO `sys_permissions` (`code`, `module`, `name`) VALUES
-- Nhóm Hồ sơ & Quy trình (dossier, workflow, batch)
('dossier.view',                'dossier',  'Xem danh sách và chi tiết hồ sơ'),
('dossier.create',              'dossier',  'Đăng ký mới hồ sơ, thêm SP, import Excel'),
('dossier.receive',             'dossier',  'Xác nhận tiếp nhận chính thức (Đăng ký mới -> Chờ phân công)'),
('dossier.set_combo',           'dossier',  'Thiết lập hình thức Combo'),
('dossier.delete',              'dossier',  'Xóa hồ sơ ở trạng thái Đăng ký mới'),
('dossier.export_receipt',      'dossier',  'In / Xuất Phiếu tiếp nhận'),
('dossier.assign',              'dossier',  'Phân công NXL & NTĐ'),
('dossier.edit_detail',         'dossier',  'Sửa chi tiết hồ sơ, SP, DN, KQĐK, ISO, TKHQ, TTBS, Copy/Xóa SP'),
('dossier.edit_system_fields',  'dossier',  'Sửa cột hệ thống nhạy cảm (so_gcn, ngay_cap_gcn, HS cũ)'),
('dossier.export_pdg',          'dossier',  'Xuất Phiếu đánh giá hồ sơ (PĐG) & Phiếu ĐXPD'),
('dossier.stop',                'dossier',  'Dừng xử lý hồ sơ'),
('dossier.resume',              'dossier',  'Khôi phục hồ sơ đang Dừng xử lý'),
('deadline.request',            'workflow', 'Đề nghị gia hạn deadline xử lý'),
('deadline.approve',            'workflow', 'Phê duyệt / Từ chối gia hạn deadline'),
('transfer.request',            'workflow', 'Đề nghị luân chuyển hồ sơ sang đơn vị khác'),
('transfer.approve',            'workflow', 'Phê duyệt / Từ chối / Luân chuyển trực tiếp'),
('evaluation.manage',           'workflow', 'Lập đoàn đánh giá, xác nhận hoàn thành, xuất 5 phiếu ĐG'),
('sampling.manage',             'workflow', 'Quản lý lấy mẫu PT7 & xuất BBLV/BCĐG PT7'),
('batch.submit_tdnb',           'workflow', 'Chuyển Thẩm định nội bộ (TĐNB)'),
('batch.review_tdnb',           'workflow', 'Thẩm định nội bộ: Nhất trí / Chưa nhất trí'),
('batch.submit_pdnb',           'workflow', 'Chuyển Phê duyệt nội bộ (PDNB)'),
('batch.revoke_pdnb',           'workflow', 'Thu hồi gửi Phê duyệt nội bộ'),
('batch.approve_pdnb',          'workflow', 'Phê duyệt nội bộ: Chuyển TĐTT / Không phê duyệt'),
('batch.revoke_tdtt',           'workflow', 'Thu hồi gửi Thẩm định tập trung'),
('batch.approve_tdtt',          'workflow', 'Thẩm định tập trung: Cấp số GCN/TBP / Không nhất trí'),
('batch.revoke_approval',       'workflow', 'Thu hồi phê duyệt đã cấp số GCN/TBP'),
('comment.internal.view',       'comment',  'Xem ý kiến xử lý nội bộ'),
('comment.internal.create',     'comment',  'Thêm ý kiến xử lý nội bộ'),
('comment.internal.edit',       'comment',  'Sửa ý kiến xử lý nội bộ'),
('comment.internal.delete',     'comment',  'Xóa ý kiến xử lý nội bộ'),
('comment.external.view',       'comment',  'Xem trao đổi với doanh nghiệp'),
('comment.external.create',     'comment',  'Thêm trao đổi với doanh nghiệp'),
('comment.external.edit',       'comment',  'Sửa trao đổi với doanh nghiệp'),
('comment.external.delete',     'comment',  'Xóa trao đổi với doanh nghiệp'),
-- Nhóm Báo giá, Phí, Hóa đơn, GCN & Báo cáo
('quote.export',                'billing',  'Tính và xuất Word Báo giá'),
('fee.view',                    'billing',  'Xem Thông báo phí'),
('fee.edit',                    'billing',  'Tính lại, chỉnh sửa dòng phí & ghi chú TBP dự thảo'),
('fee.export',                  'billing',  'Xuất Word Thông báo nộp tiền'),
('fee.send_payment_notice',     'billing',  'Chuyển trạng thái Chờ nộp phí'),
('invoice.confirm_paid',        'billing',  'Nhập Hóa đơn VAT & xác nhận Đã nộp phí'),
('certificate.export',          'cert',     'Xem trước PDF và xuất Giấy chứng nhận'),
('certificate.deliver',         'cert',     'Xác nhận Đã trả GCN cho doanh nghiệp'),
('search.view',                 'report',   'Tra cứu hồ sơ nâng cao'),
('search.export_55',            'report',   'Xuất Excel 55 trường'),
('report.export_pcn',           'report',   'Xuất danh sách tiếp nhận sang PCN'),
('report.accounting',           'report',   'Xem & xuất Báo cáo Kế toán (Doanh thu, HĐ, Theo dõi phí)'),
('report.pending_gcn',          'report',   'Báo cáo hồ sơ chưa cấp GCN / Quá hạn'),
('report.sequence_gaps',        'report',   'Xem cảnh báo lủng số GCN / TBP'),
('tool.pdf_merge_split',        'tool',     'Sử dụng tiện ích Ghép / Tách PDF'),
-- Nhóm Danh mục (Master Data)
('catalog.dn.view',             'catalog',  'Xem danh mục Doanh nghiệp'),
('catalog.dn.create',           'catalog',  'Thêm mới Doanh nghiệp (Chưa duyệt)'),
('catalog.dn.edit',             'catalog',  'Chỉnh sửa danh mục Doanh nghiệp'),
('catalog.dn.delete',           'catalog',  'Xóa danh mục Doanh nghiệp chưa cấp CODE'),
('catalog.dn.approve',          'catalog',  'Phê duyệt Doanh nghiệp'),
('catalog.dn.request_code',     'catalog',  'Gửi yêu cầu cấp mã CODE doanh nghiệp'),
('catalog.dn.issue_code',       'catalog',  'Cấp / Sửa ngày in dấu / Xóa mã CODE doanh nghiệp'),
('catalog.product.view',        'catalog',  'Xem danh mục Tên sản phẩm'),
('catalog.product.create',      'catalog',  'Thêm mới Tên sản phẩm (Chưa duyệt)'),
('catalog.product.edit',        'catalog',  'Chỉnh sửa Tên sản phẩm'),
('catalog.product.delete',      'catalog',  'Xóa Tên sản phẩm'),
('catalog.product.approve',     'catalog',  'Phê duyệt Tên sản phẩm'),
('catalog.qcvn.view',           'catalog',  'Xem danh mục QCVN'),
('catalog.qcvn.create',         'catalog',  'Thêm mới QCVN'),
('catalog.qcvn.edit',           'catalog',  'Chỉnh sửa QCVN & đơn giá'),
('catalog.qcvn.delete',         'catalog',  'Xóa QCVN'),
('catalog.iso.view',            'catalog',  'Xem danh mục Chứng chỉ ISO / Nhà máy'),
('catalog.iso.create',          'catalog',  'Thêm mới Chứng chỉ ISO (Chưa duyệt)'),
('catalog.iso.edit',            'catalog',  'Chỉnh sửa Chứng chỉ ISO'),
('catalog.iso.delete',          'catalog',  'Xóa Chứng chỉ ISO'),
('catalog.iso.approve',         'catalog',  'Phê duyệt Chứng chỉ ISO'),
('catalog.manufacturer.view',   'catalog',  'Xem danh mục Hãng sản xuất'),
('catalog.manufacturer.create', 'catalog',  'Thêm mới Hãng sản xuất'),
('catalog.manufacturer.edit',   'catalog',  'Chỉnh sửa Hãng sản xuất'),
('catalog.manufacturer.delete', 'catalog',  'Xóa Hãng sản xuất'),
('catalog.manufacturer.approve','catalog',  'Phê duyệt Hãng sản xuất'),
('catalog.lab.view',            'catalog',  'Xem danh mục Đơn vị đo kiểm'),
('catalog.lab.create',          'catalog',  'Thêm mới Đơn vị đo kiểm'),
('catalog.lab.edit',            'catalog',  'Chỉnh sửa Đơn vị đo kiểm'),
('catalog.lab.delete',          'catalog',  'Xóa Đơn vị đo kiểm'),
('catalog.lab.approve',         'catalog',  'Phê duyệt Đơn vị đo kiểm'),
('catalog.serial.view',         'catalog',  'Xem kho Serial phôi GCN'),
('catalog.serial.generate',     'catalog',  'Sinh dải Serial phôi GCN mới'),
('catalog.serial.assign',       'catalog',  'Gán Serial phôi cho GCN đã cấp'),
('catalog.serial.delete',       'catalog',  'Xóa/Hủy Serial phôi chưa sử dụng'),
-- Nhóm Quản trị Hệ thống
('system.holiday.view',         'system',   'Xem danh sách ngày nghỉ Lễ / Tết'),
('system.holiday.manage',       'system',   'Thêm / Sửa / Xóa ngày nghỉ Lễ / Tết'),
('system.user.manage',          'system',   'Quản lý tài khoản Cán bộ & Reset mật khẩu'),
('system.rbac.manage',          'system',   'Quản trị Vai trò & Phân quyền'),
('system.config.manage',        'system',   'Quản trị Cấu hình hệ thống & Biểu phí'),
('system.audit_log.view',       'system',   'Xem Nhật ký hệ thống toàn cục')
ON DUPLICATE KEY UPDATE `name` = VALUES(`name`), `module` = VALUES(`module`);

-- ============================================================================
-- 4. GÁN QUYỀN CHO 9 VAI TRÒ (sys_role_permissions)
-- ============================================================================
-- 4.1 SUPER_ADMIN: Toàn bộ quyền
INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id FROM `sys_roles` r CROSS JOIN `sys_permissions` p WHERE r.code = 'SUPER_ADMIN';

-- Quyền cơ bản dùng chung cho mọi role nghiệp vụ (xem danh mục, tạo nháp danh mục, tiện ích PDF, xem ngày lễ)
INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id
FROM `sys_roles` r
JOIN `sys_permissions` p ON p.code IN (
  'tool.pdf_merge_split', 'system.holiday.view',
  'catalog.dn.view', 'catalog.dn.create', 'catalog.dn.request_code',
  'catalog.product.view', 'catalog.product.create',
  'catalog.qcvn.view',
  'catalog.iso.view', 'catalog.iso.create',
  'catalog.manufacturer.view', 'catalog.manufacturer.create',
  'catalog.lab.view', 'catalog.lab.create',
  'catalog.serial.view'
)
WHERE r.code IN ('TIEP_NHAN','CHUYEN_VIEN_XL','THAM_DINH_NB','LANH_DAO_DV','THAM_DINH_TT','LANH_DAO_TT','KE_TOAN','QUAN_LY_DM');

-- 4.2 TIEP_NHAN
INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id FROM `sys_roles` r JOIN `sys_permissions` p ON p.code IN (
  'dossier.view', 'dossier.create', 'dossier.receive', 'dossier.set_combo', 'dossier.delete',
  'dossier.edit_detail', 'dossier.export_receipt',
  'comment.internal.view', 'comment.internal.create', 'comment.external.view', 'comment.external.create',
  'quote.export', 'fee.view', 'fee.export',
  'certificate.export', 'certificate.deliver',
  'search.view', 'search.export_55', 'report.export_pcn', 'report.pending_gcn'
) WHERE r.code = 'TIEP_NHAN';

-- 4.3 CHUYEN_VIEN_XL
INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id FROM `sys_roles` r JOIN `sys_permissions` p ON p.code IN (
  'dossier.view', 'dossier.edit_detail', 'dossier.export_receipt', 'dossier.export_pdg', 'dossier.stop',
  'deadline.request', 'evaluation.manage', 'sampling.manage',
  'batch.submit_tdnb', 'batch.submit_pdnb', 'batch.revoke_pdnb',
  'comment.internal.view', 'comment.internal.create', 'comment.internal.edit', 'comment.internal.delete',
  'comment.external.view', 'comment.external.create', 'comment.external.edit', 'comment.external.delete',
  'quote.export', 'fee.view', 'fee.edit', 'fee.export', 'fee.send_payment_notice',
  'certificate.export', 'search.view', 'search.export_55', 'report.pending_gcn'
) WHERE r.code = 'CHUYEN_VIEN_XL';

-- 4.4 THAM_DINH_NB
INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id FROM `sys_roles` r JOIN `sys_permissions` p ON p.code IN (
  'dossier.view', 'dossier.export_receipt', 'dossier.export_pdg',
  'batch.review_tdnb',
  'comment.internal.view', 'comment.internal.create', 'comment.internal.edit', 'comment.internal.delete',
  'comment.external.view',
  'fee.view', 'fee.export', 'certificate.export', 'search.view', 'search.export_55'
) WHERE r.code = 'THAM_DINH_NB';

-- 4.5 LANH_DAO_DV
INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id FROM `sys_roles` r JOIN `sys_permissions` p ON p.code IN (
  'dossier.view', 'dossier.set_combo', 'dossier.export_receipt', 'dossier.assign', 'dossier.export_pdg',
  'dossier.stop', 'dossier.resume',
  'transfer.request', 'evaluation.manage', 'sampling.manage',
  'batch.approve_pdnb', 'batch.revoke_tdtt',
  'comment.internal.view', 'comment.internal.create', 'comment.external.view',
  'quote.export', 'fee.view', 'fee.export', 'certificate.export',
  'search.view', 'search.export_55', 'report.export_pcn', 'report.accounting', 'report.pending_gcn', 'report.sequence_gaps'
) WHERE r.code = 'LANH_DAO_DV';

-- 4.6 THAM_DINH_TT
INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id FROM `sys_roles` r JOIN `sys_permissions` p ON p.code IN (
  'dossier.view', 'dossier.export_receipt', 'dossier.export_pdg',
  'batch.approve_tdtt', 'batch.revoke_approval',
  'comment.internal.view', 'comment.internal.create', 'comment.external.view',
  'fee.view', 'fee.edit', 'fee.export', 'certificate.export',
  'search.view', 'search.export_55', 'report.pending_gcn', 'report.sequence_gaps'
) WHERE r.code = 'THAM_DINH_TT';

-- 4.7 LANH_DAO_TT
INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id FROM `sys_roles` r JOIN `sys_permissions` p ON p.code IN (
  'dossier.view', 'dossier.export_receipt', 'dossier.assign', 'dossier.export_pdg', 'dossier.stop', 'dossier.resume',
  'deadline.approve', 'transfer.approve', 'batch.revoke_approval',
  'comment.internal.view', 'comment.internal.create', 'comment.external.view',
  'fee.view', 'fee.export', 'certificate.export',
  'search.view', 'search.export_55', 'report.export_pcn', 'report.accounting', 'report.pending_gcn', 'report.sequence_gaps',
  'system.holiday.manage', 'system.audit_log.view'
) WHERE r.code = 'LANH_DAO_TT';

-- 4.8 KE_TOAN
INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id FROM `sys_roles` r JOIN `sys_permissions` p ON p.code IN (
  'dossier.view', 'quote.export', 'fee.view', 'fee.export', 'invoice.confirm_paid',
  'search.view', 'search.export_55', 'report.accounting', 'report.sequence_gaps'
) WHERE r.code = 'KE_TOAN';

-- ============================================================================
-- 5. TỰ ĐỘNG ÁNH XẠ KHỞI TẠO TỪ 16 CỜ CỦA tblcanbo SANG sys_*
-- (Idempotent: chạy lại nhiều lần không trùng lặp)
-- ============================================================================

-- 5.1 Khởi tạo bản ghi sys_user_auth cho mọi cán bộ hiện có
INSERT IGNORE INTO `sys_user_auth` (`canbo_id`, `must_change_password`)
SELECT
  c.id,
  CASE WHEN LOWER(c.password) IN (MD5('Pcn@12345'), MD5('cnhq@12345')) THEN 1 ELSE 0 END
FROM `tblcanbo` c;

-- 5.2 Ánh xạ Role chính từ level & các cờ nghiệp vụ của tblcanbo
-- SUPER_ADMIN (level = 0)
INSERT IGNORE INTO `sys_user_roles` (`canbo_id`, `role_id`)
SELECT c.id, r.id FROM `tblcanbo` c JOIN `sys_roles` r ON r.code = 'SUPER_ADMIN' WHERE c.level = 0;

-- TIEP_NHAN (quyentn = 1)
INSERT IGNORE INTO `sys_user_roles` (`canbo_id`, `role_id`)
SELECT c.id, r.id FROM `tblcanbo` c JOIN `sys_roles` r ON r.code = 'TIEP_NHAN' WHERE c.quyentn = 1;

-- CHUYEN_VIEN_XL (quyenxl = 1)
INSERT IGNORE INTO `sys_user_roles` (`canbo_id`, `role_id`)
SELECT c.id, r.id FROM `tblcanbo` c JOIN `sys_roles` r ON r.code = 'CHUYEN_VIEN_XL' WHERE c.quyenxl = 1;

-- THAM_DINH_NB (quyentd = 1)
INSERT IGNORE INTO `sys_user_roles` (`canbo_id`, `role_id`)
SELECT c.id, r.id FROM `tblcanbo` c JOIN `sys_roles` r ON r.code = 'THAM_DINH_NB' WHERE c.quyentd = 1;

-- LANH_DAO_DV (quyengv = 1 HOẶC quyenpd = 1)
INSERT IGNORE INTO `sys_user_roles` (`canbo_id`, `role_id`)
SELECT c.id, r.id FROM `tblcanbo` c JOIN `sys_roles` r ON r.code = 'LANH_DAO_DV' WHERE c.quyengv = 1 OR c.quyenpd = 1;

-- THAM_DINH_TT (quyentdtt = 1)
INSERT IGNORE INTO `sys_user_roles` (`canbo_id`, `role_id`)
SELECT c.id, r.id FROM `tblcanbo` c JOIN `sys_roles` r ON r.code = 'THAM_DINH_TT' WHERE c.quyentdtt = 1;

-- LANH_DAO_TT (quyenlc = 1)
INSERT IGNORE INTO `sys_user_roles` (`canbo_id`, `role_id`)
SELECT c.id, r.id FROM `tblcanbo` c JOIN `sys_roles` r ON r.code = 'LANH_DAO_TT' WHERE c.quyenlc = 1;

-- KE_TOAN (quyenkt = 1)
INSERT IGNORE INTO `sys_user_roles` (`canbo_id`, `role_id`)
SELECT c.id, r.id FROM `tblcanbo` c JOIN `sys_roles` r ON r.code = 'KE_TOAN' WHERE c.quyenkt = 1;

-- QUAN_LY_DM (có ít nhất 1 trong 8 cờ danh mục/phôi/code)
INSERT IGNORE INTO `sys_user_roles` (`canbo_id`, `role_id`)
SELECT c.id, r.id FROM `tblcanbo` c JOIN `sys_roles` r ON r.code = 'QUAN_LY_DM'
WHERE c.quyendn = 1 OR c.quyensp = 1 OR c.quyenqc = 1 OR c.quyeniso = 1
   OR c.quyenseri = 1 OR c.quyendvdk = 1 OR c.quyenhsx = 1 OR c.quyencn = 1;

-- 5.3 Ánh xạ chi tiết 8 cờ danh mục/phôi/code + tách biệt quyengv vs quyenpd vào sys_user_permission_overrides
-- Nếu chỉ có quyengv=1 mà quyenpd=0 -> DENY quyền duyệt PDNB; ngược lại chỉ quyenpd=1 mà quyengv=0 -> DENY quyền giao việc
INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'DENY', 'Auto-map: có quyengv nhưng không có quyenpd'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code IN ('batch.approve_pdnb', 'batch.revoke_tdtt')
WHERE c.level <> 0 AND c.quyengv = 1 AND c.quyenpd = 0;

INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'DENY', 'Auto-map: có quyenpd nhưng không có quyengv'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code IN ('dossier.assign', 'transfer.request')
WHERE c.level <> 0 AND c.quyenpd = 1 AND c.quyengv = 0;

-- quyendn = 1
INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'ALLOW', 'Auto-map từ tblcanbo.quyendn'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code IN ('catalog.dn.edit', 'catalog.dn.delete', 'catalog.dn.approve')
WHERE c.quyendn = 1;

-- quyencn = 1
INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'ALLOW', 'Auto-map từ tblcanbo.quyencn'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code = 'catalog.dn.issue_code'
WHERE c.quyencn = 1;

-- quyensp = 1
INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'ALLOW', 'Auto-map từ tblcanbo.quyensp'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code IN ('catalog.product.edit', 'catalog.product.delete', 'catalog.product.approve')
WHERE c.quyensp = 1;

-- quyenqc = 1
INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'ALLOW', 'Auto-map từ tblcanbo.quyenqc'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code IN ('catalog.qcvn.create', 'catalog.qcvn.edit', 'catalog.qcvn.delete')
WHERE c.quyenqc = 1;

-- quyeniso = 1
INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'ALLOW', 'Auto-map từ tblcanbo.quyeniso'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code IN ('catalog.iso.edit', 'catalog.iso.delete', 'catalog.iso.approve')
WHERE c.quyeniso = 1;

-- quyenhsx = 1
INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'ALLOW', 'Auto-map từ tblcanbo.quyenhsx'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code IN ('catalog.manufacturer.edit', 'catalog.manufacturer.delete', 'catalog.manufacturer.approve')
WHERE c.quyenhsx = 1;

-- quyendvdk = 1
INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'ALLOW', 'Auto-map từ tblcanbo.quyendvdk'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code IN ('catalog.lab.edit', 'catalog.lab.delete', 'catalog.lab.approve')
WHERE c.quyendvdk = 1;

-- quyenseri = 1
INSERT IGNORE INTO `sys_user_permission_overrides` (`canbo_id`, `permission_id`, `effect`, `note`)
SELECT c.id, p.id, 'ALLOW', 'Auto-map từ tblcanbo.quyenseri'
FROM `tblcanbo` c JOIN `sys_permissions` p ON p.code IN ('catalog.serial.generate', 'catalog.serial.assign', 'catalog.serial.delete')
WHERE c.quyenseri = 1;
