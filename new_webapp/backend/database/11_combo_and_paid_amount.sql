-- ============================================================================
-- 11_combo_and_paid_amount.sql
-- Bổ sung trường thu tiền trước cho Combo 1 phần / Combo toàn phần
-- và Số tiền thực tế đã thu trên Thông báo nộp tiền (đối chiếu thu đủ).
-- ============================================================================

SET NAMES utf8mb4;

ALTER TABLE `cnhq_dossiers`
  ADD COLUMN `combo_so_hoa_don` VARCHAR(100) DEFAULT NULL AFTER `combo_dg`;

ALTER TABLE `cnhq_dossiers`
  ADD COLUMN `combo_ngay_thu` DATE DEFAULT NULL AFTER `combo_so_hoa_don`;

ALTER TABLE `cnhq_fee_notices`
  ADD COLUMN `so_tien_da_thu` DECIMAL(15,2) DEFAULT NULL AFTER `paid_at`;
