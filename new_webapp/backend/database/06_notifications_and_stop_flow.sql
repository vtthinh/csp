-- ============================================================================
-- 06_notifications_and_stop_flow.sql
-- Tạo bảng thông báo realtime/polling (cnhq_notifications)
-- Hỗ trợ badge số màu đỏ trên Topbar & Sidebar và thông báo snack mép phải.
-- ============================================================================

SET NAMES utf8mb4;

CREATE TABLE IF NOT EXISTS `cnhq_notifications` (
  `id`           BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `user_id`      INT NOT NULL COMMENT 'FK logic -> tblcanbo.id (người nhận thông báo)',
  `dossier_id`   BIGINT UNSIGNED NULL COMMENT 'FK logic -> cnhq_dossiers.id',
  `so_ho_so`     VARCHAR(60) NULL,
  `category`     VARCHAR(40) NOT NULL DEFAULT 'dossier' COMMENT 'dossier | approval | transfer | system',
  `event_type`   VARCHAR(60) NOT NULL COMMENT 'STOP_REQUEST, STOP_APPROVED, RESUME_REQUEST, COMBO_CHANGED, TDNB_SUBMIT, ...',
  `title`        VARCHAR(255) NOT NULL,
  `message`      TEXT NOT NULL,
  `link_url`     VARCHAR(255) NULL,
  `is_read`      TINYINT(1) NOT NULL DEFAULT 0,
  `actor_id`     INT NULL,
  `actor_name`   VARCHAR(150) NULL,
  `created_at`   DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `read_at`      DATETIME NULL,
  PRIMARY KEY (`id`),
  KEY `idx_notif_user_read` (`user_id`, `is_read`, `id`),
  KEY `idx_notif_user_cat` (`user_id`, `category`, `is_read`),
  KEY `idx_notif_dossier` (`dossier_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
