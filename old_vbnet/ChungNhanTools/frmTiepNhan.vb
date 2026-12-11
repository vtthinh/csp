Imports System.Threading
Imports DevExpress.XtraEditors.Controls
Imports GemBox.Pdf
Imports GemBox.Pdf.Content
Imports GemBox.Spreadsheet
Imports MySqlConnector

Public Class frmTiepNhan
    Private sotn As Integer = 0
    Private ma_sp As String = ""
    Private soluong_qcvn As String = ""
    Private ma_nguon_goc_t As String = ""
    Private ma_nguon_goc_l As String = ""
    Private ThemSp As Boolean = False
    Dim dtspvn As DataTable

    Public Function sogcntieptheo() As Integer
        Dim nam As Integer = Now.Year - 2000
        Dim dtsogcnmax1 As DataTable = MyLoadDataTable($"SELECT MAX(lan1denso) FROM `tblcnhq` WHERE LEFT(sotn,2)='{nam}'")
        Dim lan1denso As Integer = CInt(dtsogcnmax1.Rows(0).Item(0).ToString)
        Dim dtsogcnmax2 As DataTable = MyLoadDataTable($"SELECT MAX(lan2denso) FROM `tblcnhq` WHERE LEFT(sotn,2)='{nam}'")
        Dim lan2denso As Integer = CInt(dtsogcnmax2.Rows(0).Item(0).ToString)
        Dim sogcnnext As Integer = Math.Max(lan1denso, lan2denso) + 1
        Return sogcnnext
    End Function

    Private Sub frmTiepNhan_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ThongTinBoSung = ""
        TimerLoad.Enabled = True
    End Sub

    Private Sub SearchLookUpEdit_Enter(ByVal sender As Object, ByVal e As EventArgs) Handles sluDn1.Enter, sluDn2.Enter, sluSpVn.Enter
        'BeginInvoke(New MethodInvoker(Sub() CType(sender, DevExpress.XtraEditors.SearchLookUpEdit).ShowPopup()))
    End Sub
    Private Sub cmdLuu_Click(sender As Object, e As EventArgs) Handles btSave.Click
        Application.DoEvents()

        ' 1. Kiểm tra dữ liệu bắt buộc chung cho cả 2 năm
        If cbNguonGoc.Text = "" Then
            cbNguonGoc.ShowPopup()
            Exit Sub
        End If
        If sluDn1.Text = "" Then
            sluDn1.Focus()
            Exit Sub
        End If
        If txtKyHieu.Text.Trim = "" Then
            MsgBox("Bạn chưa nhập ký hiệu nào!", vbInformation)
            txtKyHieu.Focus()
            Exit Sub
        End If

        ' 2. Rẽ nhánh theo năm tiếp nhận
        If dateNgaytn.DateTime.Year >= 2027 Then
            LuuHoSo_2027()
        Else
            LuuHoSo_2026()
        End If
    End Sub

    ''' <summary>
    ''' Luồng lưu cũ cho năm 2026 trở về trước (chia số riêng 3 miền)
    ''' </summary>
    Private Sub LuuHoSo_2026()
        Dim lastSTT As Integer = GridView3.RowCount
        Cursor = Cursors.WaitCursor

        If Them = True Then
            If MyCheckDataExists($"SELECT so_ho_so FROM tblcnhq WHERE so_ho_so ='{txtSoHs.Text}'") = True Then
                MsgBox($"Số tiếp nhận {txtSoHs.Text} đã có trong cơ sở dữ liệu!", vbExclamation)
                Cursor = Cursors.Arrow
                Exit Sub
            End If
        End If

        btSave.Enabled = False
        Dim kyhieu As String = txtKyHieu.Text
        Dim soISO As String = IIf(cbIso.Text <> "", $"'{cbIso.Text}'", "NULL").ToString
        Dim LoHang As String = IIf(txtLoHang.Text <> "", $"'{txtLoHang.Text}'", "NULL").ToString
        Dim DKCL As String = IIf(cbDkcl.Text <> "", $"'{cbDkcl.Text}'", "NULL").ToString

        Dim SoTkhq As String = IIf(txtSoTKHQ.Text <> "", $"'{txtSoTKHQ.Text}'", "NULL").ToString
        Dim NgayDk As String = IIf(NgayDKKTCL.Text <> "", $"'{NgayDKKTCL.DateTime:yyyy-MM-dd}'", "NULL").ToString
        Dim NgayTk As String = IIf(NgayTKHQ.Text <> "", $"'{NgayTKHQ.DateTime:yyyy-MM-dd}'", "NULL").ToString

        Dim kyhieus As String() = Split(kyhieu, ";")
        For i As Integer = 0 To kyhieus.Length - 1
            kyhieu = kyhieus(i).Trim
            If kyhieu.Length > 0 Then
                Dim sql As String = $"INSERT INTO tblcnhq(so_ho_so,so_tbg,ngay_tiep_nhan,nguoi_tiep_nhan,don_vi_de_nghi_cnhq_vn,don_vi_de_nghi_cnhq_en,
            ma_so_dn,dia_chi_dang_ky_kinh_doanh, email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,email_dvbp,
            nguoi_lien_he,so_dien_thoai,email_nlh,cccd, tra_kq_tai,hinh_thuc_tra,
            ten_san_pham_vn,ten_san_pham_en,ky_hieu,thong_tin_bo_sung,quy_chuan_ky_thuat,phuong_thuc_chung_nhan,
            so_gcn_iso_pt1, nguon_goc_nhap_khau_sxtn, trang_thai, hinhthuc, qrcode, so_luong_sp_cua_lo_hang_pt7, so_dang_ky_ktcl_pt7,
            so_to_khai_hai_quan_pt7,ngay_to_khai_hai_quan_pt7,ngay_xac_nhan_dang_ky_ktcl_pt7,
            ma_nhom_san_pham_ppp,ma_nguon_goc_tl,loaihinh_dn_cnhq,dia_chi_danh_gia,ma_i,hinh_thuc_nop_hs,stt,loaihinh_cnhq) 
            VALUES('{txtSoHs.Text.Trim}','{txtSoHs.Text.Trim.Replace($"{Now.Date.Year}/", $"{Now.Date.Year}/BG-")}','{dateNgaytn.DateTime:yyyy-MM-dd}','{hoten}','{sluDn1.Text}','{txtKh1En.Text}',
            '{txtKh1Maso.Text.Replace("'", "")}','{txtKh1Diachi.Text.Replace("'", "")}','{txtDn1Email.Text}','{sluDn2.Text}',
            '{txtKh2Maso.Text.Replace("'", "")}','{txtKh2Diachi.Text}','{txtDn2Email.Text}',
            '{sluDn3.Text}','{txtDn3DienThoai.Text.Replace("'", "")}','{txtDn3Email.Text}','{txtDn3CCCD.Text.Replace("'", "")}','{CbTraTai.Text}','{CbHinhThucTra.Text}',
            '{sluSpVn.Text}','{txtSpEn.Text}','{kyhieu}','{ThongTinBoSung}','{cbQcvn.Text}','{cbPhuongThuc.Text}',
            {soISO},'{cbNguonGoc.Text}','Đăng ký mới','{cbHinhThuc.Text}','{MD5Hash(txtSoHs.Text + hoten)}',
            {LoHang},{DKCL},{SoTkhq},{NgayTk},{NgayDk},'{txtPPP.Text}','{txtTL.Text}',
            '{cbLoaiHinhDnCnhq.Text}','{txtDcDg.Text}','{ma_i}','{cbHinhThucNopHs.Text}',{i + 1 + lastSTT},'{TxtMaS.Text}');
            Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) values(LAST_INSERT_ID(),'{txtSoHs.Text}','Tiếp nhận hồ sơ','{hoten}');
            UPDATE tbltensp SET qcvn='{cbQcvn.Text}' WHERE ten_san_pham_vn='{sluSpVn.Text}'"

                If MyUpdateData(sql) = True Then

                End If
            End If
        Next

        'SendMailTiepnhan()
        HoanTatSauKhiLuu(txtSoHs.Text)
    End Sub

    ''' <summary>
    ''' Luồng lưu mới từ năm 2027 (dùng Stored Procedure cấp số chung 3 miền, không trùng, không nhảy số)
    ''' </summary>
    Private Sub LuuHoSo_2027()
        Dim lastSTT As Integer = GridView3.RowCount
        Cursor = Cursors.WaitCursor
        btSave.Enabled = False

        Try
            Dim soHoSoMoi As String = ""

            Using conn As New MySqlConnection(conStringCnhq) ' TODO: Thay bằng biến chuỗi kết nối của bạn
                Using cmd As New MySqlCommand("sp_LuuTiepNhanCNHQ", conn)
                    cmd.CommandType = CommandType.StoredProcedure

                    ' Thông tin điều khiển cấp số
                    cmd.Parameters.AddWithValue("@p_is_them_moi", Them)
                    cmd.Parameters.AddWithValue("@p_ma_mien", mien) ' TODO: Thay bằng biến 'MB', 'MT', hoặc 'MN'
                    cmd.Parameters.AddWithValue("@p_so_ho_so_cu", txtSoHs.Text.Trim)
                    cmd.Parameters.AddWithValue("@p_last_stt", lastSTT)

                    ' Thông tin hồ sơ
                    cmd.Parameters.AddWithValue("@p_ngay_tiep_nhan", dateNgaytn.DateTime.Date)
                    cmd.Parameters.AddWithValue("@p_nguoi_tiep_nhan", hoten)
                    cmd.Parameters.AddWithValue("@p_don_vi_de_nghi_cnhq_vn", sluDn1.Text)
                    cmd.Parameters.AddWithValue("@p_don_vi_de_nghi_cnhq_en", txtKh1En.Text)
                    cmd.Parameters.AddWithValue("@p_ma_so_dn", txtKh1Maso.Text)
                    cmd.Parameters.AddWithValue("@p_dia_chi_dkkd", txtKh1Diachi.Text)
                    cmd.Parameters.AddWithValue("@p_email_nhan_hoa_don", txtDn1Email.Text)
                    cmd.Parameters.AddWithValue("@p_ten_don_vi_bao_phi", sluDn2.Text)
                    cmd.Parameters.AddWithValue("@p_ma_so_dn_bao_phi", txtKh2Maso.Text)
                    cmd.Parameters.AddWithValue("@p_dia_chi_dkkd_dvbp", txtKh2Diachi.Text)
                    cmd.Parameters.AddWithValue("@p_email_dvbp", txtDn2Email.Text)
                    cmd.Parameters.AddWithValue("@p_nguoi_lien_he", sluDn3.Text)
                    cmd.Parameters.AddWithValue("@p_so_dien_thoai", txtDn3DienThoai.Text)
                    cmd.Parameters.AddWithValue("@p_email_nlh", txtDn3Email.Text)
                    cmd.Parameters.AddWithValue("@p_cccd", txtDn3CCCD.Text)
                    cmd.Parameters.AddWithValue("@p_tra_kq_tai", CbTraTai.Text)
                    cmd.Parameters.AddWithValue("@p_hinh_thuc_tra", CbHinhThucTra.Text)
                    cmd.Parameters.AddWithValue("@p_ten_san_pham_vn", sluSpVn.Text)
                    cmd.Parameters.AddWithValue("@p_ten_san_pham_en", txtSpEn.Text)
                    cmd.Parameters.AddWithValue("@p_ds_ky_hieu", txtKyHieu.Text)
                    cmd.Parameters.AddWithValue("@p_thong_tin_bo_sung", ThongTinBoSung)
                    cmd.Parameters.AddWithValue("@p_quy_chuan_ky_thuat", cbQcvn.Text)
                    cmd.Parameters.AddWithValue("@p_phuong_thuc_chung_nhan", cbPhuongThuc.Text)

                    ' Các trường có thể NULL
                    cmd.Parameters.AddWithValue("@p_so_gcn_iso_pt1", If(cbIso.Text <> "", CObj(cbIso.Text), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_nguon_goc", cbNguonGoc.Text)
                    cmd.Parameters.AddWithValue("@p_hinhthuc", cbHinhThuc.Text)
                    cmd.Parameters.AddWithValue("@p_so_luong_lo_hang", If(txtLoHang.Text <> "", CObj(txtLoHang.Text), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_so_dk_ktcl", If(cbDkcl.Text <> "", CObj(cbDkcl.Text), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_so_tkhq", If(txtSoTKHQ.Text <> "", CObj(txtSoTKHQ.Text), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_ngay_tkhq", If(NgayTKHQ.Text <> "", CObj(NgayTKHQ.DateTime.Date), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_ngay_dk_ktcl", If(NgayDKKTCL.Text <> "", CObj(NgayDKKTCL.DateTime.Date), DBNull.Value))

                    cmd.Parameters.AddWithValue("@p_ma_nhom_sp_ppp", txtPPP.Text)
                    cmd.Parameters.AddWithValue("@p_ma_nguon_goc_tl", txtTL.Text)
                    cmd.Parameters.AddWithValue("@p_loaihinh_dn_cnhq", cbLoaiHinhDnCnhq.Text)
                    cmd.Parameters.AddWithValue("@p_dia_chi_danh_gia", txtDcDg.Text)
                    cmd.Parameters.AddWithValue("@p_ma_i", ma_i)
                    cmd.Parameters.AddWithValue("@p_hinh_thuc_nop_hs", cbHinhThucNopHs.Text)
                    cmd.Parameters.AddWithValue("@p_loaihinh_cnhq", TxtMaS.Text)

                    ' Tham số OUT nhận lại số hồ sơ chính thức
                    Dim outParam As New MySqlParameter("@p_so_ho_so_ket_qua", MySqlDbType.VarChar, 50)
                    outParam.Direction = ParameterDirection.Output
                    cmd.Parameters.Add(outParam)

                    conn.Open()
                    cmd.ExecuteNonQuery()

                    soHoSoMoi = outParam.Value.ToString()
                End Using
            End Using

            ' Cập nhật số hồ sơ vừa được cấp lên giao diện
            txtSoHs.Text = soHoSoMoi
            'SendMailTiepnhan()
            HoanTatSauKhiLuu(soHoSoMoi)

        Catch ex As Exception
            MsgBox("Lỗi khi lưu hồ sơ: " & ex.Message, vbCritical)
            btSave.Enabled = True
            Cursor = Cursors.Arrow
        End Try
    End Sub

    ''' <summary>
    ''' Reset trạng thái giao diện dùng chung sau khi lưu thành công
    ''' </summary>
    Private Sub HoanTatSauKhiLuu(soHsDaLuu As String)
        Cursor = Cursors.Arrow
        Them = False
        ThemSp = False
        sohoso = soHsDaLuu
        TimerLoad.Enabled = True
        NeedReload = True
        gc1.Enabled = False
        gc2.Enabled = False
        gc3.Enabled = False
        gc4.Enabled = False
        gc9NLH.Enabled = False
        btAdd.Enabled = True
    End Sub

    Private Sub cmdLuu1_Click(sender As Object, e As EventArgs) 'Handles btSave.Click
        Application.DoEvents()
        Dim lastSTT As Integer = GridView3.RowCount

        If cbNguonGoc.Text = "" Then
            cbNguonGoc.ShowPopup()
            Exit Sub
        End If
        If sluDn1.Text = "" Then
            sluDn1.Focus()
            Exit Sub
        End If
        If txtKyHieu.Text.Trim = "" Then
            MsgBox("Bạn chưa nhập ký hiệu nào!", vbInformation)
            txtKyHieu.Focus()
            Exit Sub
        End If

        Cursor = Cursors.WaitCursor
        btSave.Enabled = False

        Try
            Dim soHoSoMoi As String = ""

            Using conn As New MySqlConnection(conStringCnhq) ' Thay connString bằng chuỗi kết nối của bạn
                Using cmd As New MySqlCommand("sp_LuuTiepNhanCNHQ", conn)
                    cmd.CommandType = CommandType.StoredProcedure

                    ' Thông tin điều khiển cấp số
                    cmd.Parameters.AddWithValue("@p_is_them_moi", Them)
                    cmd.Parameters.AddWithValue("@p_ma_mien", mien) ' Truyền biến 'MB', 'MT', hoặc 'MN' của bạn
                    cmd.Parameters.AddWithValue("@p_so_ho_so_cu", txtSoHs.Text.Trim)
                    cmd.Parameters.AddWithValue("@p_last_stt", lastSTT)

                    ' Thông tin hồ sơ
                    cmd.Parameters.AddWithValue("@p_ngay_tiep_nhan", dateNgaytn.DateTime.Date)
                    cmd.Parameters.AddWithValue("@p_nguoi_tiep_nhan", hoten)
                    cmd.Parameters.AddWithValue("@p_don_vi_de_nghi_cnhq_vn", sluDn1.Text)
                    cmd.Parameters.AddWithValue("@p_don_vi_de_nghi_cnhq_en", txtKh1En.Text)
                    cmd.Parameters.AddWithValue("@p_ma_so_dn", txtKh1Maso.Text)
                    cmd.Parameters.AddWithValue("@p_dia_chi_dkkd", txtKh1Diachi.Text)
                    cmd.Parameters.AddWithValue("@p_email_nhan_hoa_don", txtDn1Email.Text)
                    cmd.Parameters.AddWithValue("@p_ten_don_vi_bao_phi", sluDn2.Text)
                    cmd.Parameters.AddWithValue("@p_ma_so_dn_bao_phi", txtKh2Maso.Text)
                    cmd.Parameters.AddWithValue("@p_dia_chi_dkkd_dvbp", txtKh2Diachi.Text)
                    cmd.Parameters.AddWithValue("@p_email_dvbp", txtDn2Email.Text)
                    cmd.Parameters.AddWithValue("@p_nguoi_lien_he", sluDn3.Text)
                    cmd.Parameters.AddWithValue("@p_so_dien_thoai", txtDn3DienThoai.Text)
                    cmd.Parameters.AddWithValue("@p_email_nlh", txtDn3Email.Text)
                    cmd.Parameters.AddWithValue("@p_cccd", txtDn3CCCD.Text)
                    cmd.Parameters.AddWithValue("@p_tra_kq_tai", CbTraTai.Text)
                    cmd.Parameters.AddWithValue("@p_hinh_thuc_tra", CbHinhThucTra.Text)
                    cmd.Parameters.AddWithValue("@p_ten_san_pham_vn", sluSpVn.Text)
                    cmd.Parameters.AddWithValue("@p_ten_san_pham_en", txtSpEn.Text)
                    cmd.Parameters.AddWithValue("@p_ds_ky_hieu", txtKyHieu.Text)
                    cmd.Parameters.AddWithValue("@p_thong_tin_bo_sung", ThongTinBoSung)
                    cmd.Parameters.AddWithValue("@p_quy_chuan_ky_thuat", cbQcvn.Text)
                    cmd.Parameters.AddWithValue("@p_phuong_thuc_chung_nhan", cbPhuongThuc.Text)

                    ' Các trường có thể NULL
                    cmd.Parameters.AddWithValue("@p_so_gcn_iso_pt1", If(cbIso.Text <> "", CObj(cbIso.Text), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_nguon_goc", cbNguonGoc.Text)
                    cmd.Parameters.AddWithValue("@p_hinhthuc", cbHinhThuc.Text)
                    cmd.Parameters.AddWithValue("@p_so_luong_lo_hang", If(txtLoHang.Text <> "", CObj(txtLoHang.Text), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_so_dk_ktcl", If(cbDkcl.Text <> "", CObj(cbDkcl.Text), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_so_tkhq", If(txtSoTKHQ.Text <> "", CObj(txtSoTKHQ.Text), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_ngay_tkhq", If(NgayTKHQ.Text <> "", CObj(NgayTKHQ.DateTime.Date), DBNull.Value))
                    cmd.Parameters.AddWithValue("@p_ngay_dk_ktcl", If(NgayDKKTCL.Text <> "", CObj(NgayDKKTCL.DateTime.Date), DBNull.Value))

                    cmd.Parameters.AddWithValue("@p_ma_nhom_sp_ppp", txtPPP.Text)
                    cmd.Parameters.AddWithValue("@p_ma_nguon_goc_tl", txtTL.Text)
                    cmd.Parameters.AddWithValue("@p_loaihinh_dn_cnhq", cbLoaiHinhDnCnhq.Text)
                    cmd.Parameters.AddWithValue("@p_dia_chi_danh_gia", txtDcDg.Text)
                    cmd.Parameters.AddWithValue("@p_ma_i", ma_i)
                    cmd.Parameters.AddWithValue("@p_hinh_thuc_nop_hs", cbHinhThucNopHs.Text)
                    cmd.Parameters.AddWithValue("@p_loaihinh_cnhq", TxtMaS.Text)

                    ' Tham số OUT nhận lại số hồ sơ vừa cấp
                    Dim outParam As New MySqlParameter("@p_so_ho_so_ket_qua", MySqlDbType.VarChar, 50)
                    outParam.Direction = ParameterDirection.Output
                    cmd.Parameters.Add(outParam)

                    conn.Open()
                    cmd.ExecuteNonQuery()

                    soHoSoMoi = outParam.Value.ToString()
                End Using
            End Using

            ' Cập nhật lại giao diện sau khi lưu thành công
            txtSoHs.Text = soHoSoMoi
            sohoso = soHoSoMoi
            'SendMailTiepnhan()

            Them = False
            ThemSp = False
            TimerLoad.Enabled = True
            NeedReload = True
            gc1.Enabled = False
            gc2.Enabled = False
            gc3.Enabled = False
            gc4.Enabled = False
            gc9NLH.Enabled = False
            btAdd.Enabled = True

        Catch ex As Exception
            MsgBox("Lỗi khi lưu hồ sơ: " & ex.Message, vbCritical)
            btSave.Enabled = True ' Mở lại nút Lưu nếu lỗi để người dùng bấm lại
        Finally
            Cursor = Cursors.Arrow
        End Try
    End Sub
    Private Sub cmdLuu2_Click(sender As Object, e As EventArgs) 'Handles btSave.Click
        Application.DoEvents()
        Dim lastSTT As Integer = GridView3.RowCount
        If cbNguonGoc.Text = "" Then
            cbNguonGoc.ShowPopup()
            Exit Sub
        End If
        If sluDn1.Text = "" Then
            sluDn1.Focus()
            Exit Sub
        End If
        If txtKyHieu.Text.Trim = "" Then
            MsgBox("Bạn chưa nhập ký hiệu nào!", vbInformation)
            txtKyHieu.Focus()
            Exit Sub
        End If
        Cursor = Cursors.WaitCursor
        If Them = True Then
            If MyCheckDataExists($"SELECT so_ho_so FROM tblcnhq WHERE so_ho_so ='{txtSoHs.Text}'") = True Then
                MsgBox($"Số tiếp nhận {txtSoHs.Text} đã có trong cơ sở dữ liệu!", vbExclamation)
                Exit Sub
            End If
        End If
        btSave.Enabled = False
        Dim kyhieu As String = txtKyHieu.Text
        Dim soISO As String = IIf(cbIso.Text <> "", $"'{cbIso.Text}'", "NULL").ToString
        Dim LoHang As String = IIf(txtLoHang.Text <> "", $"'{txtLoHang.Text}'", "NULL").ToString
        Dim DKCL As String = IIf(cbDkcl.Text <> "", $"'{cbDkcl.Text}'", "NULL").ToString

        Dim SoTkhq As String = IIf(txtSoTKHQ.Text <> "", $"'{txtSoTKHQ.Text}'", "NULL").ToString
        Dim NgayDk As String = IIf(NgayDKKTCL.Text <> "", $"'{NgayDKKTCL.DateTime:yyyy-MM-dd}'", "NULL").ToString
        Dim NgayTk As String = IIf(NgayTKHQ.Text <> "", $"'{NgayTKHQ.DateTime:yyyy-MM-dd}'", "NULL").ToString

        Dim kyhieus As String() = Split(kyhieu, ";")
        For i As Integer = 0 To kyhieus.Length - 1
            kyhieu = kyhieus(i).Trim
            If kyhieu.Length > 0 Then
                Dim sql As String = $"INSERT INTO tblcnhq(so_ho_so,so_tbg,ngay_tiep_nhan,nguoi_tiep_nhan,don_vi_de_nghi_cnhq_vn,don_vi_de_nghi_cnhq_en,
                ma_so_dn,dia_chi_dang_ky_kinh_doanh, email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,email_dvbp,
                nguoi_lien_he,so_dien_thoai,email_nlh,cccd,	tra_kq_tai,hinh_thuc_tra,
                ten_san_pham_vn,ten_san_pham_en,ky_hieu,thong_tin_bo_sung,quy_chuan_ky_thuat,phuong_thuc_chung_nhan,
                so_gcn_iso_pt1, nguon_goc_nhap_khau_sxtn, trang_thai, hinhthuc, qrcode, so_luong_sp_cua_lo_hang_pt7, so_dang_ky_ktcl_pt7,
                so_to_khai_hai_quan_pt7,ngay_to_khai_hai_quan_pt7,ngay_xac_nhan_dang_ky_ktcl_pt7,
                ma_nhom_san_pham_ppp,ma_nguon_goc_tl,loaihinh_dn_cnhq,dia_chi_danh_gia,ma_i,hinh_thuc_nop_hs,stt,loaihinh_cnhq) 
                VALUES('{txtSoHs.Text.Trim}','{txtSoHs.Text.Trim.Replace($"{Now.Date.Year}/", $"{Now.Date.Year}/BG-")}','{dateNgaytn.DateTime:yyyy-MM-dd}','{hoten}','{sluDn1.Text}','{txtKh1En.Text}',
                '{txtKh1Maso.Text.Replace("'", "")}','{txtKh1Diachi.Text.Replace("'", "")}','{txtDn1Email.Text}','{sluDn2.Text}',
                '{txtKh2Maso.Text.Replace("'", "")}','{txtKh2Diachi.Text}','{txtDn2Email.Text}',
                '{sluDn3.Text}','{txtDn3DienThoai.Text.Replace("'", "")}','{txtDn3Email.Text}','{txtDn3CCCD.Text.Replace("'", "")}','{CbTraTai.Text}','{CbHinhThucTra.Text}',
                '{sluSpVn.Text}','{txtSpEn.Text}','{kyhieu}','{ThongTinBoSung}','{cbQcvn.Text}','{cbPhuongThuc.Text}',
                {soISO},'{cbNguonGoc.Text}','Đăng ký mới','{cbHinhThuc.Text}','{MD5Hash(txtSoHs.Text + hoten)}',
                {LoHang},{DKCL},{SoTkhq},{NgayTk},{NgayDk},'{txtPPP.Text}','{txtTL.Text}',
                '{cbLoaiHinhDnCnhq.Text}','{txtDcDg.Text}','{ma_i}','{cbHinhThucNopHs.Text}',{i + 1 + lastSTT},'{TxtMaS.Text}');
                Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) values(LAST_INSERT_ID(),'{txtSoHs.Text}','Tiếp nhận hồ sơ','{hoten}');
                UPDATE tbltensp SET qcvn='{cbQcvn.Text}' WHERE ten_san_pham_vn='{sluSpVn.Text}'"

                If MyUpdateData(sql) = True Then

                End If
            End If
        Next

        'SendMailTiepnhan()

        Cursor = Cursors.Arrow
        Them = False
        ThemSp = False
        sohoso = txtSoHs.Text
        TimerLoad.Enabled = True
        NeedReload = True
        gc1.Enabled = False
        gc2.Enabled = False
        gc3.Enabled = False
        gc4.Enabled = False
        gc9NLH.Enabled = False
        btAdd.Enabled = True
    End Sub


    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Loaded = False

        Dim dt1 As DataTable = MyLoadDataTable("SELECT id,don_vi_de_nghi_cnhq_vn,don_vi_de_nghi_cnhq_en,
            ma_so_dn,dia_chi_dang_ky_kinh_doanh, email_nhan_hoa_don FROM tbldn1 ORDER BY don_vi_de_nghi_cnhq_vn")
        FormatSearchLookUpEdit(sluDn1, dt1, "id", "don_vi_de_nghi_cnhq_vn")

        dtspvn = MyLoadDataTable("SELECT * FROM tbltensp ORDER BY ten_san_pham_vn")
        FormatSearchLookUpEdit(sluSpVn, dtspvn, "id", "ten_san_pham_vn")
        sluDn1.Properties.Buttons.Add(New EditorButton(ButtonPredefines.Plus))
        sluDn2.Properties.Buttons.Add(New EditorButton(ButtonPredefines.Plus))
        sluDn3.Properties.Buttons.Add(New EditorButton(ButtonPredefines.Plus))
        'sluSpVn.Properties.Buttons.Add(New EditorButton(ButtonPredefines.Plus))
        MyDataTableToCheckedCombobox(cbQcvn, "SELECT qcvn FROM tblqcvn ORDER BY CAST(SUBSTRING_INDEX(SUBSTRING(qcvn, 6), ':', 1) AS UNSIGNED)")
        FormatGrid(GridView3,, False)

        If Them = True Then
            Select Case ma_i
                Case "A"
                    CbTraTai.Text = "Trả KQ tại MB"
                Case "B"
                    CbTraTai.Text = "Trả KQ tại MN"
                Case "C"
                    CbTraTai.Text = "Trả KQ tại MT"
            End Select
            btAdd.Enabled = False
            gc1.Enabled = True
            gc2.Enabled = True
            gc3.Enabled = True
            gc4.Enabled = True
            gc9NLH.Enabled = True
            btSave.Enabled = True
            dateNgaytn.DateTime = Now
            Dim sql As String = $"SELECT TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 1), '/', -1)) AS so_ho_so FROM tblcnhq WHERE TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 2), '/', -1)) REGEXP '^[0-9]{{4}}$' AND CAST(TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 2), '/', -1)) AS UNSIGNED) = YEAR(CURDATE()) AND SUBSTRING_INDEX(so_ho_so, '/', -1) = '{mien}' ORDER BY CAST(SUBSTRING_INDEX(so_ho_so, '/', 1) AS UNSIGNED) DESC LIMIT 1;"
            If hoten = "Vũ Trọng Thinh" Then
                sql = $"SELECT TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 1), '/', -1)) AS so_ho_so FROM tblcnhq WHERE TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 2), '/', -1)) REGEXP '^[0-9]{{4}}$' AND CAST(TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 2), '/', -1)) AS UNSIGNED) = YEAR(CURDATE()) ORDER BY CAST(SUBSTRING_INDEX(so_ho_so, '/', 1) AS UNSIGNED) DESC LIMIT 1;"
            End If
            Dim dttn As DataTable = MyLoadDataTable(sql)

            Dim nam As Integer = Now.Year
            If dttn.Rows.Count = 0 Then
                sotn = 1
            Else
                sotn = CInt(dttn.Rows(0).Item(0).ToString) + 1
            End If
            If hoten = "Vũ Trọng Thinh" Then
                txtSoHs.Text = $"{(sotn - 1):0000}/{nam}/TEST"
            Else
                txtSoHs.Text = $"{sotn:0000}/{nam}/{mien}"
            End If
        Else
            btAdd.Enabled = True
            gc1.Enabled = False
            gc2.Enabled = False
            gc3.Enabled = False
            gc4.Enabled = False
            gc9NLH.Enabled = False
            btSave.Enabled = False
            Dim dt As DataTable = MyLoadDataTable($"SELECT so_ho_so,ngay_tiep_nhan,nguoi_tiep_nhan,don_vi_de_nghi_cnhq_vn,don_vi_de_nghi_cnhq_en,
            ma_so_dn,dia_chi_dang_ky_kinh_doanh, email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,email_dvbp,
            nguoi_lien_he,so_dien_thoai,email_nlh,cccd,ten_san_pham_vn,ten_san_pham_en,ky_hieu,quy_chuan_ky_thuat,so_gcn_iso_pt1,ngay_cap_iso_pt1
            ,ngay_het_han_iso_pt1,to_chuc_cap_iso_pt1,so_dang_ky_ktcl_pt7,ngay_xac_nhan_dang_ky_ktcl_pt7,so_to_khai_hai_quan_pt7
            ,ngay_to_khai_hai_quan_pt7,so_luong_sp_cua_lo_hang_pt7,ghi_chu_thong_tin_lo_hang_pt7,phuong_thuc_chung_nhan,nguon_goc_nhap_khau_sxtn,
            trang_thai,loaihinh_cnhq,hinhthuc,ma_nhom_san_pham_ppp,loai_chung_chi,dia_chi_danh_gia,hang_san_xuat_vn,nha_may_san_xuat,
            dia_chi_noi_san_xuat,hinh_thuc_nop_hs FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            GridControl1.DataSource = dt

            bindControl(cbHinhThucNopHs, dt, "hinh_thuc_nop_hs")
            bindControl(cbDkcl, dt, "so_dang_ky_ktcl_pt7")
            bindControl(NgayDKKTCL, dt, "ngay_xac_nhan_dang_ky_ktcl_pt7")
            bindControl(txtSoTKHQ, dt, "so_to_khai_hai_quan_pt7")
            bindControl(NgayTKHQ, dt, "ngay_to_khai_hai_quan_pt7")
            bindControl(txtLoHang, dt, "so_luong_sp_cua_lo_hang_pt7")
            bindControl(txtDcDg, dt, "dia_chi_danh_gia")

            bindControl(txtSoHs, dt, "so_ho_so")
            bindControl(dateNgaytn, dt, "ngay_tiep_nhan")
            bindControl(cbPhuongThuc, dt, "phuong_thuc_chung_nhan")
            bindControl(cbNguonGoc, dt, "nguon_goc_nhap_khau_sxtn")
            bindControl(cbLoaiHinhDnCnhq, dt, "loaihinh_cnhq")
            bindControl(cbHinhThuc, dt, "hinhthuc")

            bindControl(txtKh1En, dt, "don_vi_de_nghi_cnhq_en")
            bindControl(txtKh1Maso, dt, "ma_so_dn")
            bindControl(txtKh1Diachi, dt, "dia_chi_dang_ky_kinh_doanh")
            bindControl(txtDn1Email, dt, "email_nhan_hoa_don")

            bindControl(txtKh2Maso, dt, "ma_so_dn_bao_phi")
            bindControl(txtKh2Diachi, dt, "dia_chi_dkkd_don_vi_bao_phi")
            bindControl(txtDn2Email, dt, "email_dvbp")
            bindControl(sluDn3, dt, "nguoi_lien_he")
            bindControl(txtDn3DienThoai, dt, "so_dien_thoai")
            bindControl(txtDn3Email, dt, "email_nlh")
            bindControl(txtDn3CCCD, dt, "cccd")

            bindControl(txtSpEn, dt, "ten_san_pham_en")
            bindControl(txtKyHieu, dt, "ky_hieu")
            bindControl(cbIso, dt, "so_gcn_iso_pt1")
            bindControl(cbQcvn, dt, "quy_chuan_ky_thuat")

            bindControl(txtPPP, dt, "ma_nhom_san_pham_ppp")


            Dim dtkh3 As DataTable = MyLoadDataTable($"SELECT id,nguoi_lien_he FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            FormatSearchLookUpEdit(sluDn3, dtkh3, "id", "nguoi_lien_he")

            Dim dtkh2 As DataTable = MyLoadDataTable($"SELECT id,ten_don_vi_bao_phi FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            FormatSearchLookUpEdit(sluDn2, dtkh2, "id", "ten_don_vi_bao_phi")

            Dim dtkh1 As DataTable = MyLoadDataTable($"SELECT id,don_vi_de_nghi_cnhq_vn FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            FormatSearchLookUpEdit(sluDn1, dtkh1, "id", "don_vi_de_nghi_cnhq_vn")

            bindControl(sluDn1, dtkh1, "id")
            bindControl(sluDn2, dtkh2, "id")
            bindControl(sluDn3, dtkh3, "id")

            dtspvn = MyLoadDataTable($"SELECT id,ten_san_pham_vn FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            FormatSearchLookUpEdit(sluSpVn, dtspvn, "id", "ten_san_pham_vn")
            bindControl(sluSpVn, dtspvn, "id")

        End If

        With dateNgaytn.Properties
            .AllowNullInput = DevExpress.Utils.DefaultBoolean.False
            .NullDate = Date.MinValue
        End With
        Loaded = True
    End Sub

    Private Sub DateEdit1_Closed(sender As Object, e As ClosedEventArgs) Handles dateNgaytn.Closed
        If dateNgaytn.EditValue Is Nothing OrElse IsDBNull(dateNgaytn.EditValue) Then
            dateNgaytn.EditValue = CType(dateNgaytn.OldEditValue, Date)
        End If
    End Sub

    Private Sub sluKh1_EditValueChanged(sender As Object, e As EventArgs) Handles sluDn1.EditValueChanged
        If Them = True Then
            If sluDn1.Text = "" Then Exit Sub
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn1.Properties.View
            idDN1 = sluDn1.EditValue.ToString
            Debug.Print($"ID1='{idDN1}'")
            Dim dt2 As DataTable = MyLoadDataTable($"SELECT id,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,email_dvbp FROM tbldn2 WHERE id1 = '{idDN1}' ORDER BY ten_don_vi_bao_phi")
            FormatSearchLookUpEdit(sluDn2, dt2, "id", "ten_don_vi_bao_phi")
            txtKh1En.Text = Convert.ToString(view.GetFocusedRowCellValue("don_vi_de_nghi_cnhq_en"))
            txtKh1Maso.Text = Convert.ToString(view.GetFocusedRowCellValue("ma_so_dn"))
            txtDn1Email.Text = Convert.ToString(view.GetFocusedRowCellValue("email_nhan_hoa_don"))
            txtKh1Diachi.Text = Convert.ToString(view.GetFocusedRowCellValue("dia_chi_dang_ky_kinh_doanh"))

            If dt2.Rows.Count > 0 Then
                sluDn2.EditValue = Convert.ToString(dt2.Rows(0).Item("id"))
                txtKh2Maso.Text = Convert.ToString(dt2.Rows(0).Item("ma_so_dn_bao_phi"))
                txtKh2Diachi.Text = Convert.ToString(dt2.Rows(0).Item("dia_chi_dkkd_don_vi_bao_phi"))
                txtDn2Email.Text = Convert.ToString(dt2.Rows(0).Item("email_dvbp"))
            End If
        End If
    End Sub

    Private Sub sluDn1_ButtonClick(sender As Object, e As DevExpress.XtraEditors.Controls.ButtonPressedEventArgs) Handles sluDn1.ButtonClick
        If e.Button.Kind = DevExpress.XtraEditors.Controls.ButtonPredefines.Plus Then
            ReturnValue = ""
            Dim frm = New frmDn1
            frm.ShowDialog()
            If ReturnValue <> "" Then
                TimerLoad.Enabled = True
                sluDn1.EditValue = ReturnValue
            End If
        End If
    End Sub
    Private Sub sluDn2_ButtonClick(sender As Object, e As DevExpress.XtraEditors.Controls.ButtonPressedEventArgs) Handles sluDn2.ButtonClick
        If e.Button.Kind = DevExpress.XtraEditors.Controls.ButtonPredefines.Plus Then
            If sluDn1.Text = "" Then
                MsgBox("Bạn phải chọn tên doanh nghiệp đề nghị CNHQ trước", vbInformation)
                Exit Sub
            End If
            idDN1 = sluDn1.EditValue.ToString
            Dim frm = New frmDn2
            frm.ShowDialog()
            sluKh1_EditValueChanged(Nothing, Nothing)
            ReturnValue = ""

        End If
    End Sub
    Private Sub sluDn3_ButtonClick(sender As Object, e As DevExpress.XtraEditors.Controls.ButtonPressedEventArgs) Handles sluDn3.ButtonClick
        If e.Button.Kind = DevExpress.XtraEditors.Controls.ButtonPredefines.Plus Then
            ReturnValue = ""

            If sluDn2.Text = "" Then
                MsgBox("Bạn phải chọn tên doanh nghiệp báo phí trước", vbInformation)
                Exit Sub
            End If
            idDN2 = sluDn2.EditValue.ToString
            Dim frm = New frmNLH
            frm.ShowDialog()
            sluKh2_EditValueChanged(Nothing, Nothing)
        End If
    End Sub

    Private Sub sluKh1_Popup(sender As Object, e As EventArgs) Handles sluDn1.Popup
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn1.Properties.View
        'idDN1 = Convert.ToString(view.GetFocusedRowCellValue("id"))
        If view.Columns.Count > 0 Then
            'view.Columns(0).Visible = False
            view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
        End If
    End Sub

    Private Sub sluSpVn_EditValueChanged(sender As Object, e As EventArgs) Handles sluSpVn.EditValueChanged
        If sluSpVn.EditValue.ToString <> "" Then
            If Them = True OrElse ThemSp = True Then
                Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluSpVn.Properties.View
                If view.Columns.Count > 0 Then
                    txtSpEn.Text = view.GetFocusedRowCellValue("ten_san_pham_en").ToString
                    TxtMaS.Text = view.GetFocusedRowCellValue("ma_s").ToString
                    cbQcvn.EditValue = view.GetFocusedRowCellValue("qcvn").ToString
                    Dim ten_sp_vn As String = Convert.ToString(view.GetFocusedRowCellValue("ten_san_pham_vn"))
                    Dim sql As String = "SELECT CONCAT(ma_nhom, ma_sp) " & "FROM tblnhomsp " & "WHERE '" & ten_sp_vn & "' LIKE CONCAT(ten_sp, '%')"
                    ma_sp = MyGetOneValue(sql).ToString
                    soluong_qcvn = Split(cbQcvn.Text, ",").Length.ToString
                    txtPPP.Text = ma_sp & soluong_qcvn
                End If
            End If
        End If
    End Sub

    Private Sub sluSpVn_ButtonClick(sender As Object, e As DevExpress.XtraEditors.Controls.ButtonPressedEventArgs) Handles sluSpVn.ButtonClick
        If e.Button.Kind = DevExpress.XtraEditors.Controls.ButtonPredefines.Plus Then
            ReturnValue = ""
            Dim frm = New frmTenSpMoi
            frm.ShowDialog()
            If ReturnValue <> "" Then
                If Loaded = True Then
                    Dim arr As String() = Split(ReturnValue, ";")
                    Dim newRow = dtspvn.NewRow()
                    newRow("id") = arr(0)
                    newRow("ten_san_pham_vn") = arr(1)
                    dtspvn.Rows.Add(newRow)

                    sluSpVn.Properties.View.RefreshData()
                    sluSpVn.EditValue = arr(0)
                    txtSpEn.Text = ""
                End If

            End If
        End If
    End Sub
    Private Sub sluKh2_EditValueChanged(sender As Object, e As EventArgs) Handles sluDn2.EditValueChanged
        If Them = True Then
            If sluDn2.Text = "" Then Exit Sub
            idDN2 = sluDn2.EditValue.ToString
            Dim sql As String = $"SELECT id,nguoi_lien_he,so_dien_thoai,email_nlh,cccd FROM tbldn3 WHERE id2 = '{idDN2}' ORDER BY nguoi_lien_he"
            Dim dt3 As DataTable = MyLoadDataTable(sql)
            FormatSearchLookUpEdit(sluDn3, dt3, "id", "nguoi_lien_he")
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn2.Properties.View
            txtKh2Maso.Text = Convert.ToString(view.GetFocusedRowCellValue("ma_so_dn_bao_phi"))
            txtKh2Diachi.Text = Convert.ToString(view.GetFocusedRowCellValue("dia_chi_dkkd_don_vi_bao_phi"))
            txtDn2Email.Text = Convert.ToString(view.GetFocusedRowCellValue("email_dvbp"))

            If dt3.Rows.Count > 0 Then
                sluDn3.EditValue = Convert.ToString(dt3.Rows(0).Item("id"))
                txtDn3DienThoai.Text = Convert.ToString(dt3.Rows(0).Item("so_dien_thoai"))
                txtDn3Email.Text = Convert.ToString(dt3.Rows(0).Item("email_nlh"))
                txtDn3CCCD.Text = Convert.ToString(dt3.Rows(0).Item("cccd"))
            End If
        End If
    End Sub

    Private Sub sluKh2_Popup(sender As Object, e As EventArgs) Handles sluDn2.Popup
        'idDN1 = Convert.ToString(view.GetFocusedRowCellValue("id"))
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn2.Properties.View
        If view.Columns.Count > 0 Then
            'view.Columns(0).Visible = False
            view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
        End If
    End Sub

    Private Sub sluKh2_CloseUp(sender As Object, e As CloseUpEventArgs) Handles sluDn2.CloseUp

    End Sub

    Private Sub sluNguoiLienHe_EditValueChanged(sender As Object, e As EventArgs) Handles sluDn3.EditValueChanged
        If Them = True Then
            If sluDn2.Text = "" Then Exit Sub
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn3.Properties.View
            txtDn3Email.Text = Convert.ToString(view.GetFocusedRowCellValue("email_nlh"))
            txtDn3DienThoai.Text = Convert.ToString(view.GetFocusedRowCellValue("so_dien_thoai"))
            txtDn3CCCD.Text = Convert.ToString(view.GetFocusedRowCellValue("cccd"))
        End If

    End Sub

    Private Sub sluDn3_Popup(sender As Object, e As EventArgs) Handles sluDn3.Popup
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn3.Properties.View
        If view.Columns.Count > 0 Then
            'view.Columns(0).Visible = False
            view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
        End If
    End Sub

    Private Sub sluSpVn_Popup(sender As Object, e As EventArgs) Handles sluSpVn.Popup
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluSpVn.Properties.View
        If view.Columns.Count > 0 Then
            'view.Columns(0).Visible = False
            view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
        End If
    End Sub

    Private Sub btAdd_Click(sender As Object, e As EventArgs) Handles btAdd.Click
        Dim dt3 As DataTable = MyLoadDataTable("SELECT * FROM tbltensp ORDER BY ten_san_pham_vn")
        FormatSearchLookUpEdit(sluSpVn, dt3, "id", "ten_san_pham_vn")
        Them = False
        ThemSp = True
        gc1.Enabled = False
        gc2.Enabled = False
        gc3.Enabled = False
        gc4.Enabled = True
        gc9NLH.Enabled = False
        sluSpVn.EditValue = ""
        txtKyHieu.Text = ""
        btSave.Enabled = True
        btAdd.Enabled = False
        soluong_qcvn = Split(cbQcvn.Text, ",").Length.ToString
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click
        gc1.Enabled = False
        gc2.Enabled = False
        gc3.Enabled = False
        gc4.Enabled = False
        gc9NLH.Enabled = False
        btSave.Enabled = False
        btAdd.Enabled = True
    End Sub

    Private Sub tinhTL()
        ma_nguon_goc_t = Chr(64 + CInt(cbPhuongThuc.Text.Trim))
        Select Case cbPhuongThuc.Text
            Case "1", "3"
                txtTL.Text = ma_nguon_goc_t + ma_nguon_goc_l
                cbIso.Enabled = True
                cbDkcl.Enabled = False : cbDkcl.Text = ""
                NgayDKKTCL.Enabled = False : NgayDKKTCL.Text = ""
                txtSoTKHQ.Enabled = False : txtSoTKHQ.Text = ""
                NgayTKHQ.Enabled = False : NgayTKHQ.Text = ""
                txtLoHang.Enabled = False : txtLoHang.Text = ""
                txtDcDg.Enabled = False : txtDcDg.Text = ""
            Case "5"
                txtTL.Text = ma_nguon_goc_t + ma_nguon_goc_l
                cbIso.Enabled = False : cbIso.Text = ""
                cbDkcl.Enabled = False : cbDkcl.Text = ""
                NgayDKKTCL.Enabled = False : NgayDKKTCL.Text = ""
                txtSoTKHQ.Enabled = False : txtSoTKHQ.Text = ""
                NgayTKHQ.Enabled = False : NgayTKHQ.Text = ""
                txtLoHang.Enabled = False : txtLoHang.Text = ""
            Case "7"
                ma_nguon_goc_l = "1"
                ma_nguon_goc_t = "H"
                txtTL.Text = ma_nguon_goc_t + ma_nguon_goc_l
                cbIso.Enabled = False : cbIso.Text = ""
                cbDkcl.Enabled = True
                NgayDKKTCL.Enabled = True : NgayDKKTCL.Text = ""
                txtSoTKHQ.Enabled = True : txtSoTKHQ.Text = ""
                NgayTKHQ.Enabled = True : NgayTKHQ.Text = ""
                txtLoHang.Enabled = True
                txtDcDg.Enabled = True : txtDcDg.Text = ""
        End Select
    End Sub

    Private Sub cbPhuongThuc_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbPhuongThuc.SelectedIndexChanged
        tinhTL()
    End Sub

    Private Sub cbPhuongThuc_TextChanged(sender As Object, e As EventArgs) Handles cbPhuongThuc.TextChanged
        tinhTL()
    End Sub

    Private Sub cbQcvn_EditValueChanged(sender As Object, e As EventArgs) Handles cbQcvn.EditValueChanged
        If cbQcvn.Text <> "" Then
            'cbQcvn.ShowPopup()
            'cbQcvn.ClosePopup()
        End If
        soluong_qcvn = $"{cbQcvn.Properties.Items.GetCheckedValues.Count}"
        txtPPP.Text = ma_sp & soluong_qcvn
    End Sub

    Private Sub cbQcvn_Closed(sender As Object, e As ClosedEventArgs) Handles cbQcvn.Closed

    End Sub

    Private Sub btImportFromExcel_Click(sender As Object, e As EventArgs) Handles btImportFromExcel.Click
        If cbNguonGoc.Text = "" Then
            cbNguonGoc.ShowPopup()
            Exit Sub
        End If
        opfile.Filter = "Excel file (*.xlsx)|*.xlsx"
        If opfile.ShowDialog = DialogResult.OK Then
            Dim workbook = New ExcelFile
            Dim CheckCot As String() = {"don_vi_de_nghi_cnhq_vn", "ten_don_vi_bao_phi", "ten_san_pham_vn", "ten_san_pham_en", "hang_san_xuat_vn",
                "nha_may_san_xuat", "so_gcn_iso_pt1", "ten_don_vi_do_kiem_vn"}
            Dim wb = ExcelFile.Load(opfile.FileName)
            Dim ws = wb.Worksheets(0)

            Dim checkdvcnhq As String = ValidateData(ws, "tbldn1", "don_vi_de_nghi_cnhq_vn")
            Dim checkdvbp As String = ValidateData(ws, "tbldn2", "ten_don_vi_bao_phi")
            Dim checkspvn As String = ValidateData(ws, "tbltensp", "ten_san_pham_vn")
            Dim checkspen As String = ValidateData(ws, "tbltensp", "ten_san_pham_en")
            Dim checkhsx As String = ValidateData(ws, "tblhsx1", "hang_san_xuat_vn")
            Dim checknmsx As String = ValidateData(ws, "tblchungchi", "nha_may_san_xuat")
            Dim checkcc As String = ValidateData(ws, "tblchungchi", "so_gcn_iso_pt1")
            Dim checkdvdk As String = ValidateData(ws, "tbldvdk", "ten_don_vi_do_kiem_vn")
            Dim listloi As String() = {checkdvcnhq, checkdvbp, checkspvn, checkspen, checkdvdk}
            Dim khongtrung As String = String.Join(vbCrLf, listloi.Where(Function(x) Not String.IsNullOrWhiteSpace(x)))
            If khongtrung <> "" Then
                Dim frm = New frmThongBao(khongtrung)
                frm.ShowDialog()
                'Exit Sub
            End If
            Dim CacCot As String = "stt,so_ho_so,so_tbg,ngay_tiep_nhan,nguoi_tiep_nhan,trang_thai,ma_i,qrcode,tra_kq_tai,hinh_thuc_tra"

            Dim giatris As String = ""
            For hang As Integer = 1 To ws.Rows.Count - 1
                Dim values As String = $"{hang},'{txtSoHs.Text}','{txtSoHs.Text.Trim.Replace($"{Now.Date.Year}/", $"{Now.Date.Year}/BG-")}','{dateNgaytn.DateTime:yyyy-MM-dd}','{hoten}','Đăng ký mới','{ma_i}','{MD5Hash(txtSoHs.Text + hoten)}','{CbTraTai.Text}','{CbHinhThucTra.Text}'"
                For cot As Integer = 0 To ws.CalculateMaxUsedColumns - 1
                    Dim cotI As String = $"{ws.Cells(0, cot).Value}".Trim
                    If hang = 1 Then
                        CacCot += "," + cotI
                    End If
                    Dim giatri As String = $"{ws.Cells(hang, cot).Value}".Trim
                    If IsDate(giatri) = True Then
                        Dim dgiatri As Date = Convert.ToDateTime(giatri)
                        giatri = $"{dgiatri:yyyy-MM-dd}"
                    End If
                    If giatri = "" Then
                        values += $",NULL"
                    Else
                        If giatri = "Bắt buộc" Then giatri = "A"
                        values += $",'{giatri.Replace("'", "''")}'"
                    End If
                Next
                If giatris = "" Then
                    giatris = "(" + values + ")"
                Else
                    giatris += ",(" + values + ")"
                End If
            Next
            'Debug.Print($"INSERT INTO tblcnhq({CacCot}) VALUES{giatris}")
            MyUpdateData($"INSERT INTO tblcnhq({CacCot}) VALUES{giatris}")
            sohoso = txtSoHs.Text
            Them = False
            NeedReload = True
            TimerLoad.Enabled = True
        End If
    End Sub

    Private Sub btAdd2_Click(sender As Object, e As EventArgs)
        If sluDn1.Text = "" Then
            MsgBox("Bạn phải chọn tên doanh nghiệp đề nghị CNHQ trước", vbInformation)
            Exit Sub
        End If
        idDN1 = sluDn1.EditValue.ToString
        Dim frm = New frmDn2
        frm.ShowDialog()
        sluKh1_EditValueChanged(Nothing, Nothing)
    End Sub

    Private Sub btAdd3_Click(sender As Object, e As EventArgs)
        If sluDn2.Text = "" Then
            MsgBox("Bạn phải chọn tên doanh nghiệp báo phí trước", vbInformation)
            Exit Sub
        End If
        idDN2 = sluDn2.EditValue.ToString
        Dim frm = New frmNLH
        frm.ShowDialog()
        sluKh2_EditValueChanged(Nothing, Nothing)
    End Sub

    Private Sub cbNguonGoc_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbNguonGoc.SelectedIndexChanged

    End Sub

End Class