Public Class frmCopySp
    Private Sub frmCopySp_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblKyHieu.Text = kyhieu
    End Sub

    Private Sub btCopy_Click(sender As Object, e As EventArgs) Handles btCopy.Click
        btCopy.Enabled = False

        If TextEdit1.Text.Trim <> "" Then
            Dim kyhieus As String() = Split(TextEdit1.Text.Trim, ";")
            For i As Integer = 0 To kyhieus.Length - 1
                Dim sql As String = $"INSERT INTO tblcnhq(stt,`so_ho_so`, `ngay_tiep_nhan`, `nguoi_tiep_nhan`, `don_vi_de_nghi_cnhq_vn`, `don_vi_de_nghi_cnhq_en`, `ma_so_dn`, `dia_chi_dang_ky_kinh_doanh`, `email_nhan_hoa_don`, `ten_don_vi_bao_phi`, `ma_so_dn_bao_phi`, `dia_chi_dkkd_don_vi_bao_phi`, `email_dvbp`, `nguoi_lien_he`, `so_dien_thoai`, `email_nlh`, `cccd`, `nguoi_xu_ly`, `nguoi_tham_dinh`, `ten_san_pham_vn`, `ten_san_pham_en`, `thong_tin_bo_sung`, `ma_hs`, `hang_san_xuat_vn`, `hang_san_xuat_en`, `nha_may_san_xuat`, `dia_chi_noi_san_xuat`, `phuong_thuc_chung_nhan`, `dia_chi_danh_gia`, `so_gcn_iso_pt1`, `ngay_cap_iso_pt1`, `ngay_het_han_iso_pt1`, `to_chuc_cap_iso_pt1`, `so_dang_ky_ktcl_pt7`, `ngay_xac_nhan_dang_ky_ktcl_pt7`, `so_to_khai_hai_quan_pt7`, `ngay_to_khai_hai_quan_pt7`, `so_luong_sp_cua_lo_hang_pt7`, `ghi_chu_thong_tin_lo_hang_pt7`, `ma_i`, `ma_nnnn`, `ma_nhom_san_pham_ppp`, `ma_nguon_goc_tl`, `nguon_goc_nhap_khau_sxtn`, `nguon_goc_sp_mau`, `so_ket_qua_do_kiem`, `ngay_cap_ket_qua_do`, `ten_don_vi_do_kiem_vn`, `ten_don_vi_do_kiem_en`, `serial_mau_san_pham_do_kiem`, `quy_chuan_ky_thuat`, `ghi_chu_qcvn`, `ngay_an_thong_tin`, `ghi_chu_ve_hieu_luc_gcn`, `gcnthaythe`, `loai_chung_chi`, `hsgom`, `loaihinh_cnhq`, `hinhthuc`, `combo_hd`, `combo_dg`, `ghichu`, `qrcode`, `trang_thai`, `nguoigiao`, `ngaygiaoxuly`, `deadline`, `truongdoan`, `thanhvien`, `ngaydg`, `ngay_hoan_thanh_dg`, `email_nxl`, `email_ntd`, `email_td`, `email_tv`, `laixe`, `email_lx`, `nguoidexuat`, `phutrachbp`, `hinh_thuc_nop_hs`, `Chọn`, `Tick`, 
                `cap_gcn`, `idpheduyet`, `dadoc`, `last_edit`, `ky_hieu`)
                SELECT MAX(stt)+1,`so_ho_so`, `ngay_tiep_nhan`, `nguoi_tiep_nhan`, `don_vi_de_nghi_cnhq_vn`, `don_vi_de_nghi_cnhq_en`, `ma_so_dn`, `dia_chi_dang_ky_kinh_doanh`, 
                `email_nhan_hoa_don`, `ten_don_vi_bao_phi`, `ma_so_dn_bao_phi`, `dia_chi_dkkd_don_vi_bao_phi`, `email_dvbp`, `nguoi_lien_he`, `so_dien_thoai`, 
                `email_nlh`, `cccd`, `nguoi_xu_ly`, `nguoi_tham_dinh`, `ten_san_pham_vn`, `ten_san_pham_en`, `thong_tin_bo_sung`, `ma_hs`, `hang_san_xuat_vn`, 
                `hang_san_xuat_en`, `nha_may_san_xuat`, `dia_chi_noi_san_xuat`, `phuong_thuc_chung_nhan`, `dia_chi_danh_gia`, `so_gcn_iso_pt1`, `ngay_cap_iso_pt1`, 
                `ngay_het_han_iso_pt1`, `to_chuc_cap_iso_pt1`, `so_dang_ky_ktcl_pt7`, `ngay_xac_nhan_dang_ky_ktcl_pt7`, `so_to_khai_hai_quan_pt7`, 
                `ngay_to_khai_hai_quan_pt7`, `so_luong_sp_cua_lo_hang_pt7`, `ghi_chu_thong_tin_lo_hang_pt7`, `ma_i`, `ma_nnnn`, `ma_nhom_san_pham_ppp`, 
                `ma_nguon_goc_tl`, `nguon_goc_nhap_khau_sxtn`, `nguon_goc_sp_mau`, `so_ket_qua_do_kiem`, `ngay_cap_ket_qua_do`, `ten_don_vi_do_kiem_vn`, 
                `ten_don_vi_do_kiem_en`, `serial_mau_san_pham_do_kiem`, `quy_chuan_ky_thuat`, `ghi_chu_qcvn`, `ngay_an_thong_tin`, `ghi_chu_ve_hieu_luc_gcn`, 
                `gcnthaythe`, `loai_chung_chi`, `hsgom`, `loaihinh_cnhq`, `hinhthuc`, `combo_hd`, `combo_dg`, `ghichu`, `qrcode`, `trang_thai`, `nguoigiao`, 
                `ngaygiaoxuly`, `deadline`, `truongdoan`, `thanhvien`, `ngaydg`, `ngay_hoan_thanh_dg`, `email_nxl`, `email_ntd`, `email_td`, `email_tv`, 
                `laixe`, `email_lx`, `nguoidexuat`, `phutrachbp`, `hinh_thuc_nop_hs`, `Chọn`, `Tick`, `cap_gcn`, `idpheduyet`, `dadoc`, `last_edit`,
                '{kyhieus(i)}'
                FROM `tblcnhq` WHERE id={id1};Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) values(LAST_INSERT_ID(),'{sohoso}','Tiếp nhận hồ sơ','{hoten}')"
                MyUpdateData(sql)
                savelog($"Copy SP có ký hiệu ({kyhieus(i)}), hồ sơ {sohoso}", "Bảng CNHQ")
            Next

            NeedReload = True
            Me.Close()
        Else
            TextEdit1.Focus()
        End If
    End Sub
End Class