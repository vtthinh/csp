-- =============================================================================
-- 04_enterprise_quymo_pt3.sql
-- Thêm cột quymo trực tiếp vào tbldn1 và cnhq_dossiers (không đổi tên/xóa cột cũ)
-- phục vụ tính phí PT3 không ISO theo biểu phí tblpt5.
-- install_schema.php tự bỏ qua lỗi 1060 nếu cột đã tồn tại.
-- =============================================================================

SET NAMES utf8mb4;

ALTER TABLE `tbldn1`
  ADD COLUMN `quymo` VARCHAR(100) DEFAULT NULL COMMENT 'Quy mô nhân sự DN (tra biểu phí tblpt5 cho PT3 không ISO)' AFTER `quoc_gia`;

ALTER TABLE `cnhq_dossiers`
  ADD COLUMN `quymo` VARCHAR(100) DEFAULT NULL COMMENT 'Quy mô nhân sự DN (tra biểu phí tblpt5 cho PT3 không ISO)' AFTER `ma_so_dn`;

DROP TABLE IF EXISTS `cnhq_enterprise_profiles`;
