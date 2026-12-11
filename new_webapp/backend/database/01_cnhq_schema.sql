-- ============================================================================
-- 01_cnhq_schema.sql
-- Kiến trúc CSDL chuẩn hóa cho Web App Chứng nhận Hợp quy (CNHQ)
-- Tương thích: MariaDB 10.11+ & MySQL 8.0+ (InnoDB, utf8mb4_unicode_ci)
-- NGUYÊN TẮC: KHÔNG ALTER / DROP bất kỳ bảng tbl* cũ nào.
-- ============================================================================

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;

-- ============================================================================
-- PHẦN A: HỆ BẢNG NGHIỆP VỤ CHUẨN HÓA (cnhq_*)
-- ============================================================================

-- 1. Hồ sơ chứng nhận hợp quy (1 dòng / so_ho_so)
CREATE TABLE IF NOT EXISTS `cnhq_dossiers` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `so_ho_so` VARCHAR(50) NOT NULL COMMENT 'Số hồ sơ duy nhất (VD: 0001/2026/MB)',
  `so_tbg` VARCHAR(60) DEFAULT NULL COMMENT 'Số thông báo giá',
  `ma_i` CHAR(1) NOT NULL DEFAULT 'A' COMMENT 'A=MB, B=MN, C=MT, Q=TEST',
  `ngay_dang_ky` DATE DEFAULT NULL COMMENT 'Map từ tblcnhq.ngay_tiep_nhan (Ngày đăng ký)',
  `ngay_tiep_nhan` DATE DEFAULT NULL COMMENT 'Map từ tblcnhq.ngay_tiep_nhan_2 (Ngày tiếp nhận chính thức)',
  `ngay_hs_hop_le` DATE DEFAULT NULL COMMENT 'Ngày xác nhận hồ sơ hợp lệ',
  `nguoi_tiep_nhan_id` INT DEFAULT NULL COMMENT 'Tham chiếu tblcanbo.id',
  `nguoi_tiep_nhan` VARCHAR(120) DEFAULT NULL COMMENT 'Snapshot họ tên người tiếp nhận',
  `hinh_thuc_nop_hs` VARCHAR(50) NOT NULL DEFAULT 'Trực tiếp',
  `loaihinh_dn_cnhq` VARCHAR(100) DEFAULT NULL COMMENT 'Chứng nhận mới / mở rộng / lại',
  `hsgom` TEXT DEFAULT NULL COMMENT 'Danh sách thành phần hồ sơ nộp',
  `tra_kq_tai` VARCHAR(100) DEFAULT NULL COMMENT 'Địa điểm trả kết quả',
  `hinh_thuc_tra` VARCHAR(100) DEFAULT NULL COMMENT 'Hình thức trả kết quả',
  `hinhthuc_combo` VARCHAR(50) NOT NULL DEFAULT 'Không Combo' COMMENT 'Không Combo / Combo 1 phần / Combo toàn phần',
  `combo_hd` VARCHAR(100) DEFAULT NULL COMMENT 'Số hợp đồng Combo (legacy)',
  `combo_dg` DECIMAL(15,2) DEFAULT NULL COMMENT 'Đơn giá Combo (legacy)',
  `qrcode` VARCHAR(64) DEFAULT NULL COMMENT 'MD5 QR phiếu tiếp nhận',
  `ghichu` TEXT DEFAULT NULL COMMENT 'Ghi chú chung hồ sơ',
  -- Snapshot Doanh nghiệp đề nghị CNHQ (tbldn1)
  `dn1_id` INT DEFAULT NULL COMMENT 'Tham chiếu tbldn1.id',
  `don_vi_de_nghi_cnhq_vn` VARCHAR(500) DEFAULT NULL,
  `don_vi_de_nghi_cnhq_en` VARCHAR(500) DEFAULT NULL,
  `ma_so_dn` VARCHAR(50) DEFAULT NULL,
  `quymo` VARCHAR(100) DEFAULT NULL COMMENT 'Quy mô nhân sự DN (tra biểu phí tblpt5 cho PT3 không ISO)',
  `dia_chi_dang_ky_kinh_doanh` TEXT DEFAULT NULL,
  `dia_chi_en` TEXT DEFAULT NULL,
  `email_nhan_hoa_don` VARCHAR(255) DEFAULT NULL,
  -- Snapshot Đơn vị báo phí (tbldn2)
  `dn2_id` INT DEFAULT NULL COMMENT 'Tham chiếu tbldn2.id',
  `ten_don_vi_bao_phi` VARCHAR(500) DEFAULT NULL,
  `ma_so_dn_bao_phi` VARCHAR(50) DEFAULT NULL,
  `dia_chi_dkkd_don_vi_bao_phi` TEXT DEFAULT NULL,
  `email_dvbp` VARCHAR(255) DEFAULT NULL,
  -- Snapshot Người liên hệ (tbldn3)
  `dn3_id` INT DEFAULT NULL COMMENT 'Tham chiếu tbldn3.id',
  `nguoi_lien_he` VARCHAR(255) DEFAULT NULL,
  `so_dien_thoai` VARCHAR(50) DEFAULT NULL,
  `email_nlh` VARCHAR(255) DEFAULT NULL,
  `cccd` VARCHAR(50) DEFAULT NULL,
  -- Phân công xử lý & Hạn xử lý
  `nguoi_giao_id` INT DEFAULT NULL COMMENT 'Tham chiếu tblcanbo.id',
  `nguoigiao` VARCHAR(120) DEFAULT NULL,
  `ngay_giao_xu_ly` DATE DEFAULT NULL COMMENT 'Map từ tblcnhq.ngaygiaoxuly',
  `nguoi_xu_ly_id` INT DEFAULT NULL COMMENT 'Tham chiếu tblcanbo.id',
  `nguoi_xu_ly` VARCHAR(120) DEFAULT NULL,
  `email_nxl` VARCHAR(120) DEFAULT NULL,
  `nguoi_tham_dinh_id` INT DEFAULT NULL COMMENT 'Tham chiếu tblcanbo.id',
  `nguoi_tham_dinh` VARCHAR(120) DEFAULT NULL,
  `email_ntd` VARCHAR(120) DEFAULT NULL,
  `deadline` DATE DEFAULT NULL,
  `deadline_new` DATE DEFAULT NULL COMMENT 'Hạn gia hạn đang chờ duyệt (reset NULL sau khi xử lý)',
  `ngay_luan_chuyen` DATE DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_dossier_so_ho_so` (`so_ho_so`),
  KEY `idx_dossier_ma_i` (`ma_i`),
  KEY `idx_dossier_ngay_dk` (`ngay_dang_ky`),
  KEY `idx_dossier_ma_so_dn` (`ma_so_dn`),
  KEY `idx_dossier_nxl` (`nguoi_xu_ly_id`),
  KEY `idx_dossier_ntd` (`nguoi_tham_dinh_id`),
  KEY `idx_dossier_deadline` (`deadline`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 2. Đoàn đánh giá & Lấy mẫu hiện trường (1-N theo hồ sơ)
CREATE TABLE IF NOT EXISTS `cnhq_evaluations` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `dossier_id` INT UNSIGNED NOT NULL,
  `dia_chi_danh_gia` TEXT DEFAULT NULL,
  `nguoi_giao_dg_id` INT DEFAULT NULL,
  `nguoigiaodg` VARCHAR(120) DEFAULT NULL,
  `nguoi_de_xuat_id` INT DEFAULT NULL,
  `nguoidexuat` VARCHAR(120) DEFAULT NULL,
  `phu_trach_bp_id` INT DEFAULT NULL,
  `phutrachbp` VARCHAR(120) DEFAULT NULL,
  `truong_doan_id` INT DEFAULT NULL,
  `truongdoan` VARCHAR(120) DEFAULT NULL,
  `email_td` VARCHAR(120) DEFAULT NULL,
  `thanh_vien_id` INT DEFAULT NULL,
  `thanhvien` VARCHAR(120) DEFAULT NULL,
  `email_tv` VARCHAR(120) DEFAULT NULL,
  `lai_xe_id` INT DEFAULT NULL,
  `laixe` VARCHAR(120) DEFAULT 'Không sử dụng xe Trung tâm',
  `email_lx` VARCHAR(120) DEFAULT NULL,
  `nguoi_dai_dien` VARCHAR(255) DEFAULT NULL,
  `dai_dien_lay_mau` VARCHAR(255) DEFAULT NULL,
  `ngay_danh_gia` DATE DEFAULT NULL COMMENT 'Map từ tblcnhq.ngaydg',
  `ngay_hoan_thanh_dg` DATE DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `idx_eval_dossier` (`dossier_id`),
  KEY `idx_eval_ngay_dg` (`ngay_danh_gia`),
  CONSTRAINT `fk_eval_dossier` FOREIGN KEY (`dossier_id`) REFERENCES `cnhq_dossiers` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 3. Đợt đề nghị phê duyệt & gom nhóm TBP (thay cơ chế idpheduyet timestamp)
CREATE TABLE IF NOT EXISTS `cnhq_approval_batches` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `dossier_id` INT UNSIGNED NOT NULL,
  `batch_code` VARCHAR(80) NOT NULL COMMENT 'Map từ idpheduyet cũ hoặc mã batch duy nhất mới',
  `trang_thai` VARCHAR(80) NOT NULL DEFAULT 'Đăng ký mới',
  `trang_thai_json` LONGTEXT DEFAULT NULL COMMENT 'JSON lịch sử chuyển trạng thái',
  `ngay_de_nghi_cap_gcn` DATE DEFAULT NULL,
  `so_lan_chuyen_tdnb` INT UNSIGNED NOT NULL DEFAULT 0,
  `time_gui_tdtt` DATETIME DEFAULT NULL,
  `nguoi_tham_dinh_2_id` INT DEFAULT NULL COMMENT 'Cán bộ TĐTT duyệt đợt',
  `nguoi_tham_dinh_2` VARCHAR(120) DEFAULT NULL,
  `so_lan_thu_hoi_pd` INT UNSIGNED NOT NULL DEFAULT 0,
  `is_read` TINYINT(1) NOT NULL DEFAULT 0 COMMENT 'Map từ tblcnhq.dadoc',
  `nhac_nho` TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `last_edit_by_id` INT DEFAULT NULL,
  `last_edit` VARCHAR(120) DEFAULT NULL,
  `ghichu_update` TEXT DEFAULT NULL COMMENT 'Map từ tblcnhq.ghichuupdate',
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_batch_dossier_code` (`dossier_id`, `batch_code`),
  KEY `idx_batch_code` (`batch_code`),
  KEY `idx_batch_trang_thai` (`trang_thai`),
  KEY `idx_batch_time_tdtt` (`time_gui_tdtt`),
  CONSTRAINT `fk_batch_dossier` FOREIGN KEY (`dossier_id`) REFERENCES `cnhq_dossiers` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 4. Danh sách Sản phẩm / Ký hiệu trong hồ sơ (1-1 với tblcnhq.id qua legacy_cnhq_id)
CREATE TABLE IF NOT EXISTS `cnhq_products` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `legacy_cnhq_id` INT DEFAULT NULL COMMENT 'Ánh xạ 1-1 với tblcnhq.id phục vụ ETL idempotent',
  `dossier_id` INT UNSIGNED NOT NULL,
  `batch_id` INT UNSIGNED DEFAULT NULL,
  `stt` INT NOT NULL DEFAULT 1,
  `tensp_id` INT DEFAULT NULL COMMENT 'Tham chiếu tùy chọn tbltensp.id',
  `ten_san_pham_vn` VARCHAR(500) DEFAULT NULL,
  `ten_san_pham_en` VARCHAR(500) DEFAULT NULL,
  `ky_hieu` VARCHAR(255) DEFAULT NULL,
  `nhanhieu` VARCHAR(255) DEFAULT NULL,
  `thong_tin_bo_sung` TEXT DEFAULT NULL,
  `ma_hs` VARCHAR(50) DEFAULT NULL,
  `hsx_id` INT DEFAULT NULL COMMENT 'Tham chiếu tùy chọn tblhsx1.id',
  `hang_san_xuat_vn` VARCHAR(500) DEFAULT NULL,
  `hang_san_xuat_en` VARCHAR(500) DEFAULT NULL,
  `phuong_thuc_chung_nhan` VARCHAR(20) NOT NULL DEFAULT '' COMMENT '1, 3, 5, 7',
  `nguon_goc_nhap_khau_sxtn` VARCHAR(100) DEFAULT NULL,
  `ma_loai_hinh_s` VARCHAR(10) NOT NULL DEFAULT 'A' COMMENT 'Map từ tblcnhq.loaihinh_cnhq (Mã S)',
  `ma_nhom_san_pham_ppp` VARCHAR(20) DEFAULT NULL,
  `ma_nguon_goc_tl` VARCHAR(20) DEFAULT NULL,
  `quy_chuan_ky_thuat` TEXT DEFAULT NULL COMMENT 'Cache chuỗi QCVN (nguồn chuẩn ở cnhq_product_qcvns)',
  `ghi_chu_qcvn` TEXT DEFAULT NULL,
  `trang_thai` VARCHAR(80) NOT NULL DEFAULT 'Đăng ký mới',
  `cap_gcn` TINYINT(1) NOT NULL DEFAULT 1,
  `cap_tbp` TINYINT(1) NOT NULL DEFAULT 1,
  `is_selected` TINYINT(1) NOT NULL DEFAULT 1 COMMENT 'Map từ tblcnhq.Chọn',
  `is_ticked` TINYINT(1) NOT NULL DEFAULT 0 COMMENT 'Map từ tblcnhq.Tick',
  `last_edit_by_id` INT DEFAULT NULL,
  `last_edit` VARCHAR(120) DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_product_legacy_id` (`legacy_cnhq_id`),
  KEY `idx_product_dossier` (`dossier_id`),
  KEY `idx_product_batch` (`batch_id`),
  KEY `idx_product_trang_thai` (`trang_thai`),
  KEY `idx_product_ky_hieu` (`ky_hieu`),
  KEY `idx_product_ma_hs` (`ma_hs`),
  KEY `idx_product_pt` (`phuong_thuc_chung_nhan`),
  CONSTRAINT `fk_product_dossier` FOREIGN KEY (`dossier_id`) REFERENCES `cnhq_dossiers` (`id`) ON DELETE CASCADE,
  CONSTRAINT `fk_product_batch` FOREIGN KEY (`batch_id`) REFERENCES `cnhq_approval_batches` (`id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 5. Chuẩn hóa 1-N danh sách QCVN của từng sản phẩm
CREATE TABLE IF NOT EXISTS `cnhq_product_qcvns` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `product_id` INT UNSIGNED NOT NULL,
  `qcvn_id` INT DEFAULT NULL COMMENT 'Tham chiếu tblqcvn.id',
  `qcvn_code` VARCHAR(180) NOT NULL COMMENT 'Mã QCVN đã TRIM chuẩn',
  `sort_order` SMALLINT UNSIGNED NOT NULL DEFAULT 1,
  PRIMARY KEY (`id`),
  KEY `idx_pq_product` (`product_id`),
  KEY `idx_pq_code` (`qcvn_code`),
  CONSTRAINT `fk_pq_product` FOREIGN KEY (`product_id`) REFERENCES `cnhq_products` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 6. Chuẩn hóa 1-N Nhà máy sản xuất & Chứng chỉ ISO (tách khỏi chuỗi #*)
CREATE TABLE IF NOT EXISTS `cnhq_product_factories` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `product_id` INT UNSIGNED NOT NULL,
  `chung_chi_id` INT DEFAULT NULL COMMENT 'Tham chiếu tblchungchi.id',
  `sort_order` SMALLINT UNSIGNED NOT NULL DEFAULT 1,
  `nha_may_san_xuat` VARCHAR(500) DEFAULT NULL,
  `dia_chi_noi_san_xuat` TEXT DEFAULT NULL,
  `so_gcn_iso_pt1` VARCHAR(255) DEFAULT NULL,
  `ngay_cap_iso_pt1` DATE DEFAULT NULL,
  `ngay_het_han_iso_pt1` DATE DEFAULT NULL,
  `raw_ngay_cap_iso` VARCHAR(100) DEFAULT NULL COMMENT 'Bảo toàn chuỗi gốc nếu dữ liệu cũ không parse được DATE',
  `raw_ngay_het_han_iso` VARCHAR(100) DEFAULT NULL COMMENT 'Bảo toàn chuỗi gốc nếu dữ liệu cũ không parse được DATE',
  `to_chuc_cap_iso_pt1` VARCHAR(500) DEFAULT NULL,
  `loai_chung_chi` VARCHAR(150) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `idx_pf_product` (`product_id`),
  KEY `idx_pf_so_iso` (`so_gcn_iso_pt1`),
  CONSTRAINT `fk_pf_product` FOREIGN KEY (`product_id`) REFERENCES `cnhq_products` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 7. Chi tiết Lô hàng Phương thức 7 (1-1 với sản phẩm PT7)
CREATE TABLE IF NOT EXISTS `cnhq_product_pt7_lots` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `product_id` INT UNSIGNED NOT NULL,
  `so_dang_ky_ktcl_pt7` VARCHAR(255) DEFAULT NULL,
  `ngay_xac_nhan_dang_ky_ktcl_pt7` DATE DEFAULT NULL,
  `so_luong_sp_cua_lo_hang_pt7` INT UNSIGNED DEFAULT NULL,
  `ghi_chu_thong_tin_lo_hang_pt7` TEXT DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_pt7_product` (`product_id`),
  KEY `idx_pt7_dk_ktcl` (`so_dang_ky_ktcl_pt7`),
  CONSTRAINT `fk_pt7_product` FOREIGN KEY (`product_id`) REFERENCES `cnhq_products` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 8. Danh sách Tờ khai hải quan & Hóa đơn lô hàng PT7 (1-N tách khỏi #*)
CREATE TABLE IF NOT EXISTS `cnhq_product_pt7_docs` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `pt7_lot_id` INT UNSIGNED NOT NULL,
  `doc_type` ENUM('TKHQ', 'HOA_DON') NOT NULL,
  `so_chung_tu` VARCHAR(255) DEFAULT NULL,
  `ngay_chung_tu` DATE DEFAULT NULL,
  `raw_ngay_chung_tu` VARCHAR(100) DEFAULT NULL COMMENT 'Bảo toàn chuỗi ngày gốc nếu không parse được',
  `sort_order` SMALLINT UNSIGNED NOT NULL DEFAULT 1,
  PRIMARY KEY (`id`),
  KEY `idx_pt7_doc_lot` (`pt7_lot_id`, `doc_type`),
  CONSTRAINT `fk_pt7_doc_lot` FOREIGN KEY (`pt7_lot_id`) REFERENCES `cnhq_product_pt7_lots` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 9. Chuẩn hóa 1-N Kết quả đo kiểm (tách khỏi chuỗi #*)
CREATE TABLE IF NOT EXISTS `cnhq_product_test_reports` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `product_id` INT UNSIGNED NOT NULL,
  `dvdk_id` INT DEFAULT NULL COMMENT 'Tham chiếu tbldvdk.id',
  `sort_order` SMALLINT UNSIGNED NOT NULL DEFAULT 1,
  `ten_don_vi_do_kiem_vn` VARCHAR(500) DEFAULT NULL,
  `ten_don_vi_do_kiem_en` VARCHAR(500) DEFAULT NULL,
  `nguon_goc_sp_mau` VARCHAR(255) DEFAULT NULL,
  `serial_mau_san_pham_do_kiem` VARCHAR(255) DEFAULT NULL,
  `so_ket_qua_do_kiem` VARCHAR(255) DEFAULT NULL,
  `ngay_cap_ket_qua_do` DATE DEFAULT NULL,
  `raw_ngay_cap_kqdk` VARCHAR(100) DEFAULT NULL COMMENT 'Bảo toàn chuỗi ngày gốc nếu không parse được',
  PRIMARY KEY (`id`),
  KEY `idx_ptr_product` (`product_id`),
  KEY `idx_ptr_so_kqdk` (`so_ket_qua_do_kiem`),
  CONSTRAINT `fk_ptr_product` FOREIGN KEY (`product_id`) REFERENCES `cnhq_products` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 10. Giấy chứng nhận hợp quy, Phôi & Trạng thái đồng bộ Portal (1-1 với sản phẩm)
CREATE TABLE IF NOT EXISTS `cnhq_certificates` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `product_id` INT UNSIGNED NOT NULL,
  `ma_i` CHAR(1) DEFAULT NULL,
  `ma_nnnn` INT UNSIGNED DEFAULT NULL,
  `so_gcn` VARCHAR(100) DEFAULT NULL,
  `is_temp_gcn` TINYINT(1) NOT NULL DEFAULT 1 COMMENT '1=Số tạm T..., 0=Số chính thức A/B/C/Q...',
  `ngay_cap_gcn` DATE DEFAULT NULL,
  `ngay_het_han_gcn` DATE DEFAULT NULL COMMENT 'PT3=+5 năm - 1 ngày; PT7=NULL',
  `serial_phoi_id` INT DEFAULT NULL COMMENT 'Tham chiếu tblserialgcn.id',
  `so_serial_phoi_gcn` VARCHAR(100) DEFAULT NULL,
  `ngay_an_thong_tin` DATE DEFAULT NULL,
  `ghi_chu_ve_hieu_luc_gcn` TEXT DEFAULT NULL,
  `gcn_thay_the` VARCHAR(111) DEFAULT NULL,
  `sync_status` TINYINT(1) NOT NULL DEFAULT 0 COMMENT '0: Chưa đồng bộ, 1: Đã đồng bộ, 2: Lỗi đồng bộ',
  `synced_at` DATETIME DEFAULT NULL,
  `sync_error` TEXT DEFAULT NULL,
  `synced_gcn` VARCHAR(255) DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_cert_product` (`product_id`),
  UNIQUE KEY `uq_cert_so_gcn` (`so_gcn`),
  UNIQUE KEY `uq_cert_serial_phoi` (`so_serial_phoi_gcn`),
  KEY `idx_cert_ngay_cap` (`ngay_cap_gcn`),
  KEY `idx_cert_sync_status` (`sync_status`),
  KEY `idx_cert_ma_i_nnnn` (`ma_i`, `ma_nnnn`),
  CONSTRAINT `fk_cert_product` FOREIGN KEY (`product_id`) REFERENCES `cnhq_products` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 11. Thông báo nộp tiền (TBP), Thanh toán & Hóa đơn VAT (1-1 với đợt duyệt)
CREATE TABLE IF NOT EXISTS `cnhq_fee_notices` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `dossier_id` INT UNSIGNED NOT NULL,
  `batch_id` INT UNSIGNED DEFAULT NULL,
  `so_tbp_legacy` INT NOT NULL DEFAULT 0 COMMENT 'Map từ tblcnhq.so_tbp',
  `so_thong_bao_nop_tien` VARCHAR(100) DEFAULT NULL,
  `is_draft` TINYINT(1) NOT NULL DEFAULT 1 COMMENT '1=Dự thảo /DT, 0=Chính thức /BP-xx',
  `ngay_tbp` DATE DEFAULT NULL,
  `ghi_chu_tbp` TEXT DEFAULT NULL,
  `tong_truoc_vat` DECIMAL(15,2) NOT NULL DEFAULT 0.00,
  `vat_rate` DECIMAL(5,2) NOT NULL DEFAULT 10.00,
  `tien_vat` DECIMAL(15,2) NOT NULL DEFAULT 0.00,
  `tong_sau_vat` DECIMAL(15,2) NOT NULL DEFAULT 0.00,
  `so_hoa_don` VARCHAR(100) DEFAULT NULL,
  `ngay_hoa_don` DATE DEFAULT NULL,
  `thanhtoan` VARCHAR(100) DEFAULT NULL,
  `paid_at` DATETIME DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_fee_batch` (`batch_id`),
  KEY `idx_fee_dossier` (`dossier_id`),
  KEY `idx_fee_so_tbp` (`so_thong_bao_nop_tien`),
  KEY `idx_fee_ngay_tbp` (`ngay_tbp`),
  KEY `idx_fee_ngay_hd` (`ngay_hoa_don`),
  CONSTRAINT `fk_fee_dossier` FOREIGN KEY (`dossier_id`) REFERENCES `cnhq_dossiers` (`id`) ON DELETE CASCADE,
  CONSTRAINT `fk_fee_batch` FOREIGN KEY (`batch_id`) REFERENCES `cnhq_approval_batches` (`id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 12. Chi tiết khoản phí (thay thế chuẩn hóa cho tblbaophi)
CREATE TABLE IF NOT EXISTS `cnhq_fee_notice_items` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `legacy_baophi_id` INT DEFAULT NULL COMMENT 'Ánh xạ tblbaophi.id phục vụ ETL idempotent',
  `fee_notice_id` INT UNSIGNED NOT NULL,
  `is_active` TINYINT(1) NOT NULL DEFAULT 1 COMMENT 'Map từ tblbaophi.Tick',
  `stt` VARCHAR(20) DEFAULT NULL,
  `loaiphi` VARCHAR(500) NOT NULL,
  `dongia` DECIMAL(15,2) DEFAULT NULL,
  `soluong` DECIMAL(10,2) DEFAULT NULL,
  `thanhtien` DECIMAL(15,2) DEFAULT NULL,
  `sl1` INT DEFAULT NULL,
  `dot1` DECIMAL(15,2) DEFAULT NULL,
  `sl2` INT DEFAULT NULL,
  `dot2` DECIMAL(15,2) DEFAULT NULL,
  `ghichu` TEXT DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_fni_legacy_id` (`legacy_baophi_id`),
  KEY `idx_fni_notice` (`fee_notice_id`),
  CONSTRAINT `fk_fni_notice` FOREIGN KEY (`fee_notice_id`) REFERENCES `cnhq_fee_notices` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 13. Bộ đếm nguyên tử (chống Race Condition 100% bằng SELECT ... FOR UPDATE)
CREATE TABLE IF NOT EXISTS `cnhq_counters` (
  `counter_key` VARCHAR(64) NOT NULL COMMENT 'VD: SO_HO_SO:MB, SO_GCN:A, SO_TBP:MB, MA_QUAN_LY:VN',
  `nam` SMALLINT UNSIGNED NOT NULL DEFAULT 0 COMMENT 'Năm cấp số (0 nếu đếm liên tục không reset theo năm)',
  `current_value` INT UNSIGNED NOT NULL DEFAULT 0,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`counter_key`, `nam`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 14. Lịch sử chuyển trạng thái & audit nghiệp vụ bất biến
CREATE TABLE IF NOT EXISTS `cnhq_status_history` (
  `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `dossier_id` INT UNSIGNED NOT NULL,
  `batch_id` INT UNSIGNED DEFAULT NULL,
  `product_id` INT UNSIGNED DEFAULT NULL,
  `from_status` VARCHAR(80) DEFAULT NULL,
  `to_status` VARCHAR(80) NOT NULL,
  `action` VARCHAR(64) NOT NULL COMMENT 'VD: CREATE, RECEIVE, ASSIGN, SUBMIT_TDNB, APPROVE_TDTT...',
  `actor_id` INT DEFAULT NULL COMMENT 'tblcanbo.id',
  `actor_name` VARCHAR(120) DEFAULT NULL,
  `reason` TEXT DEFAULT NULL,
  `meta_json` LONGTEXT DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `idx_hist_dossier` (`dossier_id`),
  KEY `idx_hist_batch` (`batch_id`),
  KEY `idx_hist_created` (`created_at`),
  CONSTRAINT `fk_hist_dossier` FOREIGN KEY (`dossier_id`) REFERENCES `cnhq_dossiers` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 15. Ghi nhận dữ liệu lệch chuẩn khi chạy ETL migrate_tblcnhq.php
CREATE TABLE IF NOT EXISTS `cnhq_migration_anomalies` (
  `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `run_id` VARCHAR(40) NOT NULL,
  `source_table` VARCHAR(64) NOT NULL,
  `source_id` INT DEFAULT NULL,
  `so_ho_so` VARCHAR(100) DEFAULT NULL,
  `anomaly_type` VARCHAR(80) NOT NULL COMMENT 'INVALID_DATE, DELIMITER_MISMATCH, DUPLICATE_STT, DUPLICATE_TBP...',
  `column_name` VARCHAR(100) DEFAULT NULL,
  `raw_value` TEXT DEFAULT NULL,
  `detail` TEXT DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `idx_anom_run` (`run_id`),
  KEY `idx_anom_type` (`anomaly_type`),
  KEY `idx_anom_source` (`source_table`, `source_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 16. Cấu hình hệ thống số hóa (thay Windows Registry & giá trị hardcode)
CREATE TABLE IF NOT EXISTS `cnhq_settings` (
  `setting_key` VARCHAR(100) NOT NULL,
  `setting_value` TEXT DEFAULT NULL,
  `value_type` ENUM('string', 'int', 'decimal', 'bool', 'json') NOT NULL DEFAULT 'string',
  `group_name` VARCHAR(50) NOT NULL DEFAULT 'general',
  `description` VARCHAR(255) DEFAULT NULL,
  `updated_by` INT DEFAULT NULL,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`setting_key`),
  KEY `idx_settings_group` (`group_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- ============================================================================
-- PHẦN B: HỆ BẢNG PHÂN QUYỀN RBAC & XÁC THỰC MỚI (sys_*)
-- Không sửa cấu trúc bảng tblcanbo cũ; liên kết qua canbo_id = tblcanbo.id
-- ============================================================================

-- 17. Metadata xác thực người dùng (giữ mật khẩu MD5 tại tblcanbo.password)
CREATE TABLE IF NOT EXISTS `sys_user_auth` (
  `canbo_id` INT NOT NULL COMMENT 'Ánh xạ 1-1 với tblcanbo.id',
  `must_change_password` TINYINT(1) NOT NULL DEFAULT 0,
  `failed_attempts` TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `locked_until` DATETIME DEFAULT NULL,
  `last_login_at` DATETIME DEFAULT NULL,
  `last_login_ip` VARCHAR(45) DEFAULT NULL,
  `last_user_agent` VARCHAR(255) DEFAULT NULL,
  `active_session_token` VARCHAR(64) DEFAULT NULL,
  `last_activity_at` DATETIME DEFAULT NULL,
  `password_changed_at` DATETIME DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` TIMESTAMP NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`canbo_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 18. Danh mục 9 Vai trò chuẩn
CREATE TABLE IF NOT EXISTS `sys_roles` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `code` VARCHAR(50) NOT NULL,
  `name` VARCHAR(150) NOT NULL,
  `description` VARCHAR(255) DEFAULT NULL,
  `default_data_scope` ENUM('ALL', 'MULTI_REGION', 'REGION', 'OWN') NOT NULL DEFAULT 'OWN',
  `is_system` TINYINT(1) NOT NULL DEFAULT 1,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_role_code` (`code`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 19. Danh mục Mã quyền chi tiết (RBAC_MATRIX.md)
CREATE TABLE IF NOT EXISTS `sys_permissions` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `code` VARCHAR(100) NOT NULL,
  `module` VARCHAR(50) NOT NULL,
  `name` VARCHAR(200) NOT NULL,
  `description` VARCHAR(255) DEFAULT NULL,
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_perm_code` (`code`),
  KEY `idx_perm_module` (`module`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 20. Ánh xạ Vai trò <-> Quyền
CREATE TABLE IF NOT EXISTS `sys_role_permissions` (
  `role_id` INT UNSIGNED NOT NULL,
  `permission_id` INT UNSIGNED NOT NULL,
  PRIMARY KEY (`role_id`, `permission_id`),
  CONSTRAINT `fk_rp_role` FOREIGN KEY (`role_id`) REFERENCES `sys_roles` (`id`) ON DELETE CASCADE,
  CONSTRAINT `fk_rp_perm` FOREIGN KEY (`permission_id`) REFERENCES `sys_permissions` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 21. Gán Vai trò cho Cán bộ (1 cán bộ có thể mang nhiều vai trò)
CREATE TABLE IF NOT EXISTS `sys_user_roles` (
  `canbo_id` INT NOT NULL COMMENT 'Tham chiếu tblcanbo.id',
  `role_id` INT UNSIGNED NOT NULL,
  `assigned_by` INT DEFAULT NULL,
  `assigned_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`canbo_id`, `role_id`),
  KEY `idx_ur_role` (`role_id`),
  CONSTRAINT `fk_ur_role` FOREIGN KEY (`role_id`) REFERENCES `sys_roles` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 22. Ghi đè quyền đặc thù theo từng Cán bộ (GRANT hoặc REVOKE từng permission lẻ)
CREATE TABLE IF NOT EXISTS `sys_user_permission_overrides` (
  `canbo_id` INT NOT NULL COMMENT 'Tham chiếu tblcanbo.id',
  `permission_id` INT UNSIGNED NOT NULL,
  `effect` ENUM('ALLOW', 'DENY') NOT NULL DEFAULT 'ALLOW',
  `note` VARCHAR(255) DEFAULT NULL,
  `updated_by` INT DEFAULT NULL,
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`canbo_id`, `permission_id`),
  CONSTRAINT `fk_upo_perm` FOREIGN KEY (`permission_id`) REFERENCES `sys_permissions` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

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
