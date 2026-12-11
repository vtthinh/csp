-- ============================================================================
-- 10_feedback_and_error_reports.sql
-- Hệ thống Tiếp nhận Góp ý & Báo lỗi gửi ADMIN (cnhq_feedbacks + quyền RBAC)
-- ============================================================================

SET NAMES utf8mb4;

CREATE TABLE IF NOT EXISTS `cnhq_feedbacks` (
  `id`               BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `report_code`      VARCHAR(32) NOT NULL,
  `reporter_type`    ENUM('STAFF', 'PORTAL') NOT NULL DEFAULT 'STAFF',
  `reporter_id`      INT UNSIGNED DEFAULT NULL,
  `reporter_name`    VARCHAR(200) NOT NULL,
  `reporter_email`   VARCHAR(200) DEFAULT NULL,
  `reporter_region`  CHAR(2) DEFAULT NULL,
  `report_type`      ENUM('ERROR', 'FEEDBACK', 'IMPROVEMENT') NOT NULL DEFAULT 'ERROR',
  `severity`         ENUM('LOW', 'MEDIUM', 'HIGH', 'CRITICAL') NOT NULL DEFAULT 'MEDIUM',
  `title`            VARCHAR(255) NOT NULL,
  `description`      TEXT NOT NULL,
  `page_url`         VARCHAR(500) DEFAULT NULL,
  `page_title`       VARCHAR(255) DEFAULT NULL,
  `error_detail`     TEXT DEFAULT NULL,
  `browser_info`     VARCHAR(500) DEFAULT NULL,
  `screenshot_path`  VARCHAR(500) DEFAULT NULL,
  `status`           ENUM('NEW', 'IN_PROGRESS', 'RESOLVED', 'CLOSED') NOT NULL DEFAULT 'NEW',
  `admin_note`       TEXT DEFAULT NULL,
  `handled_by_id`    INT UNSIGNED DEFAULT NULL,
  `handled_by_name`  VARCHAR(200) DEFAULT NULL,
  `handled_at`       DATETIME DEFAULT NULL,
  `created_at`       TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at`       TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_feedback_code` (`report_code`),
  KEY `idx_fb_status` (`status`, `id`),
  KEY `idx_fb_reporter` (`reporter_type`, `reporter_id`, `id`),
  KEY `idx_fb_type_sev` (`report_type`, `severity`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Quyền quản lý Góp ý / Báo lỗi cho Admin
INSERT INTO `sys_permissions` (`code`, `module`, `name`) VALUES
('system.feedback.manage', 'system', 'Xem và xử lý Góp ý / Báo lỗi hệ thống')
ON DUPLICATE KEY UPDATE `name` = VALUES(`name`), `module` = VALUES(`module`);

INSERT IGNORE INTO `sys_role_permissions` (`role_id`, `permission_id`)
SELECT r.id, p.id
FROM `sys_roles` r
JOIN `sys_permissions` p ON p.code = 'system.feedback.manage'
WHERE r.code = 'SUPER_ADMIN';
