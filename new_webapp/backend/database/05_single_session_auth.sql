-- =============================================================================
-- 05_single_session_auth.sql
-- Bổ sung 2 cột trên sys_user_auth để duy trì tối đa 1 phiên đăng nhập / tài khoản
-- và tự động hết hạn phiên khi không thao tác quá 10 phút.
-- install_schema.php tự bỏ qua lỗi 1060 nếu cột đã tồn tại.
-- =============================================================================

SET NAMES utf8mb4;

ALTER TABLE `sys_user_auth`
  ADD COLUMN `active_session_token` VARCHAR(64) DEFAULT NULL AFTER `last_user_agent`;

ALTER TABLE `sys_user_auth`
  ADD COLUMN `last_activity_at` DATETIME DEFAULT NULL AFTER `active_session_token`;
