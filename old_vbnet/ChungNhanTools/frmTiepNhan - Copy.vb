Imports DevExpress.XtraEditors.Controls
Imports GemBox.Pdf
Imports GemBox.Pdf.Content
Imports GemBox.Spreadsheet

Public Class frmTiepNhan
    Private sotn As Integer = 0
    Private ma_sp As String = ""
    Private soluong_qcvn As String = ""
    Private ma_nguon_goc_t As String = ""
    Private ma_nguon_goc_l As String = ""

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
        lblntn.Text = hoten
        ThongTinBoSung = ""
        TimerLoad.Enabled = True
    End Sub

    Private Sub SearchLookUpEdit_Enter(ByVal sender As Object, ByVal e As EventArgs) Handles sluDn1.Enter, sluDn2.Enter, sluSpVn.Enter
        'BeginInvoke(New MethodInvoker(Sub() CType(sender, DevExpress.XtraEditors.SearchLookUpEdit).ShowPopup()))
    End Sub

    Private Sub cmdLuu_Click(sender As Object, e As EventArgs) Handles btSave.Click
        Application.DoEvents()
        If sluDn1.Text = "" Then
            sluDn1.Focus()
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
        Dim soISO As String = IIf(txtISO.Text <> "", $"'{txtISO.Text}'", "NULL").ToString
        Dim LoHang As String = IIf(txtLoHang.Text <> "", $"'{txtLoHang.Text}'", "NULL").ToString
        Dim DKCL As String = IIf(txtDkcl.Text <> "", $"'{txtDkcl.Text}'", "NULL").ToString
        Dim GhiChuLoHang As String = IIf(txtGhiChuLoHang.Text <> "", $"'{txtGhiChuLoHang.Text}'", "NULL").ToString
        Dim SoToKhai As String = IIf(txtSoTK.Text <> "", $"'{txtSoTK.Text}'", "NULL").ToString
        Dim NoiCapIso As String = IIf(txtToChucCapIso.Text <> "", $"'{txtToChucCapIso.Text}'", "NULL").ToString
        Dim LoaiChungChi As String = IIf(cbLoaiCc.Text <> "", $"'{cbLoaiCc.Text}'", "NULL").ToString

        Dim sngayCap As String = IIf(txtNgayCapIso.Text <> "", $"'{txtNgayCapIso.Text.Trim}'", "NULL").ToString
        Dim sngayHetHan As String = IIf(txtNgayHetHanIso.Text <> "", $"'{txtNgayHetHanIso.Text.Trim}'", "NULL").ToString
        Dim sngayDKKTCL As String = IIf(txtNgayDkktCl.Text <> "", $"'{txtNgayDkktCl.Text.Trim}'", "NULL").ToString
        Dim sngayToKhai As String = IIf(txtNgayTk.Text <> "", $"'{txtNgayTk.Text.Trim}'", "NULL").ToString

        Dim kyhieus As String() = Split(kyhieu, ";")
        For i As Integer = 0 To kyhieus.Length - 1
            kyhieu = kyhieus(i).Trim
            If kyhieu.Length > 0 Then
                Dim sql As String = $"INSERT INTO tblcnhq(so_ho_so,ngay_tiep_nhan,nguoi_tiep_nhan,don_vi_de_nghi_cnhq_vn,don_vi_de_nghi_cnhq_en,
        ma_so_dn,dia_chi_dang_ky_kinh_doanh, email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,email_dvbp,
        nguoi_lien_he,so_dien_thoai,email_nlh,cccd,
        ten_san_pham_vn,ten_san_pham_en,ky_hieu,thong_tin_bo_sung,quy_chuan_ky_thuat,phuong_thuc_chung_nhan,
        so_gcn_iso_pt1,to_chuc_cap_iso_pt1,ngay_cap_iso_pt1,ngay_het_han_iso_pt1,nguon_goc_nhap_khau_sxtn,trang_thai,hinhthuc,qrcode,
        so_luong_sp_cua_lo_hang_pt7,so_dang_ky_ktcl_pt7,ngay_xac_nhan_dang_ky_ktcl_pt7,	ngay_to_khai_hai_quan_pt7,so_to_khai_hai_quan_pt7,ghi_chu_thong_tin_lo_hang_pt7,
        ma_nhom_san_pham_ppp,ma_nguon_goc_tl,loai_chung_chi,loaihinh_cnhq,dia_chi_danh_gia,ma_i,hang_san_xuat_vn,nha_may_san_xuat,
        dia_chi_noi_san_xuat,hinh_thuc_nop_hs) 
        VALUES('{txtSoHs.Text.Trim}','{dateNgaytn.DateTime:yyyy-MM-dd}','{lblntn.Text}','{sluDn1.Text}','{txtKh1En.Text}',
        '{txtKh1Maso.Text}','{txtKh1Diachi.Text}','{txtDn1Email.Text}','{sluDn2.Text}','{txtKh2Maso.Text}','{txtKh2Diachi.Text}','{txtDn2Email.Text}',
        '{sluDn3.Text}','{txtDn3DienThoai.Text}','{txtDn3Email.Text}','{txtDn3CCCD.Text}',
        '{sluSpVn.Text.Replace("Phone_", "")}','{txtSpEn.Text}','{kyhieu}','{ThongTinBoSung}','{cbQcvn.Text}','{cbPhuongThuc.Text}',
        {soISO},{NoiCapIso},{sngayCap},{sngayHetHan},'{cbNguonGoc.Text}','Đã tiếp nhận','{cbHinhThuc.Text}','{MD5Hash(txtSoHs.Text + hoten)}',
        {LoHang},{DKCL},{sngayDKKTCL},{sngayToKhai},{SoToKhai},{GhiChuLoHang},'{txtPPP.Text}','{txtTL.Text}',{LoaiChungChi},
        '{cbLoaiHinhCnhq.Text}','{txtDcDg.Text}','{ma_i}','{sluHsx.Text}','{txtNhaMay.Text}','{txtDiaChiNM.Text}','{cbHinhThucNopHs.Text}');
        Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) values(LAST_INSERT_ID(),'{txtSoHs.Text}','Tiếp nhận hồ sơ','{hoten}')"

                If MyUpdateData(sql) = True Then

                End If
            End If
        Next


        'SendMailTiepnhan()

        Cursor = Cursors.Arrow
        Them = False
        sohoso = txtSoHs.Text
        TimerLoad.Enabled = True
        frmMain.tmLoad.Interval = 100
        frmMain.tmLoad.Enabled = True
        gc1.Enabled = False
        gc2.Enabled = False
        gc3.Enabled = False
        gc4.Enabled = False
        grPt1.Enabled = False
        grPt7.Enabled = False
        gc9NLH.Enabled = False
        btAdd.Enabled = True
    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Dim mien As String
        Select Case phongban.ToLower
            Case "chi nhánh miền trung"
                mien = "MT"
            Case "chi nhánh miền nam"
                mien = "MN"
            Case Else
                mien = "MB"
        End Select

        Dim dt1 As DataTable = MyLoadDataTable("SELECT id,don_vi_de_nghi_cnhq_vn,don_vi_de_nghi_cnhq_en,
            ma_so_dn,dia_chi_dang_ky_kinh_doanh, email_nhan_hoa_don FROM tbldn1 ORDER BY don_vi_de_nghi_cnhq_vn")
        FormatSearchLookUpEdit(sluDn1, dt1, "id", "don_vi_de_nghi_cnhq_vn")

        Dim dt3 As DataTable = MyLoadDataTable("SELECT * FROM tbltensp ORDER BY ten_san_pham_vn")
        FormatSearchLookUpEdit(sluSpVn, dt3, "id", "ten_san_pham_vn")
        Dim dt4 As DataTable = MyLoadDataTable("SELECT id,hang_san_xuat_vn, hang_san_xuat_en, pham_vi, nha_may_san_xuat, dia_chi_noi_san_xuat, 
        so_gcn_iso_pt1, ngay_cap_iso_pt1, ngay_het_han_iso_pt1, to_chuc_cap_iso_pt1,loai_chung_chi FROM tblhsx ORDER BY hang_san_xuat_vn")
        FormatSearchLookUpEdit(sluHsx, dt4, "id", "hang_san_xuat_vn")
        MyDataTableToCheckedCombobox(cbQcvn, "SELECT DISTINCT qcvn FROM tblqcvn ORDER BY qcvn")
        MyDataTableToCombobox(cbLoaiCc, "SELECT loai_chung_chi FROM tblloaicc ORDER BY id")

        FormatGrid(GridView3,, False)

        If Them = True Then
            btAdd.Enabled = False
            gc1.Enabled = True
            gc2.Enabled = True
            gc3.Enabled = True
            gc4.Enabled = True
            grPt1.Enabled = True
            grPt7.Enabled = True
            gc9NLH.Enabled = True
            btSave.Enabled = True
            dateNgaytn.DateTime = Now
            Dim sql As String = $"SELECT TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 1), '/', -1)) AS so_ho_so FROM tblcnhq WHERE TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 2), '/', -1)) REGEXP '^[0-9]{{4}}$' AND CAST(TRIM(SUBSTRING_INDEX(SUBSTRING_INDEX(so_ho_so, '/', 2), '/', -1)) AS UNSIGNED) = YEAR(CURDATE()) AND ma_i = '{ma_i}' ORDER BY CAST(SUBSTRING_INDEX(so_ho_so, '/', 1) AS UNSIGNED) DESC LIMIT 1;"
            Debug.Print(sql)
            Dim dttn As DataTable = MyLoadDataTable(sql)

            Dim nam As Integer = Now.Year
            If dttn.Rows.Count = 0 Then
                sotn = 1
            Else
                sotn = CInt(dttn.Rows(0).Item(0).ToString) + 1
            End If

            txtSoHs.Text = $"{sotn:0000}/{nam}/{mien}"
        Else
            btAdd.Enabled = True
            gc1.Enabled = False
            gc2.Enabled = False
            gc3.Enabled = False
            gc4.Enabled = False
            grPt1.Enabled = False
            grPt7.Enabled = False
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
            bindControl(txtDkcl, dt, "so_dang_ky_ktcl_pt7")
            bindControl(txtNgayDkktCl, dt, "ngay_xac_nhan_dang_ky_ktcl_pt7")
            bindControl(txtSoTK, dt, "so_to_khai_hai_quan_pt7")
            bindControl(txtNgayTk, dt, "ngay_to_khai_hai_quan_pt7")
            bindControl(txtLoHang, dt, "so_luong_sp_cua_lo_hang_pt7")
            bindControl(txtGhiChuLoHang, dt, "ghi_chu_thong_tin_lo_hang_pt7")

            bindControl(txtSoHs, dt, "so_ho_so")
            bindControl(dateNgaytn, dt, "ngay_tiep_nhan")
            bindControl(cbPhuongThuc, dt, "phuong_thuc_chung_nhan")
            bindControl(cbNguonGoc, dt, "nguon_goc_nhap_khau_sxtn")
            bindControl(cbLoaiHinhCnhq, dt, "loaihinh_cnhq")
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
            bindControl(txtISO, dt, "so_gcn_iso_pt1")
            bindControl(cbQcvn, dt, "quy_chuan_ky_thuat")

            bindControl(txtPPP, dt, "ma_nhom_san_pham_ppp")
            bindControl(cbLoaiCc, dt, "loai_chung_chi")
            bindControl(txtDcDg, dt, "dia_chi_danh_gia")

            bindControl(txtNhaMay, dt, "nha_may_san_xuat")
            bindControl(txtDiaChiNM, dt, "dia_chi_noi_san_xuat")
            bindControl(txtNgayCapIso, dt, "ngay_cap_iso_pt1")
            bindControl(txtNgayHetHanIso, dt, "ngay_het_han_iso_pt1")
            bindControl(txtToChucCapIso, dt, "to_chuc_cap_iso_pt1")

            Dim dtkh3 As DataTable = MyLoadDataTable($"SELECT id,nguoi_lien_he FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            FormatSearchLookUpEdit(sluDn3, dtkh3, "id", "nguoi_lien_he")

            Dim dtkh2 As DataTable = MyLoadDataTable($"SELECT id,ten_don_vi_bao_phi FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            FormatSearchLookUpEdit(sluDn2, dtkh2, "id", "ten_don_vi_bao_phi")

            Dim dtkh1 As DataTable = MyLoadDataTable($"SELECT id,don_vi_de_nghi_cnhq_vn FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            FormatSearchLookUpEdit(sluDn1, dtkh1, "id", "don_vi_de_nghi_cnhq_vn")

            bindControl(sluDn1, dtkh1, "id")
            bindControl(sluDn2, dtkh2, "id")
            bindControl(sluDn3, dtkh3, "id")

            Dim dtspvn As DataTable = MyLoadDataTable($"SELECT id,ten_san_pham_vn FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            FormatSearchLookUpEdit(sluSpVn, dtspvn, "id", "ten_san_pham_vn")
            bindControl(sluSpVn, dtspvn, "id")
            Dim dthsx As DataTable = MyLoadDataTable($"SELECT id,hang_san_xuat_vn FROM tblcnhq WHERE so_ho_so = '{sohoso}' ORDER BY id")
            FormatSearchLookUpEdit(sluHsx, dthsx, "id", "hang_san_xuat_vn")
            bindControl(sluHsx, dthsx, "id")
        End If

        With dateNgaytn.Properties
            .AllowNullInput = DevExpress.Utils.DefaultBoolean.False
            .NullDate = Date.MinValue
        End With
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

    Private Sub sluKh1_Popup(sender As Object, e As EventArgs) Handles sluDn1.Popup
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn1.Properties.View
        'idDN1 = Convert.ToString(view.GetFocusedRowCellValue("id"))
        If view.Columns.Count > 0 Then
            'view.Columns(0).Visible = False
            view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
        End If
    End Sub

    Private Sub sluHsx_EditValueChanged(sender As Object, e As EventArgs) Handles sluHsx.EditValueChanged
        If Them = True Then
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluHsx.Properties.View
            txtNhaMay.Text = Convert.ToString(view.GetFocusedRowCellValue("nhà_may_san_xuat"))
            txtDiaChiNM.Text = Convert.ToString(view.GetFocusedRowCellValue("dia_chi_noi_san_xuat"))
            txtISO.Text = Convert.ToString(view.GetFocusedRowCellValue("so_gcn_iso_pt1"))
            txtNgayCapIso.Text = Convert.ToString(view.GetFocusedRowCellValue("ngay_cap_iso_pt1"))
            txtNgayHetHanIso.Text = Convert.ToString(view.GetFocusedRowCellValue("ngay_het_han_iso_pt1"))
            txtToChucCapIso.Text = Convert.ToString(view.GetFocusedRowCellValue("to_chuc_cap_iso_pt1"))
            cbLoaiCc.Text = Convert.ToString(view.GetFocusedRowCellValue("loai_chung_chi"))
            If cbNguonGoc.Text = "Nhập khẩu" Then
                If txtNhaMay.Text = "" Then
                    If sluDn1.Text = sluHsx.Text Then
                        ma_nguon_goc_l = "1"
                        txtTL.Text = "A1"
                    Else
                        ma_nguon_goc_l = "3"
                        txtTL.Text = "A3"
                    End If
                Else
                    If sluDn1.Text = sluHsx.Text Then
                        ma_nguon_goc_l = "2"
                        txtTL.Text = "A2"
                    Else
                        ma_nguon_goc_l = "4"
                        txtTL.Text = "A4"
                    End If
                End If
            Else
                If txtNhaMay.Text = "" Then
                    ma_nguon_goc_l = "5"
                    txtTL.Text = "A5"
                Else
                    ma_nguon_goc_l = "6"
                    txtTL.Text = "A6"
                End If
            End If
        End If
    End Sub

    Private Sub sluSpVn_CloseUp(sender As Object, e As CloseUpEventArgs) Handles sluSpVn.CloseUp
        If Them = True Then
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluSpVn.Properties.View
            txtSpEn.Text = Convert.ToString(view.GetFocusedRowCellValue("ten_san_pham_en"))
            Dim ten_sp_vn As String = Convert.ToString(view.GetFocusedRowCellValue("ten_san_pham_vn"))
            Dim sql As String = "SELECT CONCAT(ma_nhom, ma_sp) " & "FROM tblnhomsp " & "WHERE '" & ten_sp_vn & "' LIKE CONCAT(ten_sp, '%')"
            Debug.Print(sql)
            ma_sp = MyGetOneValue(sql).ToString
            txtPPP.Text = ma_sp & soluong_qcvn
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
    Private Sub sluHsx_Popup(sender As Object, e As EventArgs) Handles sluHsx.Popup
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluHsx.Properties.View
        If view.Columns.Count > 0 Then
            'view.Columns(0).Visible = False
            view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
        End If
    End Sub

    Private Sub btAdd_Click(sender As Object, e As EventArgs) Handles btAdd.Click
        Them = False
        gc1.Enabled = False
        gc2.Enabled = False
        gc3.Enabled = False
        gc4.Enabled = True
        grPt1.Enabled = True
        grPt7.Enabled = True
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
        grPt1.Enabled = False
        grPt7.Enabled = False
        gc9NLH.Enabled = False
        btSave.Enabled = False
        btAdd.Enabled = True
    End Sub

    Private Sub tinhTL()
        If cbPhuongThuc.Text = "1" Then
            grPt1.Visible = True
            grPt7.Visible = False
            ma_nguon_goc_t = "A"
            txtTL.Text = ma_nguon_goc_t + ma_nguon_goc_l
        ElseIf cbPhuongThuc.Text = "7" Then
            grPt1.Visible = False
            grPt7.Visible = True
            ma_nguon_goc_l = "1"
            ma_nguon_goc_t = "H"
            txtTL.Text = ma_nguon_goc_t + ma_nguon_goc_l
        ElseIf cbPhuongThuc.Text = "5" Then
            grPt1.Visible = False
            grPt7.Visible = False
            ma_nguon_goc_t = "E"
            txtTL.Text = ma_nguon_goc_t + ma_nguon_goc_l
        End If
    End Sub

    Private Sub cbPhuongThuc_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbPhuongThuc.SelectedIndexChanged
        tinhTL()
    End Sub

    Private Sub cbPhuongThuc_TextChanged(sender As Object, e As EventArgs) Handles cbPhuongThuc.TextChanged
        tinhTL()
    End Sub

    Private Sub sluSpVn_EditValueChanged(sender As Object, e As EventArgs) Handles sluSpVn.EditValueChanged

    End Sub

    Private Sub cbQcvn_EditValueChanged(sender As Object, e As EventArgs) Handles cbQcvn.EditValueChanged

    End Sub

    Private Sub cbQcvn_Closed(sender As Object, e As ClosedEventArgs) Handles cbQcvn.Closed
        soluong_qcvn = $"{cbQcvn.Properties.Items.GetCheckedValues.Count}"
        txtPPP.Text = ma_sp & soluong_qcvn
    End Sub

    Private Sub txtppp_TextChanged(sender As Object, e As EventArgs) Handles txtPPP.TextChanged

    End Sub

    Private Sub GroupControl1_Paint(sender As Object, e As PaintEventArgs) Handles grPt1.Paint

    End Sub

    Private Sub btTTBS_Click(sender As Object, e As EventArgs) Handles btTTBS.Click
        Dim frm = New frmTTBS
        frm.ShowDialog()
        If ThongTinBoSung <> "" Then
            btTTBS.Text = ThongTinBoSung
        End If
    End Sub

    Private Sub btImportFromExcel_Click(sender As Object, e As EventArgs) Handles btImportFromExcel.Click
        opfile.Filter = "Excel file (*.xlsx)|*.xlsx"
        If opfile.ShowDialog = DialogResult.OK Then
            Dim workbook = New ExcelFile

            Dim wb = ExcelFile.Load(opfile.FileName)
            Dim ws = wb.Worksheets(0)
            Dim CacCot As String = "so_ho_so,ngay_tiep_nhan,nguoi_tiep_nhan,trang_thai,ma_i"
            Dim TongCot As Integer = 0
            For i As Integer = 0 To ws.CalculateMaxUsedColumns - 1
                Dim giatri0 As String = $"{ws.Cells(0, i).Value}".Trim
                If giatri0.Length > 1 Then
                    If giatri0 = "don_vi_de_nghi_cnhq_vn" Then
                        Dim giatri1 As String = $"{ws.Cells(1, i).Value}".Trim
                        If MyCheckDataExists($"SELECT don_vi_de_nghi_cnhq_vn FROM tbldn1 WHERE don_vi_de_nghi_cnhq_vn='{giatri1}'") = False Then
                            MsgBox($"Đơn vị đề nghị CNHQ '{giatri1}' không tồn tại trong CSDL, kiểm tra và nhập lại!", vbInformation)
                            Exit Sub
                        End If
                    End If
                        TongCot += 1
                    If CacCot = "" Then
                        CacCot = giatri0
                    Else
                        CacCot += $",{giatri0}"
                    End If
                End If
            Next

            Dim giatris As String = ""
            For hang As Integer = 1 To ws.Rows.Count - 1
                Dim values As String = $"'{txtSoHs.Text}','{dateNgaytn.DateTime:yyyy-MM-dd}','{hoten}','Đã tiếp nhận','{ma_i}'"
                For cot As Integer = 0 To TongCot - 1
                    Dim giatri As String = $"{ws.Cells(hang, cot).Value}".Trim
                    If IsDate(giatri) = True Then
                        Dim dgiatri As Date = Convert.ToDateTime(giatri)
                        giatri = $"{dgiatri:yyyy-MM-dd}"
                    End If
                    If giatri = "" Then
                        values += $",NULL"
                    Else
                        values += $",'{giatri.Replace("'", "''")}'"
                    End If
                Next
                If giatris = "" Then
                    giatris = "(" + values + ")"
                Else
                    giatris += ",(" + values + ")"
                End If
            Next
            MyUpdateData($"INSERT INTO tblcnhq({CacCot}) VALUES{giatris}")
            sohoso = txtSoHs.Text
            Them = False
            TimerLoad.Enabled = True
        End If
    End Sub

    Private Sub frmTiepNhan_Closed(sender As Object, e As EventArgs) Handles Me.Closed
        frmMain.tmLoad.Enabled = True
    End Sub
    Private Sub btAdd2_Click(sender As Object, e As EventArgs) Handles btAdd2.Click
        If sluDn1.Text = "" Then
            MsgBox("Bạn phải chọn tên doanh nghiệp đề nghị CNHQ trước", vbInformation)
            Exit Sub
        End If
        idDN1 = sluDn1.EditValue.ToString
        Dim frm = New frmDn2
        frm.ShowDialog()
        sluKh1_EditValueChanged(Nothing, Nothing)
    End Sub
    Private Sub btAdd3_Click(sender As Object, e As EventArgs) Handles btAdd3.Click
        If sluDn2.Text = "" Then
            MsgBox("Bạn phải chọn tên doanh nghiệp báo phí trước", vbInformation)
            Exit Sub
        End If
        idDN2 = sluDn2.EditValue.ToString
        Dim frm = New frmDn3
        frm.ShowDialog()
        sluKh2_EditValueChanged(Nothing, Nothing)
    End Sub

    Private Sub btAdd1_Click(sender As Object, e As EventArgs) Handles btAdd1.Click
        Dim frm = New frmDn1
        frm.ShowDialog()
        TimerLoad.Enabled = True
    End Sub

    Private Sub cbNguonGoc_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbNguonGoc.SelectedIndexChanged

    End Sub
End Class