Module modSql
    Public Sql_Loc_Theo_HS_Code As String = "SELECT so_ho_so 'Số hồ sơ',ngay_tiep_nhan 'Ngày tiếp nhận',nguoi_xu_ly 'Người xử lý',don_vi_de_nghi_cnhq_vn 'Đơn vị đề nghị CNHQ',
    CONCAT('HS Code: ',ma_hs) AS 'Mã HS',quy_chuan_ky_thuat 'QCVN',so_gcn 'Số Giấy chứng nhận',ngay_cap_gcn 'Ngày cấp GCN' FROM `tblcnhq` 
    WHERE YEAR(ngay_tiep_nhan)=2026 AND ma_hs IN('8517.62.59') AND quy_chuan_ky_thuat LIKE '%QCVN 74:2020/BTTTT%'"
    Public sql_Update_tn_cnhq As String = "UPDATE tblcnhq c
JOIN tbltn t 
  ON c.so_ho_so = t.so_ho_so 
 AND c.ky_hieu = t.ky_hieu
SET
c.ngay_tiep_nhan = t.ngay_tiep_nhan,
c.nguoi_tiep_nhan = t.nguoi_tiep_nhan,
c.don_vi_de_nghi_cnhq_vn = t.don_vi_de_nghi_cnhq_vn,
c.don_vi_de_nghi_cnhq_en = t.don_vi_de_nghi_cnhq_en,
c.ma_so_dn = t.ma_so_dn,
c.dia_chi_dang_ky_kinh_doanh = t.dia_chi_dang_ky_kinh_doanh,
c.email_nhan_hoa_don = t.email_nhan_hoa_don,
c.ten_don_vi_bao_phi = t.ten_don_vi_bao_phi,
c.ma_so_dn_bao_phi = t.ma_so_dn_bao_phi,
c.dia_chi_dkkd_don_vi_bao_phi = t.dia_chi_dkkd_don_vi_bao_phi,
c.nguoi_lien_he = t.nguoi_lien_he,
c.so_dien_thoai = t.so_dien_thoai,
c.nguoi_xu_ly = t.nguoi_xu_ly,
c.nguoi_tham_dinh = t.nguoi_tham_dinh,
c.ten_san_pham_vn = t.ten_san_pham_vn,
c.ten_san_pham_en = t.ten_san_pham_en,
c.thong_tin_bo_sung = t.thong_tin_bo_sung,
c.ma_hs = t.ma_hs,
c.hang_san_xuat_vn = t.hang_san_xuat_vn,
c.hang_san_xuat_en = t.hang_san_xuat_en,
c.nha_may_san_xuat = t.nha_may_san_xuat,
c.dia_chi_noi_san_xuat = t.dia_chi_noi_san_xuat,
c.phuong_thuc_chung_nhan = t.phuong_thuc_chung_nhan,
c.so_gcn_iso_pt1 = t.so_gcn_iso_pt1,
c.ngay_cap_iso_pt1 = t.ngay_cap_iso_pt1,
c.ngay_het_han_iso_pt1 = t.ngay_het_han_iso_pt1,
c.to_chuc_cap_iso_pt1 = t.to_chuc_cap_iso_pt1,
c.so_dang_ky_ktcl_pt7 = t.so_dang_ky_ktcl_pt7,
c.ngay_xac_nhan_dang_ky_ktcl_pt7 = t.ngay_xac_nhan_dang_ky_ktcl_pt7,
c.so_to_khai_hai_quan_pt7 = t.so_to_khai_hai_quan_pt7,
c.ngay_to_khai_hai_quan_pt7 = t.ngay_to_khai_hai_quan_pt7,
c.so_luong_sp_cua_lo_hang_pt7 = t.so_luong_sp_cua_lo_hang_pt7,
c.ghi_chu_thong_tin_lo_hang_pt7 = t.ghi_chu_thong_tin_lo_hang_pt7,
c.ma_nhom_san_pham_ppp = t.ma_nhom_san_pham_ppp,
c.ma_nguon_goc_tl = t.ma_nguon_goc_tl,
c.nguon_goc_nhap_khau_sxtn = t.nguon_goc_nhap_khau_sxtn,
c.nguon_goc_sp_mau = t.nguon_goc_sp_mau,
c.so_ket_qua_do_kiem = t.so_ket_qua_do_kiem,
c.ngay_cap_ket_qua_do = t.ngay_cap_ket_qua_do,
c.ten_don_vi_do_kiem_vn = t.ten_don_vi_do_kiem_vn,
c.ten_don_vi_do_kiem_en = t.ten_don_vi_do_kiem_en,
c.serial_mau_san_pham_do_kiem = t.serial_mau_san_pham_do_kiem,
c.so_gcn = t.so_gcn,
c.so_thong_bao_nop_tien = t.so_thong_bao_nop_tien,
c.ngay_cap_gcn = t.ngay_cap_gcn,
c.ngay_het_han_gcn = t.ngay_het_han_gcn,
c.quy_chuan_ky_thuat = t.quy_chuan_ky_thuat,
c.ghi_chu_qcvn = t.ghi_chu_qcvn,
c.so_serial_phoi_gcn = t.so_serial_phoi_gcn,
c.ngay_an_thong_tin = t.ngay_an_thong_tin,
c.ghi_chu_ve_hieu_luc_gcn = t.ghi_chu_ve_hieu_luc_gcn,
c.gcnthaythe = t.gcnthaythe,
c.loai_chung_chi = t.loai_chung_chi WHERE LEFT(t.so_gcn,1)='A' and c.trang_thai<>'Hoàn thành';"

    Public dong_bo_du_lieu_cu As String = "
INSERT INTO tblcnhq(
    so_ho_so, ngay_tiep_nhan, nguoi_tiep_nhan, don_vi_de_nghi_cnhq_vn, 
    don_vi_de_nghi_cnhq_en, ma_so_dn, dia_chi_dang_ky_kinh_doanh, email_nhan_hoa_don, 
    ten_don_vi_bao_phi, ma_so_dn_bao_phi, dia_chi_dkkd_don_vi_bao_phi, nguoi_lien_he, 
    so_dien_thoai, nguoi_xu_ly, nguoi_tham_dinh, ten_san_pham_vn, ten_san_pham_en, 
    ky_hieu, thong_tin_bo_sung, ma_hs, hang_san_xuat_vn, hang_san_xuat_en, 
    nha_may_san_xuat, dia_chi_noi_san_xuat, phuong_thuc_chung_nhan, so_gcn_iso_pt1, 
    ngay_cap_iso_pt1, ngay_het_han_iso_pt1, to_chuc_cap_iso_pt1, 
    so_dang_ky_ktcl_pt7, ngay_xac_nhan_dang_ky_ktcl_pt7, so_to_khai_hai_quan_pt7, 
    ngay_to_khai_hai_quan_pt7, so_luong_sp_cua_lo_hang_pt7, ghi_chu_thong_tin_lo_hang_pt7, 
    ma_nhom_san_pham_ppp, ma_nguon_goc_tl, nguon_goc_nhap_khau_sxtn, nguon_goc_sp_mau, 
    so_ket_qua_do_kiem, ngay_cap_ket_qua_do, ten_don_vi_do_kiem_vn, 
    ten_don_vi_do_kiem_en, serial_mau_san_pham_do_kiem, so_gcn, 
    so_thong_bao_nop_tien, ngay_cap_gcn, ngay_het_han_gcn, quy_chuan_ky_thuat, 
    ghi_chu_qcvn, so_serial_phoi_gcn, ngay_an_thong_tin, 
    ghi_chu_ve_hieu_luc_gcn, gcnthaythe, loai_chung_chi
)
SELECT 
    t.so_ho_so, t.ngay_tiep_nhan, t.nguoi_tiep_nhan, t.don_vi_de_nghi_cnhq_vn, 
    t.don_vi_de_nghi_cnhq_en, t.ma_so_dn, t.dia_chi_dang_ky_kinh_doanh, t.email_nhan_hoa_don, 
    t.ten_don_vi_bao_phi, t.ma_so_dn_bao_phi, t.dia_chi_dkkd_don_vi_bao_phi, t.nguoi_lien_he, 
    t.so_dien_thoai, t.nguoi_xu_ly, t.nguoi_tham_dinh, t.ten_san_pham_vn, t.ten_san_pham_en, 
    t.ky_hieu, t.thong_tin_bo_sung, t.ma_hs, t.hang_san_xuat_vn, t.hang_san_xuat_en, 
    t.nha_may_san_xuat, t.dia_chi_noi_san_xuat, t.phuong_thuc_chung_nhan, t.so_gcn_iso_pt1, 
    t.ngay_cap_iso_pt1, t.ngay_het_han_iso_pt1, t.to_chuc_cap_iso_pt1, 
    t.so_dang_ky_ktcl_pt7, t.ngay_xac_nhan_dang_ky_ktcl_pt7, t.so_to_khai_hai_quan_pt7, 
    t.ngay_to_khai_hai_quan_pt7, t.so_luong_sp_cua_lo_hang_pt7, t.ghi_chu_thong_tin_lo_hang_pt7, 
    t.ma_nhom_san_pham_ppp, t.ma_nguon_goc_tl, t.nguon_goc_nhap_khau_sxtn, t.nguon_goc_sp_mau, 
    t.so_ket_qua_do_kiem, t.ngay_cap_ket_qua_do, t.ten_don_vi_do_kiem_vn, 
    t.ten_don_vi_do_kiem_en, t.serial_mau_san_pham_do_kiem, t.so_gcn, 
    t.so_thong_bao_nop_tien, t.ngay_cap_gcn, t.ngay_het_han_gcn, t.quy_chuan_ky_thuat, 
    t.ghi_chu_qcvn, t.so_serial_phoi_gcn, t.ngay_an_thong_tin, 
    t.ghi_chu_ve_hieu_luc_gcn, t.gcnthaythe, t.loai_chung_chi
FROM tbltn t
WHERE YEAR(t.ngay_tiep_nhan) = 2026
AND NOT EXISTS (
    SELECT 1 
    FROM tblcnhq c 
    WHERE c.so_gcn = t.so_gcn
);
UPDATE tblcnhq SET ma_nnnn = CAST(SUBSTRING(so_gcn, 2, 4) AS UNSIGNED) 
WHERE LEFT(so_gcn, 1) IN ('A', 'B', 'C') AND SUBSTRING(so_gcn, 2, 4) REGEXP '^[0-9]{4}$';
"
End Module
