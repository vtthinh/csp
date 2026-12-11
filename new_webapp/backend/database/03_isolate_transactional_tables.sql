-- =============================================================================
-- 03_isolate_transactional_tables.sql
-- Tách riêng 4 bảng nghiệp vụ phát sinh của WebApp khỏi 4 bảng VB.NET cũ:
--   1. cnhq_comments        (thay tblykienxl — gắn khóa ngoại dossier_id)
--   2. cnhq_sampling_items  (thay tbllaymau2 — gắn khóa ngoại dossier_id)
--   3. cnhq_serial_blanks   (thay tblserialgcn — kho phôi GCN độc lập)
--   4. cnhq_audit_logs      (thay tbllog — nhật ký WebApp độc lập)
-- Đảm bảo 100% không đụng chạm / không xung đột với app VB.NET đang chạy song song.
-- =============================================================================

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;

-- 23. Ý kiến xử lý nội bộ & Trao đổi doanh nghiệp (tách riêng khỏi tblykienxl)
CREATE TABLE IF NOT EXISTS `cnhq_comments` (
  `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `legacy_ykien_id` INT DEFAULT NULL COMMENT 'Ánh xạ tblykienxl.id phục vụ đồng bộ 1 chiều sau cutover',
  `dossier_id` INT UNSIGNED NOT NULL,
  `so_ho_so` VARCHAR(50) NOT NULL,
  `idtn` INT NOT NULL DEFAULT 0,
  `nguoi_y_kien` VARCHAR(150) NOT NULL DEFAULT '',
  `trang_thai_xl` TINYINT NOT NULL DEFAULT 0 COMMENT '0=Ý kiến nội bộ, 1=Trao đổi doanh nghiệp',
  `y_kien` TEXT NOT NULL,
  `ghi_chu` TEXT DEFAULT NULL,
  `created` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_cmt_legacy` (`legacy_ykien_id`),
  KEY `idx_cmt_dossier` (`dossier_id`),
  KEY `idx_cmt_so_ho_so` (`so_ho_so`),
  CONSTRAINT `fk_cmt_dossier` FOREIGN KEY (`dossier_id`) REFERENCES `cnhq_dossiers` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 24. Danh sách Serial lấy mẫu PT7 (tách riêng khỏi tbllaymau2)
CREATE TABLE IF NOT EXISTS `cnhq_sampling_items` (
  `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `legacy_laymau_id` INT DEFAULT NULL COMMENT 'Ánh xạ tbllaymau2.id phục vụ đồng bộ 1 chiều sau cutover',
  `dossier_id` INT UNSIGNED NOT NULL,
  `so_ho_so` VARCHAR(50) NOT NULL,
  `stt_ky_hieu` INT DEFAULT NULL,
  `id_lo_hang` VARCHAR(100) NOT NULL DEFAULT 'Lô hàng 1',
  `stt` INT NOT NULL DEFAULT 1,
  `ky_hieu` VARCHAR(255) NOT NULL DEFAULT '',
  `serial` VARCHAR(255) NOT NULL DEFAULT '',
  `ghi_chu` TEXT DEFAULT NULL,
  `created` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_samp_legacy` (`legacy_laymau_id`),
  KEY `idx_samp_dossier` (`dossier_id`),
  KEY `idx_samp_so_ho_so` (`so_ho_so`),
  CONSTRAINT `fk_samp_dossier` FOREIGN KEY (`dossier_id`) REFERENCES `cnhq_dossiers` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 25. Kho Serial phôi GCN độc lập của WebApp (tách riêng khỏi tblserialgcn)
CREATE TABLE IF NOT EXISTS `cnhq_serial_blanks` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `legacy_serial_id` INT DEFAULT NULL COMMENT 'Ánh xạ tblserialgcn.id phục vụ đồng bộ 1 chiều sau cutover',
  `so_serial_phoi_gcn` VARCHAR(100) NOT NULL,
  `da_su_dung` TINYINT(1) NOT NULL DEFAULT 0,
  `created` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_sb_code` (`so_serial_phoi_gcn`),
  UNIQUE KEY `uq_sb_legacy` (`legacy_serial_id`),
  KEY `idx_sb_used` (`da_su_dung`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 26. Nhật ký thao tác hệ thống độc lập của WebApp (tách riêng khỏi tbllog)
CREATE TABLE IF NOT EXISTS `cnhq_audit_logs` (
  `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `emaillogin` VARCHAR(120) NOT NULL DEFAULT '',
  `action` TEXT NOT NULL,
  `bang` VARCHAR(120) NOT NULL DEFAULT '',
  `version` VARCHAR(50) NOT NULL DEFAULT '4.0.0-web',
  `biosserial` VARCHAR(120) NOT NULL DEFAULT '',
  `created` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `idx_al_email` (`emaillogin`),
  KEY `idx_al_bang` (`bang`),
  KEY `idx_al_created` (`created`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET FOREIGN_KEY_CHECKS = 1;
