Imports DevExpress.XtraEditors.Controls
Imports GemBox.Document
Imports GemBox.Document.Tables

Public Class frmDoanDg
    Private Sub frmDoanDg_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim dk As String
        dk = $"ma_i='{ma_i}'"
        If ma_i = "C" Then
            'dk = $"ma_i='{ma_i}'"
        Else
            'dk = "ma_i='A' OR ma_i='B'"
        End If
        MyDataTableToCombobox(cbTruongDoan, $"SELECT hoten from tblcanbo WHERE {dk} AND trangthai='Enable' ORDER BY hoten")
        MyDataTableToCombobox(cbEmailTd, $"SELECT email from tblcanbo WHERE {dk} AND trangthai='Enable' ORDER BY hoten")
        MyDataTableToCombobox(cbThanhVien, $"SELECT hoten from tblcanbo WHERE {dk} AND trangthai='Enable' ORDER BY hoten")
        MyDataTableToCombobox(cbEmailTv, $"SELECT email from tblcanbo WHERE {dk} AND trangthai='Enable' ORDER BY hoten")

        MyDataTableToCombobox(cbNguoiDx, $"SELECT hoten from tblcanbo WHERE {dk} AND trangthai='Enable' ORDER BY hoten")
        MyDataTableToCombobox(cbPTBP, $"SELECT hoten from tblcanbo WHERE phongban='{phongban}' AND chucdanh<>'Chuyên viên' ORDER BY hoten")

        MyDataTableToCombobox(cbLaiXe, $"SELECT hoten from tblcanbo WHERE chucdanh='Lái xe' AND {dk} ORDER BY hoten")
        cbLaiXe.Properties.Items.Add("Không sử dụng xe Trung tâm")
        MyDataTableToCombobox(cbEmailLx, $"SELECT email from tblcanbo WHERE chucdanh='Lái xe' AND {dk} ORDER BY email")
        cbEmailLx.Properties.Items.Add("")
        MyDataTableToCombobox(cbNpc, $"SELECT email from tblcanbo WHERE quyengv=True AND {dk}")
        If cbNpc.Properties.Items.Count > 0 Then
            cbNpc.Text = cbNpc.Properties.Items(0).ToString
        End If
        txtSohs.Text = $"Số hồ sơ: {sohoso}, phương thức {phuongthuc}"
        Dim dt1 As DataTable = MyLoadDataTable($"SELECT * FROM tblcnhq WHERE so_ho_so = '{sohoso}' AND truongdoan IS NOT NULL")
        If dt1.Rows.Count > 0 Then
            bindControl(NgayGiaoDg, dt1, "ngaydg")
            bindControl(NgayHoanThanhDg, dt1, "ngay_hoan_thanh_dg")
            bindControl(cbTruongDoan, dt1, "truongdoan")
            bindControl(cbThanhVien, dt1, "thanhvien")
            bindControl(cbEmailTd, dt1, "email_td")
            bindControl(cbEmailTv, dt1, "email_tv")
            bindControl(cbLaiXe, dt1, "laixe")
            bindControl(cbEmailLx, dt1, "email_lx")
            bindControl(cbNguoiDx, dt1, "nguoidexuat")
            bindControl(cbPTBP, dt1, "phutrachbp")
            Gr4.Enabled = True
        Else
            NgayGiaoDg.DateTime = Now
            cbNguoiDx.Text = hoten
            If cbPTBP.Properties.Items.Count > 0 Then
                cbPTBP.Text = cbPTBP.Properties.Items(0).ToString
            End If
            Gr4.Enabled = False
        End If

        cbEmailNguoiGv.Properties.Items.Add(email)
        cbEmailNguoiGv.Text = email
    End Sub

    Private Sub btUpdateTbp_Click(sender As Object, e As EventArgs) Handles btUpdateTbp.Click
        If NgayGiaoDg.Text.Trim = "" Then
            MsgBox("Bạn chưa nhập ngày đánh giá", vbExclamation)
            Exit Sub
        End If
        If cbTruongDoan.Text.Trim = "" Then
            MsgBox("Bạn chưa nhập Trưởng đoàn", vbExclamation)
            Exit Sub
        End If
        If cbThanhVien.Text.Trim = "" Then
            MsgBox("Bạn chưa nhập Thành viên", vbExclamation)
            Exit Sub
        End If

        Cursor = Cursors.WaitCursor
        btUpdateTbp.Enabled = False
        Dim sql As String = $"UPDATE tblcnhq SET nguoigiaodg='{hoten}',
        truongdoan='{cbTruongDoan.Text}',thanhvien='{cbThanhVien.Text}',ngaydg='{NgayGiaoDg.DateTime:yyyy-MM-dd}',email_td='{cbEmailTd.Text}',
        email_tv='{cbEmailTv.Text}',nguoidexuat='{cbNguoiDx.Text}',email_lx='{cbEmailLx.Text}',laixe='{cbLaiXe.Text}',phutrachbp='{cbPTBP.Text}' WHERE so_ho_so='{sohoso}'"
        If MyUpdateData(sql) = False Then
            Cursor = Cursors.Arrow
            MsgBox("Giao xử lý không thành công!", vbExclamation)
            Me.Close()
        Else
            Dim title As String = "Đoàn đánh giá, lấy mẫu"
            Dim borderStyle As String = """border: 1px solid grey; padding: 8px;"""
            Dim content As String = "
                <table style=""border-collapse: collapse; width: 100%;"">
                    <tr><td style=" + borderStyle + ">Số hồ sơ</th>      <td style=" + borderStyle + ">" + sohoso + "</td></tr>
                    <tr><td style=" + borderStyle + ">Phương thức</th>      <td style=" + borderStyle + ">" + phuongthuc + "</td></tr>
                    <tr><td style=" + borderStyle + ">Trưởng đoàn</th>      <td style=" + borderStyle + ">" + cbTruongDoan.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Thành viên</th>  <td style=" + borderStyle + ">" + cbThanhVien.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Ngày đánh giá</td>   <td style=" + borderStyle + ">" + $"{NgayGiaoDg.DateTime:dd/MM/yyyy}" + "</td></tr>
                </table>"
            Email_To = cbEmailTd.Text
            If cbEmailLx.Text = "" Then
                Email_Cc = cbEmailTv.Text + ";" + email
            Else
                content = "
                <table style=""border-collapse: collapse; width: 100%;"">
                    <tr><td style=" + borderStyle + ">Số hồ sơ</th>      <td style=" + borderStyle + ">" + sohoso + "</td></tr>
                    <tr><td style=" + borderStyle + ">Phương thức</th>      <td style=" + borderStyle + ">" + phuongthuc + "</td></tr>
                    <tr><td style=" + borderStyle + ">Trưởng đoàn</th>      <td style=" + borderStyle + ">" + cbTruongDoan.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Thành viên</th>  <td style=" + borderStyle + ">" + cbThanhVien.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Lái xe</th>  <td style=" + borderStyle + ">" + cbLaiXe.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Ngày đánh giá</td>   <td style=" + borderStyle + ">" + $"{NgayGiaoDg.DateTime:dd/MM/yyyy}" + "</td></tr>
                </table>"
                Email_Cc = cbEmailTv.Text + ";" + cbEmailLx.Text + ";" + email
            End If
            If ckcSendEmail.Checked = True Then
                SendMail1(content, title, hoten)
            End If
            Cursor = Cursors.Arrow
        End If
    End Sub

    Private Sub cbNguoixuly_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbTruongDoan.SelectedIndexChanged

    End Sub

    Private Sub cbNguoixuly_Closed(sender As Object, e As ClosedEventArgs) Handles cbTruongDoan.Closed
        If cbTruongDoan.Text <> "" Then
            cbEmailTd.Text = cbEmailTd.Properties.Items(cbTruongDoan.SelectedIndex).ToString
        End If
    End Sub

    Private Sub cbNguoithamdinh_Closed(sender As Object, e As ClosedEventArgs) Handles cbThanhVien.Closed
        If cbThanhVien.Text <> "" Then
            cbEmailTv.Text = cbEmailTv.Properties.Items(cbThanhVien.SelectedIndex).ToString
        End If
    End Sub

    Private Sub cbLaiXe_Closed(sender As Object, e As ClosedEventArgs) Handles cbLaiXe.Closed
        If cbLaiXe.Text <> "" Then
            cbEmailLx.Text = cbEmailLx.Properties.Items(cbLaiXe.SelectedIndex).ToString
        End If
    End Sub

    Private Sub btExport_Click(sender As Object, e As EventArgs) Handles btExport.Click
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")
        Dim TbpFolder As String
        FolderBrowserDialog.SelectedPath = GetFromReg("tbpfolder")
        If FolderBrowserDialog.ShowDialog = DialogResult.OK Then
            TbpFolder = FolderBrowserDialog.SelectedPath
            SaveToReg("tbpfolder", FolderBrowserDialog.SelectedPath)
        Else
            Exit Sub
        End If

        CreateFolder(TbpFolder)

        Dim sql As String = $"SELECT * FROM {BangCnhq} WHERE so_ho_so = '{sohoso}'"
        Dim dt As DataTable = MyLoadDataTable(sql)

        Dim so_ho_so As String = dt.Rows(0).Item("so_ho_so").ToString
        Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString
        Dim ngaydg As String = dt.Rows(0).Item("ngaydg").ToString
        If IsDate(ngaydg) Then
            ngaydg = $"{Convert.ToDateTime(ngaydg):dd/MM/yyyy}"
        End If
        Dim email_nhan_hoa_don As String = dt.Rows(0).Item("email_nhan_hoa_don").ToString
        Dim don_vi_de_nghi_cnhq_vn As String = dt.Rows(0).Item("don_vi_de_nghi_cnhq_vn").ToString
        Dim dia_chi_dang_ky_kinh_doanh As String = dt.Rows(0).Item("dia_chi_dang_ky_kinh_doanh").ToString
        Dim dia_chi_danh_gia As String = dt.Rows(0).Item("dia_chi_danh_gia").ToString

        Dim ky_hieu As String = dt.Rows(0).Item("ky_hieu").ToString

        Dim phuong_thuc_chung_nhan As String = dt.Rows(0).Item("phuong_thuc_chung_nhan").ToString

        Dim so_gcn_iso_pt1 As String
        Dim ngay_cap_iso_pt1 As String
        Dim ngay_het_han_iso_pt1 As String

        Dim so_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("so_dang_ky_ktcl_pt7").ToString
        Dim ngay_xac_nhan_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("ngay_xac_nhan_dang_ky_ktcl_pt7").ToString
        Dim so_to_khai_hai_quan_pt7 As String = dt.Rows(0).Item("so_to_khai_hai_quan_pt7").ToString
        Dim ngay_to_khai_hai_quan_pt7 As String = dt.Rows(0).Item("ngay_to_khai_hai_quan_pt7").ToString
        Dim so_luong_sp_cua_lo_hang_pt7 As String = dt.Rows(0).Item("so_luong_sp_cua_lo_hang_pt7").ToString
        Dim loai_chung_chi As String

        Dim truongdoan As String = dt.Rows(0).Item("truongdoan").ToString
        Dim thanhvien As String = dt.Rows(0).Item("thanhvien").ToString
        Dim nguoidexuat As String = dt.Rows(0).Item("nguoidexuat").ToString
        Dim phutrachbp As String = dt.Rows(0).Item("phutrachbp").ToString
        Dim laixe As String = dt.Rows(0).Item("laixe").ToString

        Dim ngaydx As String = $"ngày {Now.Day:00} tháng {Now.Month:00} năm {Now.Year}"
        Dim tbpFilePath As String = $"{TbpFolder}\{so_ho_so.Replace("/", "-")}-PĐX-PT{phuong_thuc_chung_nhan}.docx"

        Dim kyhieu As String = ""

        sql = $"SELECT ROW_NUMBER() OVER (ORDER BY id) AS STT,ten_san_pham_vn,ky_hieu,nguon_goc_nhap_khau_sxtn,quy_chuan_ky_thuat,
        so_gcn_iso_pt1,ngay_cap_iso_pt1,ngay_het_han_iso_pt1,so_dang_ky_ktcl_pt7,so_to_khai_hai_quan_pt7,ngay_to_khai_hai_quan_pt7,
        ngay_xac_nhan_dang_ky_ktcl_pt7,so_luong_sp_cua_lo_hang_pt7,loai_chung_chi 
        FROM tblcnhq WHERE so_ho_so='{so_ho_so}' ORDER BY id"
        dt = MyLoadDataTable(sql)

        '==================================Phiếu đánh giá==================================
        document = DocumentModel.Load($"{RootFolder}\temps\pdg{phuong_thuc_chung_nhan}.docx")
        Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(0), Table)

        For i As Integer = 0 To dt.Rows.Count - 1
            Dim row As New TableRow(document)
            table.Rows.Add(row)
            AddOneCell(row, (i + 1).ToString,,,, HorizontalAlignment.Center)
            AddOneCell(row, $"{dt.Rows(i).Item(1)}")
            AddOneCell(row, $"{dt.Rows(i).Item(2)}")
            If kyhieu = "" Then
                kyhieu = $"{dt.Rows(i).Item(2)}"
            Else
                kyhieu += $"; {dt.Rows(i).Item(2)}"
            End If
        Next

        If IsDate(ngay_to_khai_hai_quan_pt7) Then
            ngay_to_khai_hai_quan_pt7 = $"{Convert.ToDateTime(ngay_to_khai_hai_quan_pt7):dd/MM/yyyy}"
        End If

        If IsDate(ngay_xac_nhan_dang_ky_ktcl_pt7) Then
            ngay_xac_nhan_dang_ky_ktcl_pt7 = $"{Convert.ToDateTime(ngay_xac_nhan_dang_ky_ktcl_pt7):dd/MM/yyyy}"
        End If
        Dim chucdanhtd As String = MyGetOneValue($"SELECT chucdanh FROM tblcanbo WHERE hoten='{truongdoan}'").ToString
        Dim chucdanhtv As String = MyGetOneValue($"SELECT chucdanh FROM tblcanbo WHERE hoten='{thanhvien}'").ToString
        Dim danhxung1 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{truongdoan}'").ToString
        Dim danhxung2 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{thanhvien}'").ToString
        Dim phongbantd As String = MyGetOneValue($"SELECT phongban FROM tblcanbo WHERE hoten='{truongdoan}'").ToString
        Dim phongbantv As String = MyGetOneValue($"SELECT phongban FROM tblcanbo WHERE hoten='{thanhvien}'").ToString
        Dim phongbanlx As String = MyGetOneValue($"SELECT phongban FROM tblcanbo WHERE hoten='{laixe}'").ToString
        Dim danhxung3 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{laixe}'").ToString
        danhxung1 = IIf(danhxung1 = "Nam", "Ông", "Bà").ToString
        danhxung2 = IIf(danhxung2 = "Nam", "Ông", "Bà").ToString
        danhxung3 = IIf(danhxung3 = "Nam", "Ông", "Bà").ToString

        document.Content.Replace("#nam", Now.Year.ToString)
        document.Content.Replace("#ngaydx", ngaydx)
        document.Content.Replace("#tendn", don_vi_de_nghi_cnhq_vn)
        document.Content.Replace("#diachidn", dia_chi_dang_ky_kinh_doanh)
        document.Content.Replace("#diachidg", dia_chi_danh_gia)
        document.Content.Replace("#ngaytn", $"{Convert.ToDateTime(ngay_tiep_nhan):dd/MM/yyyy}")
        document.Content.Replace("#ngaydg", ngaydg)
        document.Content.Replace("#sohoso", so_ho_so)
        document.Content.Replace("#kyhieu", kyhieu)

        document.Content.Replace("#soluong", so_luong_sp_cua_lo_hang_pt7)
        document.Content.Replace("#sodkcl", so_dang_ky_ktcl_pt7)
        document.Content.Replace("#ngaydkcl", ngay_xac_nhan_dang_ky_ktcl_pt7)
        document.Content.Replace("#sotk", so_to_khai_hai_quan_pt7)
        document.Content.Replace("#ngaytk", ngay_to_khai_hai_quan_pt7)

        document.Content.Replace("#truongdoan", truongdoan)
        document.Content.Replace("#thanhvien", thanhvien)
        document.Content.Replace("#chucdanhtd", $"{chucdanhtd}")
        document.Content.Replace("#chucdanhtv", $"{chucdanhtv}")
        document.Content.Replace("#danhxung1", $"{danhxung1}")
        document.Content.Replace("#danhxung2", $"{danhxung2}")
        document.Content.Replace("#ndx", nguoidexuat)
        document.Content.Replace("#ptbp", phutrachbp)

        If laixe <> "Không sử dụng xe Trung tâm" Then
            document.Content.Replace("#oto", "Có")
        Else
            document.Content.Replace("#oto", "Không")
        End If
        '=============================================================================================================
        If FileExists(tbpFilePath) = True Then
            Try
                Kill(tbpFilePath)
            Catch ex As Exception
                MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
            End Try
        End If
        document.Save(tbpFilePath)

        '==================================Kế hoạch đánh giá==================================
        document = DocumentModel.Load($"{RootFolder}\temps\khdg{phuong_thuc_chung_nhan}.docx")
        table = CType(document.GetChildElements(True, ElementType.Table)(2), Table)


        For i As Integer = 0 To dt.Rows.Count - 1
            ky_hieu = dt.Rows(i).Item("ky_hieu").ToString
            so_gcn_iso_pt1 = dt.Rows(i).Item("so_gcn_iso_pt1").ToString
            ngay_cap_iso_pt1 = dt.Rows(i).Item("ngay_cap_iso_pt1").ToString
            ngay_het_han_iso_pt1 = dt.Rows(i).Item("ngay_het_han_iso_pt1").ToString

            so_dang_ky_ktcl_pt7 = dt.Rows(i).Item("so_dang_ky_ktcl_pt7").ToString
            ngay_xac_nhan_dang_ky_ktcl_pt7 = dt.Rows(i).Item("ngay_xac_nhan_dang_ky_ktcl_pt7").ToString
            so_to_khai_hai_quan_pt7 = dt.Rows(i).Item("so_to_khai_hai_quan_pt7").ToString
            ngay_to_khai_hai_quan_pt7 = dt.Rows(i).Item("ngay_to_khai_hai_quan_pt7").ToString
            so_luong_sp_cua_lo_hang_pt7 = dt.Rows(i).Item("so_luong_sp_cua_lo_hang_pt7").ToString
            loai_chung_chi = dt.Rows(i).Item("loai_chung_chi").ToString

            If IsDate(ngay_cap_iso_pt1) Then
                ngay_cap_iso_pt1 = $"{Convert.ToDateTime(ngay_cap_iso_pt1):dd/MM/yyyy}"
            End If

            If IsDate(ngay_het_han_iso_pt1) Then
                ngay_het_han_iso_pt1 = $"{Convert.ToDateTime(ngay_het_han_iso_pt1):dd/MM/yyyy}"
            End If

            If IsDate(ngay_to_khai_hai_quan_pt7) Then
                ngay_to_khai_hai_quan_pt7 = $"{Convert.ToDateTime(ngay_to_khai_hai_quan_pt7):dd/MM/yyyy}"
            End If

            If IsDate(ngay_xac_nhan_dang_ky_ktcl_pt7) Then
                ngay_xac_nhan_dang_ky_ktcl_pt7 = $"{Convert.ToDateTime(ngay_xac_nhan_dang_ky_ktcl_pt7):dd/MM/yyyy}"
            End If

            Dim pt As String = ""
            If phuong_thuc_chung_nhan = "1" Then
                pt = $"Phương thức 1 (Sản phẩm đề nghị CNHQ được sản xuất trên dây chuyền được cấp chứng chỉ chứng nhận phù hợp tiêu chuẩn {loai_chung_chi} số {so_gcn_iso_pt1}, có hiệu lực từ {ngay_cap_iso_pt1} đến {ngay_het_han_iso_pt1})
"
            End If
            If phuong_thuc_chung_nhan = "7" Then
                pt = $"Phương thức 7 (Lô hàng gồm {so_luong_sp_cua_lo_hang_pt7} chiếc ký hiệu {kyhieu}; Lô hàng có ĐKCL số {so_dang_ky_ktcl_pt7} ngày {ngay_xac_nhan_dang_ky_ktcl_pt7}, tờ khai thông quan số {so_to_khai_hai_quan_pt7} ngày {ngay_to_khai_hai_quan_pt7})"
            End If
            Dim row As New TableRow(document)
            table.Rows.Add(row)
            AddOneCell(row, (i + 1).ToString,,,, HorizontalAlignment.Center)
            AddOneCell(row, $"{dt.Rows(i).Item(1)}")
            AddOneCell(row, $"{dt.Rows(i).Item(2)}")
            AddOneCell(row, $"{dt.Rows(i).Item(3)}")
            AddOneCell(row, pt)
            AddOneCell(row, $"{dt.Rows(i).Item(4)}")
        Next
        Dim tenvt As String = $"{Tenviettat(truongdoan)}; {Tenviettat(thanhvien)}"
        document.Content.Replace("#nam", Now.Year.ToString)
        document.Content.Replace("#ngaydx", ngaydx)
        document.Content.Replace("#tendn", don_vi_de_nghi_cnhq_vn)
        document.Content.Replace("#diachidn", dia_chi_dang_ky_kinh_doanh)
        document.Content.Replace("#diachidg", dia_chi_danh_gia)
        document.Content.Replace("#ngaytn", $"{Convert.ToDateTime(ngay_tiep_nhan):dd/MM/yyyy}")
        document.Content.Replace("#ngaydg", ngaydg)
        document.Content.Replace("#sohoso", so_ho_so)
        document.Content.Replace("#kyhieu", kyhieu)

        document.Content.Replace("#soluong", so_luong_sp_cua_lo_hang_pt7)
        document.Content.Replace("#sodkcl", so_dang_ky_ktcl_pt7)
        document.Content.Replace("#ngaydkcl", ngay_xac_nhan_dang_ky_ktcl_pt7)
        document.Content.Replace("#sotk", so_to_khai_hai_quan_pt7)
        document.Content.Replace("#ngaytk", ngay_to_khai_hai_quan_pt7)

        document.Content.Replace("#truongdoan", $"{truongdoan} ({Tenviettat(truongdoan)})")
        document.Content.Replace("#thanhvien", $"{thanhvien} ({Tenviettat(thanhvien)})")
        document.Content.Replace("#chucdanhtd", $"{chucdanhtd}")
        document.Content.Replace("#chucdanhtv", $"{chucdanhtv}")
        document.Content.Replace("#danhxung1", $"{danhxung1}")
        document.Content.Replace("#danhxung2", $"{danhxung2}")
        document.Content.Replace("#tenvt", tenvt)
        document.Content.Replace("#ndx", nguoidexuat)
        document.Content.Replace("#ptbp", phutrachbp)

        document.Content.Replace("#ldtt", ldtt)
        document.Content.Replace("#chucdanh", chucdanh)

        tbpFilePath = $"{TbpFolder}\{so_ho_so.Replace("/", "-")}-KHĐG-PT{phuong_thuc_chung_nhan}.docx"
        '=============================================================================================================
        If FileExists(tbpFilePath) = True Then
            Try
                Kill(tbpFilePath)
            Catch ex As Exception
                MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
            End Try
        End If

        document.Save(tbpFilePath)

        '==================================Quyết định công tác==================================
        document = DocumentModel.Load($"{RootFolder}\temps\qdct.docx")
        document.Content.Replace("#nam", Now.Year.ToString)
        document.Content.Replace("#ngaydg", ngaydg)

        Dim dclm As String() = Split(dia_chi_danh_gia, ",")
        If dclm.Length > 1 Then
            document.Content.Replace("#dclm", dclm(dclm.Length - 1).Trim)
        Else
            document.Content.Replace("#dclm", "Chưa có địa chỉ đánh giá, lấy mẫu")
        End If

        document.Content.Replace("#tinh", tinh)
        document.Content.Replace("#truongdoan", $"{truongdoan}")
        document.Content.Replace("#thanhvien", $"{thanhvien}")

        document.Content.Replace("#phongbantd", $"{phongbantd}")
        document.Content.Replace("#phongbantv", $"{phongbantv}")

        document.Content.Replace("#chucdanhtd", $"{chucdanhtd}")
        document.Content.Replace("#chucdanhtv", $"{chucdanhtv}")



        Dim doandg As String = $"1. {danhxung1} {truongdoan}, {chucdanhtd}, {phongbantd}, Trưởng đoàn"
        If thanhvien <> "" Then
            doandg += $";{vbCrLf}2. {danhxung2} {thanhvien}, {chucdanhtv}, {phongbantv}, Thành viên"
        Else
            doandg += $"."
        End If

        If laixe <> "Không sử dụng xe Trung tâm" Then
            doandg += $";{vbCrLf}3. {danhxung3} {laixe}, Lái xe, {phongbanlx}, Thành viên."
        Else
            doandg += $"."
        End If

        document.Content.Replace("#doandg", $"{doandg}")

        tbpFilePath = $"{TbpFolder}\{so_ho_so.Replace("/", "-")}-QĐCT-PT{phuong_thuc_chung_nhan}.docx"
        '=============================================================================================================
        If FileExists(tbpFilePath) = True Then
            Try
                Kill(tbpFilePath)
            Catch ex As Exception
                MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
            End Try
        End If

        document.Save(tbpFilePath)
        Me.Close()
        OpenFolder(TbpFolder)
    End Sub

    Private Sub cbThanhVien_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbThanhVien.SelectedIndexChanged

    End Sub

    Private Sub frmDoanDg_Closed(sender As Object, e As EventArgs) Handles Me.Closed
        If btUpdateTbp.Enabled = False Then
            frmMain.tmLoad.Enabled = True
        End If
    End Sub

    Private Sub btXacNhan_Click(sender As Object, e As EventArgs) Handles btXacNhan.Click
        If NgayHoanThanhDg.Text.Trim = "" Then
            MsgBox("Bạn chưa nhập ngày hoàn thành đánh giá", vbExclamation)
            Exit Sub
        End If

        Cursor = Cursors.WaitCursor
        btXacNhan.Enabled = False
        Dim sql As String = $"UPDATE tblcnhq SET ngay_hoan_thanh_dg='{NgayHoanThanhDg.DateTime:yyyy-MM-dd}' WHERE so_ho_so='{sohoso}'"
        If MyUpdateData(sql) = False Then
            Cursor = Cursors.Arrow
            MsgBox("Xác nhận hoàn thành đánh giá không thành công!", vbExclamation)
            Me.Close()
        Else
            Dim title As String = "Hoàn thành đánh giá, lấy mẫu"
            Dim borderStyle As String = """border: 1px solid grey; padding: 8px;"""
            Dim content As String = "
                <table style=""border-collapse: collapse; width: 100%;"">
                    <tr><td style=" + borderStyle + ">Số hồ sơ</th>      <td style=" + borderStyle + ">" + sohoso + "</td></tr>
                    <tr><td style=" + borderStyle + ">Phương thức</th>      <td style=" + borderStyle + ">" + phuongthuc + "</td></tr>
                    <tr><td style=" + borderStyle + ">Trưởng đoàn</th>      <td style=" + borderStyle + ">" + cbTruongDoan.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Thành viên</th>  <td style=" + borderStyle + ">" + cbThanhVien.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Ngày đánh giá</td>   <td style=" + borderStyle + ">" + $"{NgayGiaoDg.DateTime:dd/MM/yyyy}" + "</td></tr>
                    <tr><td style=" + borderStyle + ">Ngày hoàn thành đánh giá</td>   <td style=" + borderStyle + ">" + $"{NgayHoanThanhDg.DateTime:dd/MM/yyyy}" + "</td></tr>
                </table>"
            Email_To = cbNpc.Text
            Email_Cc = cbEmailTv.Text + ";" + cbEmailTd.Text + ";" + email
            If ckcSendNpc.Checked = True Then
                SendMail1(content, title, hoten)
            End If
            Cursor = Cursors.Arrow
        End If
    End Sub

    Private Sub BtExportBBLV_Click(sender As Object, e As EventArgs) Handles BtExportBBLV.Click
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")
        Dim TbpFolder As String
        FolderBrowserDialog.SelectedPath = GetFromReg("tbpfolder")
        If FolderBrowserDialog.ShowDialog = DialogResult.OK Then
            TbpFolder = FolderBrowserDialog.SelectedPath
            SaveToReg("tbpfolder", FolderBrowserDialog.SelectedPath)
        Else
            Exit Sub
        End If

        CreateFolder(TbpFolder)

        Dim sql As String = $"SELECT * FROM {BangCnhq} WHERE so_ho_so = '{sohoso}'"
        Dim dt As DataTable = MyLoadDataTable(sql)

        Dim so_ho_so As String = dt.Rows(0).Item("so_ho_so").ToString
        Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString
        Dim ngaydg As String = dt.Rows(0).Item("ngaydg").ToString
        If IsDate(ngaydg) Then
            ngaydg = $"{Convert.ToDateTime(ngaydg):dd/MM/yyyy}"
        End If
        Dim email_nhan_hoa_don As String = dt.Rows(0).Item("email_nhan_hoa_don").ToString
        Dim don_vi_de_nghi_cnhq_vn As String = dt.Rows(0).Item("don_vi_de_nghi_cnhq_vn").ToString
        Dim dia_chi_dang_ky_kinh_doanh As String = dt.Rows(0).Item("dia_chi_dang_ky_kinh_doanh").ToString
        Dim dia_chi_danh_gia As String = dt.Rows(0).Item("dia_chi_danh_gia").ToString

        Dim ky_hieu As String = dt.Rows(0).Item("ky_hieu").ToString

        Dim phuong_thuc_chung_nhan As String = dt.Rows(0).Item("phuong_thuc_chung_nhan").ToString

        Dim so_gcn_iso_pt1 As String
        Dim ngay_cap_iso_pt1 As String
        Dim ngay_het_han_iso_pt1 As String

        Dim so_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("so_dang_ky_ktcl_pt7").ToString
        Dim ngay_xac_nhan_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("ngay_xac_nhan_dang_ky_ktcl_pt7").ToString
        Dim so_to_khai_hai_quan_pt7 As String = dt.Rows(0).Item("so_to_khai_hai_quan_pt7").ToString
        Dim ngay_to_khai_hai_quan_pt7 As String = dt.Rows(0).Item("ngay_to_khai_hai_quan_pt7").ToString
        Dim so_luong_sp_cua_lo_hang_pt7 As String = dt.Rows(0).Item("so_luong_sp_cua_lo_hang_pt7").ToString

        Dim nguoi_dai_dien As String = dt.Rows(0).Item("nguoi_dai_dien").ToString

        Dim loai_chung_chi As String '

        Dim truongdoan As String = dt.Rows(0).Item("truongdoan").ToString
        Dim thanhvien As String = dt.Rows(0).Item("thanhvien").ToString
        Dim nguoidexuat As String = dt.Rows(0).Item("nguoidexuat").ToString
        Dim phutrachbp As String = dt.Rows(0).Item("phutrachbp").ToString
        Dim serial_mau_san_pham_do_kiem As String = dt.Rows(0).Item("serial_mau_san_pham_do_kiem").ToString

        Dim ngaybb As String = $"ngày {Now.Day:00} tháng {Now.Month:00} năm {Now.Year}"
        Dim tbpFilePath As String = $"{TbpFolder}\{so_ho_so.Replace("/", "-")}-BBLV-PT{phuong_thuc_chung_nhan}.docx"

        Dim kyhieu As String = ""

        Dim noidung As String = ""

        sql = $"SELECT ROW_NUMBER() OVER (ORDER BY id) AS STT,ten_san_pham_vn,ky_hieu,serial_mau_san_pham_do_kiem,nguon_goc_nhap_khau_sxtn,quy_chuan_ky_thuat,
        so_gcn_iso_pt1,ngay_cap_iso_pt1,ngay_het_han_iso_pt1,so_dang_ky_ktcl_pt7,so_to_khai_hai_quan_pt7,ngay_to_khai_hai_quan_pt7,
        ngay_xac_nhan_dang_ky_ktcl_pt7,so_luong_sp_cua_lo_hang_pt7,loai_chung_chi
        FROM tblcnhq WHERE so_ho_so='{so_ho_so}' ORDER BY id"
        dt = MyLoadDataTable(sql)

        '==================================Biên bản làm việc==================================
        document = DocumentModel.Load($"{RootFolder}\temps\bblv{phuong_thuc_chung_nhan}.docx")
        Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(0), Table)

        For i As Integer = 0 To dt.Rows.Count - 1
            Dim row As New TableRow(document)
            table.Rows.Add(row)
            AddOneCell(row, (i + 1).ToString,,,, HorizontalAlignment.Center)
            AddOneCell(row, $"{dt.Rows(i).Item(1)}")
            AddOneCell(row, $"{dt.Rows(i).Item(2)} (Lô hàng {dt.Rows(i).Item("so_luong_sp_cua_lo_hang_pt7")} chiếc)")
            AddOneCell(row, $"{dt.Rows(i).Item(3)}")
            If kyhieu = "" Then
                kyhieu = $"{dt.Rows(i).Item(2)}"
            Else
                kyhieu += $"; {dt.Rows(i).Item(2)}"
            End If
            If dt.Rows.Count = 1 Then
                noidung = $"Lô hàng gồm {dt.Rows(i).Item("so_luong_sp_cua_lo_hang_pt7")} chiếc ký hiệu {dt.Rows(i).Item(2)}, xuất xứ Việt Nam, mỗi sản phẩm đựng trong 01 hộp riêng"
            Else
                noidung += $"{vbCrLf}+ Lô hàng {i + 1}: gồm {dt.Rows(i).Item("so_luong_sp_cua_lo_hang_pt7")} chiếc ký hiệu {dt.Rows(i).Item(2)}, xuất xứ Việt Nam, mỗi sản phẩm đựng trong 01 hộp riêng"
            End If
        Next

        If IsDate(ngay_to_khai_hai_quan_pt7) Then
            ngay_to_khai_hai_quan_pt7 = $"{Convert.ToDateTime(ngay_to_khai_hai_quan_pt7):dd/MM/yyyy}"
        End If

        If IsDate(ngay_xac_nhan_dang_ky_ktcl_pt7) Then
            ngay_xac_nhan_dang_ky_ktcl_pt7 = $"{Convert.ToDateTime(ngay_xac_nhan_dang_ky_ktcl_pt7):dd/MM/yyyy}"
        End If
        Dim chucdanhtd As String = MyGetOneValue($"SELECT chucdanh FROM tblcanbo WHERE hoten='{truongdoan}'").ToString
        Dim chucdanhtv As String = MyGetOneValue($"SELECT chucdanh FROM tblcanbo WHERE hoten='{thanhvien}'").ToString
        Dim danhxung1 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{truongdoan}'").ToString
        Dim danhxung2 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{thanhvien}'").ToString
        Dim phongbantd As String = MyGetOneValue($"SELECT phongban FROM tblcanbo WHERE hoten='{truongdoan}'").ToString
        Dim phongbantv As String = MyGetOneValue($"SELECT phongban FROM tblcanbo WHERE hoten='{thanhvien}'").ToString
        danhxung1 = IIf(danhxung1 = "Nam", "Ông", "Bà").ToString
        danhxung2 = IIf(danhxung2 = "Nam", "Ông", "Bà").ToString

        document.Content.Replace("#nam", Now.Year.ToString)
        document.Content.Replace("#ngaybb", ngaybb)
        document.Content.Replace("#tendn", don_vi_de_nghi_cnhq_vn)
        document.Content.Replace("#diachidn", dia_chi_dang_ky_kinh_doanh)
        document.Content.Replace("#diachidg", dia_chi_danh_gia)
        document.Content.Replace("#ngaytn", $"{Convert.ToDateTime(ngay_tiep_nhan):dd/MM/yyyy}")
        document.Content.Replace("#ngaydg", ngaydg)
        document.Content.Replace("#sohoso", so_ho_so)
        document.Content.Replace("#kyhieu", kyhieu)

        document.Content.Replace("#soluong", so_luong_sp_cua_lo_hang_pt7)
        document.Content.Replace("#sodkcl", so_dang_ky_ktcl_pt7)
        document.Content.Replace("#ngaydkcl", ngay_xac_nhan_dang_ky_ktcl_pt7)
        document.Content.Replace("#sotk", so_to_khai_hai_quan_pt7)
        document.Content.Replace("#ngaytk", ngay_to_khai_hai_quan_pt7)

        document.Content.Replace("#truongdoan", truongdoan)
        document.Content.Replace("#thanhvien", thanhvien)
        document.Content.Replace("#chucdanhtd", $"{chucdanhtd}")
        document.Content.Replace("#chucdanhtv", $"{chucdanhtv}")
        document.Content.Replace("#danhxung1", $"{danhxung1}")
        document.Content.Replace("#danhxung2", $"{danhxung2}")
        document.Content.Replace("#tinh", tinh)
        document.Content.Replace("#daidien", nguoi_dai_dien)
        document.Content.Replace("#somau", $"{dt.Rows.Count:0#}")

        '=============================================================================================================
        If FileExists(tbpFilePath) = True Then
            Try
                Kill(tbpFilePath)
            Catch ex As Exception
                MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
            End Try
        End If
        document.Save(tbpFilePath)

        '==================================Báo cáo đánh giá==================================
        document = DocumentModel.Load($"{RootFolder}\temps\bcdg{phuong_thuc_chung_nhan}.docx")
        table = CType(document.GetChildElements(True, ElementType.Table)(1), Table)

        For i As Integer = 0 To dt.Rows.Count - 1
            ky_hieu = dt.Rows(i).Item("ky_hieu").ToString
            so_gcn_iso_pt1 = dt.Rows(i).Item("so_gcn_iso_pt1").ToString
            ngay_cap_iso_pt1 = dt.Rows(i).Item("ngay_cap_iso_pt1").ToString
            ngay_het_han_iso_pt1 = dt.Rows(i).Item("ngay_het_han_iso_pt1").ToString

            so_dang_ky_ktcl_pt7 = dt.Rows(i).Item("so_dang_ky_ktcl_pt7").ToString
            ngay_xac_nhan_dang_ky_ktcl_pt7 = dt.Rows(i).Item("ngay_xac_nhan_dang_ky_ktcl_pt7").ToString
            so_to_khai_hai_quan_pt7 = dt.Rows(i).Item("so_to_khai_hai_quan_pt7").ToString
            ngay_to_khai_hai_quan_pt7 = dt.Rows(i).Item("ngay_to_khai_hai_quan_pt7").ToString
            so_luong_sp_cua_lo_hang_pt7 = dt.Rows(i).Item("so_luong_sp_cua_lo_hang_pt7").ToString
            loai_chung_chi = dt.Rows(i).Item("loai_chung_chi").ToString

            If IsDate(ngay_cap_iso_pt1) Then
                ngay_cap_iso_pt1 = $"{Convert.ToDateTime(ngay_cap_iso_pt1):dd/MM/yyyy}"
            End If

            If IsDate(ngay_het_han_iso_pt1) Then
                ngay_het_han_iso_pt1 = $"{Convert.ToDateTime(ngay_het_han_iso_pt1):dd/MM/yyyy}"
            End If

            If IsDate(ngay_to_khai_hai_quan_pt7) Then
                ngay_to_khai_hai_quan_pt7 = $"{Convert.ToDateTime(ngay_to_khai_hai_quan_pt7):dd/MM/yyyy}"
            End If

            If IsDate(ngay_xac_nhan_dang_ky_ktcl_pt7) Then
                ngay_xac_nhan_dang_ky_ktcl_pt7 = $"{Convert.ToDateTime(ngay_xac_nhan_dang_ky_ktcl_pt7):dd/MM/yyyy}"
            End If

            Dim pt As String = ""
            If phuong_thuc_chung_nhan = "1" Then
                pt = $"Phương thức 1 (Sản phẩm đề nghị CNHQ được sản xuất trên dây chuyền được cấp chứng chỉ chứng nhận phù hợp tiêu chuẩn {loai_chung_chi} số {so_gcn_iso_pt1}, có hiệu lực từ {ngay_cap_iso_pt1} đến {ngay_het_han_iso_pt1})
"
            End If
            If phuong_thuc_chung_nhan = "7" Then
                pt = $"Phương thức 7 (Lô hàng gồm {so_luong_sp_cua_lo_hang_pt7} chiếc ký hiệu {kyhieu}; Lô hàng có ĐKCL số {so_dang_ky_ktcl_pt7} ngày {ngay_xac_nhan_dang_ky_ktcl_pt7}, tờ khai thông quan số {so_to_khai_hai_quan_pt7} ngày {ngay_to_khai_hai_quan_pt7})"
            End If
            Dim row As New TableRow(document)
            table.Rows.Add(row)
            AddOneCell(row, (i + 1).ToString,,,, HorizontalAlignment.Center)
            AddOneCell(row, $"{dt.Rows(i).Item(1)}")
            AddOneCell(row, $"{dt.Rows(i).Item(2)}")
            AddOneCell(row, $"{dt.Rows(i).Item(3)}")
            AddOneCell(row, pt)
            AddOneCell(row, $"{dt.Rows(i).Item(4)}")
        Next
        Dim tenvt As String = $"{Tenviettat(truongdoan)}; {Tenviettat(thanhvien)}"
        document.Content.Replace("#nam", Now.Year.ToString)
        document.Content.Replace("#ngaybb", ngaybb)
        document.Content.Replace("#tendn", don_vi_de_nghi_cnhq_vn)
        document.Content.Replace("#diachidn", dia_chi_dang_ky_kinh_doanh)
        document.Content.Replace("#diachidg", dia_chi_danh_gia)
        document.Content.Replace("#ngaytn", $"{Convert.ToDateTime(ngay_tiep_nhan):dd/MM/yyyy}")
        document.Content.Replace("#ngaydg", ngaydg)
        document.Content.Replace("#sohoso", so_ho_so)
        document.Content.Replace("#kyhieu", kyhieu)

        document.Content.Replace("#soluong", so_luong_sp_cua_lo_hang_pt7)
        document.Content.Replace("#sodkcl", so_dang_ky_ktcl_pt7)
        document.Content.Replace("#ngaydkcl", ngay_xac_nhan_dang_ky_ktcl_pt7)
        document.Content.Replace("#sotk", so_to_khai_hai_quan_pt7)
        document.Content.Replace("#ngaytk", ngay_to_khai_hai_quan_pt7)

        document.Content.Replace("#truongdoan", $"{truongdoan}")
        document.Content.Replace("#thanhvien", $"{thanhvien}")
        document.Content.Replace("#chucdanhtd", $"{chucdanhtd}")
        document.Content.Replace("#chucdanhtv", $"{chucdanhtv}")
        document.Content.Replace("#danhxung1", $"{danhxung1}")
        document.Content.Replace("#danhxung2", $"{danhxung2}")
        document.Content.Replace("#tenvt", tenvt)
        document.Content.Replace("#ndx", nguoidexuat)
        document.Content.Replace("#ptbp", phutrachbp)

        document.Content.Replace("#ldtt", ldtt)
        document.Content.Replace("#chucdanh", chucdanh)
        document.Content.Replace("#daidien", nguoi_dai_dien)
        document.Content.Replace("#noidung", noidung)

        tbpFilePath = $"{TbpFolder}\{so_ho_so.Replace("/", "-")}-BCĐG-PT{phuong_thuc_chung_nhan}.docx"
        '=============================================================================================================
        If FileExists(tbpFilePath) = True Then
            Try
                Kill(tbpFilePath)
            Catch ex As Exception
                MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
            End Try
        End If

        document.Save(tbpFilePath)


        Me.Close()
        OpenFolder(TbpFolder)
    End Sub
End Class