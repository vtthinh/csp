-- =============================================================================
-- 08_totp_2fa.sql
-- Tích hợp xác thực 2 lớp (2FA - Google Authenticator / TOTP RFC 6238):
--   1. sys_roles.require_2fa: Admin bật/tắt bắt buộc 2FA theo từng nhóm user (Role).
--   2. sys_user_auth.totp_*: Lưu secret, trạng thái bật/tắt, chống dùng lại mã & backup codes.
--   3. cnhq_settings: Lưu độ lệch giờ chuẩn Internet (totp_clock_offset_sec) khi đồng bộ.
-- =============================================================================

SET NAMES utf8mb4;

ALTER TABLE `sys_roles`
  ADD COLUMN `require_2fa` TINYINT(1) NOT NULL DEFAULT 0 AFTER `default_data_scope`;

ALTER TABLE `sys_user_auth`
  ADD COLUMN `totp_secret` VARCHAR(64) DEFAULT NULL AFTER `last_activity_at`;

ALTER TABLE `sys_user_auth`
  ADD COLUMN `totp_enabled` TINYINT(1) NOT NULL DEFAULT 0 AFTER `totp_secret`;

ALTER TABLE `sys_user_auth`
  ADD COLUMN `totp_enabled_at` DATETIME DEFAULT NULL AFTER `totp_enabled`;

ALTER TABLE `sys_user_auth`
  ADD COLUMN `totp_last_step` BIGINT DEFAULT NULL AFTER `totp_enabled_at`;

ALTER TABLE `sys_user_auth`
  ADD COLUMN `totp_backup_codes` TEXT DEFAULT NULL AFTER `totp_last_step`;

INSERT INTO `cnhq_settings` (`setting_key`, `setting_value`, `value_type`, `group_name`, `description`) VALUES
('totp_clock_offset_sec', '0', 'int', 'security', 'Độ lệch thời gian giữa server và giờ chuẩn Internet (giây) cho Google Authenticator'),
('totp_clock_synced_at', '', 'string', 'security', 'Thời điểm đồng bộ giờ chuẩn Internet gần nhất')
ON DUPLICATE KEY UPDATE `description` = VALUES(`description`);
