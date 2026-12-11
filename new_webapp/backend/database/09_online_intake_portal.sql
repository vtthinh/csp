-- ============================================================================
-- 09_online_intake_portal.sql
-- Chức năng Tiếp nhận hồ sơ Online cho Khách hàng (Portal Doanh nghiệp)
-- + Lưu trữ đính kèm linh hoạt Hosting / NAS (apinas.php) tối đa 150MB
-- + Cấu hình Email SMTP thông báo mật khẩu mặc định & trả lại hồ sơ bổ sung
-- NGUYÊN TẮC: Mỗi ALTER ADD COLUMN tách riêng 1 câu lệnh để tương thích cả MySQL 8.0 & MariaDB
-- và hỗ trợ chạy lại an toàn qua install_schema.php.
-- ============================================================================

SET NAMES utf8mb4;

-- 1. Thêm tài khoản đăng nhập Portal vào bảng tbldn1
ALTER TABLE `tbldn1` ADD COLUMN `portal_username` VARCHAR(191) DEFAULT NULL COMMENT 'Tên đăng nhập Portal KH (thường là email)';
ALTER TABLE `tbldn1` ADD COLUMN `portal_password` VARCHAR(255) DEFAULT NULL COMMENT 'Mật khẩu Portal KH (password_hash)';
ALTER TABLE `tbldn1` ADD COLUMN `portal_email` VARCHAR(191) DEFAULT NULL COMMENT 'Email nhận thông báo hồ sơ online';
ALTER TABLE `tbldn1` ADD COLUMN `portal_must_change_password` TINYINT(1) NOT NULL DEFAULT 1 COMMENT '1 = Bắt buộc đổi mật khẩu mặc định';
ALTER TABLE `tbldn1` ADD COLUMN `portal_status` ENUM('Enable', 'Disable') NOT NULL DEFAULT 'Enable';
ALTER TABLE `tbldn1` ADD COLUMN `portal_last_login_at` DATETIME DEFAULT NULL;
ALTER TABLE `tbldn1` ADD COLUMN `portal_failed_attempts` INT UNSIGNED NOT NULL DEFAULT 0;
ALTER TABLE `tbldn1` ADD COLUMN `portal_locked_until` DATETIME DEFAULT NULL;
ALTER TABLE `tbldn1` ADD UNIQUE KEY `uq_dn1_portal_username` (`portal_username`);

-- 2. Bổ sung thông tin theo dõi tiếp nhận Online vào cnhq_dossiers
ALTER TABLE `cnhq_dossiers` ADD COLUMN `is_online_submission` TINYINT(1) NOT NULL DEFAULT 0 COMMENT '1 = Hồ sơ do KH nộp qua Portal Online';
ALTER TABLE `cnhq_dossiers` ADD COLUMN `online_return_reason` TEXT DEFAULT NULL COMMENT 'Nội dung yêu cầu bổ sung khi trả lại KH';
ALTER TABLE `cnhq_dossiers` ADD COLUMN `online_submitted_at` DATETIME DEFAULT NULL;
ALTER TABLE `cnhq_dossiers` ADD COLUMN `online_returned_at` DATETIME DEFAULT NULL;
ALTER TABLE `cnhq_dossiers` ADD COLUMN `online_resubmitted_at` DATETIME DEFAULT NULL;

-- 3. Bảng lưu danh sách tài liệu đính kèm hồ sơ (jpg, png, pdf, docx, xlsx - tối đa 150MB/HS)
CREATE TABLE IF NOT EXISTS `cnhq_dossier_attachments` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `dossier_id` INT UNSIGNED NOT NULL,
  `uploaded_by_type` ENUM('PORTAL', 'STAFF') NOT NULL DEFAULT 'PORTAL',
  `uploaded_by_id` INT DEFAULT NULL,
  `original_name` VARCHAR(255) NOT NULL,
  `file_ext` VARCHAR(15) NOT NULL,
  `mime_type` VARCHAR(120) DEFAULT NULL,
  `file_size` BIGINT UNSIGNED NOT NULL DEFAULT 0,
  `storage_driver` ENUM('hosting', 'nas') NOT NULL DEFAULT 'hosting',
  `storage_path` VARCHAR(600) NOT NULL,
  `doc_category` VARCHAR(80) NOT NULL DEFAULT 'HoSoKemTheo',
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `idx_att_dossier` (`dossier_id`),
  CONSTRAINT `fk_att_dossier` FOREIGN KEY (`dossier_id`) REFERENCES `cnhq_dossiers` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 4. Cấu hình Lưu trữ Hosting / NAS & Email SMTP mặc định trong cnhq_settings
INSERT IGNORE INTO `cnhq_settings` (`setting_key`, `setting_value`, `value_type`, `group_name`, `description`) VALUES
  ('online_storage_mode', 'hosting', 'string', 'online_intake', 'Chế độ lưu file hồ sơ online: hosting hoặc nas'),
  ('online_nas_api_url', 'https://vtthinh.io.vn/itqc/modules/apinas.php', 'string', 'online_intake', 'URL API Gateway của NAS (apinas.php)'),
  ('online_nas_base_folder', '/KIEMDINH/HoSoOnline', 'string', 'online_intake', 'Thư mục gốc trên NAS lưu file hồ sơ online'),
  ('online_max_total_mb', '150', 'int', 'online_intake', 'Tổng dung lượng tối đa (MB) cho file đính kèm 1 hồ sơ online'),
  ('portal_public_url', '', 'string', 'online_intake', 'Đường dẫn công khai Cổng Khách hàng (VD: https://domain.vn/portal/login)'),
  ('mail_transport', 'smtp', 'string', 'email', 'Giao thức gửi email: smtp hoặc php_mail'),
  ('smtp_host', '', 'string', 'email', 'Máy chủ SMTP (VD: smtp.gmail.com)'),
  ('smtp_port', '587', 'int', 'email', 'Cổng SMTP (587 cho TLS, 465 cho SSL)'),
  ('smtp_encryption', 'tls', 'string', 'email', 'Mã hóa SMTP: tls, ssl hoặc none'),
  ('smtp_username', '', 'string', 'email', 'Tài khoản đăng nhập SMTP'),
  ('smtp_password', '', 'string', 'email', 'Mật khẩu / App Password SMTP'),
  ('mail_from_address', '', 'string', 'email', 'Email người gửi hiển thị'),
  ('mail_from_name', 'Trung tâm TQC - Hệ thống CNHQ', 'string', 'email', 'Tên người gửi hiển thị');
