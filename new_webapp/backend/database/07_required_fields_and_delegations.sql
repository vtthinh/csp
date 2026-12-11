-- =============================================================================
-- 07_required_fields_and_delegations.sql
-- 1. Cấu hình danh sách trường bắt buộc khác NULL & Empty trong các bảng cnhq_*
--    để kiểm tra ngay khi chuyển Thẩm định nội bộ (cnhq_settings.required_fields_tdnb).
-- 2. Bảng ủy quyền / trao quyền tạm thời có thời hạn < 30 ngày (sys_delegations)
--    cho phép người phân công, phê duyệt trao quyền và người nhận trả lại / tự động hết hạn.
-- =============================================================================

SET NAMES utf8mb4;

INSERT INTO `cnhq_settings` (`setting_key`, `setting_value`, `value_type`, `group_name`, `description`)
VALUES (
  'required_fields_tdnb',
  '["cnhq_products.quy_chuan_ky_thuat"]',
  'json',
  'workflow',
  'Các trường dữ liệu trong cnhq_* bắt buộc khác NULL và Empty khi chuyển Thẩm định nội bộ'
)
ON DUPLICATE KEY UPDATE `description` = VALUES(`description`);

CREATE TABLE IF NOT EXISTS `sys_delegations` (
  `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `grantor_id` INT NOT NULL COMMENT 'tblcanbo.id người trao quyền',
  `grantor_name` VARCHAR(150) NOT NULL,
  `grantee_id` INT NOT NULL COMMENT 'tblcanbo.id người nhận quyền',
  `grantee_name` VARCHAR(150) NOT NULL,
  `scope_keys_json` TEXT NOT NULL COMMENT 'JSON nhóm quyền trao: ASSIGN, PDNB, TDTT, LDTT',
  `permissions_json` TEXT NOT NULL COMMENT 'JSON danh sách mã quyền được trao',
  `granted_data_scope` VARCHAR(20) NOT NULL DEFAULT 'REGION',
  `granted_regions_json` TEXT NOT NULL COMMENT 'JSON mã miền áp dụng trong thời gian ủy quyền',
  `grant_quyenpd` TINYINT(1) NOT NULL DEFAULT 0,
  `days` TINYINT UNSIGNED NOT NULL COMMENT 'Số ngày hữu hạn (1..29, nhỏ hơn 30 ngày)',
  `reason` TEXT NOT NULL COMMENT 'Nội dung / lý do trao quyền',
  `status` ENUM('ACTIVE', 'RETURNED', 'REVOKED', 'EXPIRED') NOT NULL DEFAULT 'ACTIVE',
  `starts_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `expires_at` DATETIME NOT NULL,
  `ended_at` DATETIME DEFAULT NULL,
  `ended_by_id` INT DEFAULT NULL,
  `ended_by_name` VARCHAR(150) DEFAULT NULL,
  `end_note` TEXT DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `idx_deleg_grantee_status` (`grantee_id`, `status`, `expires_at`),
  KEY `idx_deleg_grantor_status` (`grantor_id`, `status`),
  KEY `idx_deleg_expires` (`status`, `expires_at`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
