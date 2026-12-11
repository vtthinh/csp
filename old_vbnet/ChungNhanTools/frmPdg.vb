Imports GemBox.Document
Imports GemBox.Document.Tables

Public Class frmPdg
    Dim TbpFolder As String
    Private Sub BtExportWord_Click(sender As Object, e As EventArgs) Handles BtExportWord.Click
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")

        Dim FolderBrowserDialog1 As New FolderBrowserDialog
        FolderBrowserDialog1.SelectedPath = GetFromReg("tbpfolder")
        If FolderBrowserDialog1.ShowDialog = DialogResult.OK Then
            TbpFolder = FolderBrowserDialog1.SelectedPath
            SaveToReg("tbpfolder", FolderBrowserDialog1.SelectedPath)
        Else
            Exit Sub
        End If

        CreateFolder(TbpFolder)
        GridView1.PostEditor()
        GridView1.UpdateCurrentRow()

        For i As Integer = 0 To GridView1.RowCount - 1
            Dim chon As Boolean = CBool(GridView1.GetRowCellValue(i, "Chọn"))
            If chon = True Then
                Dim id As Integer = CInt(GridView1.GetRowCellValue(i, "ID"))
                XuatPdg(id)
            End If
        Next
        OpenFolder(TbpFolder)
        Me.Close()
    End Sub

    Private Sub XuatPdg(ByVal id As Integer)
        Try
            Dim sql As String = $"SELECT * FROM tblcnhq WHERE id = {id}"
            Dim dt As DataTable = MyLoadDataTable(sql)

            Dim so_ho_so As String = dt.Rows(0).Item("so_ho_so").ToString
            Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString
            Dim ngaydg As String = dt.Rows(0).Item("ngay_tbp").ToString
            If IsDate(ngaydg) Then
                Dim datedg As Date = Convert.ToDateTime(ngaydg)
                ngaydg = $"ngày {datedg:dd} tháng {datedg:MM} năm {datedg:yyyy}"
            End If
            Dim email_nhan_hoa_don As String = dt.Rows(0).Item("email_nhan_hoa_don").ToString
            Dim don_vi_de_nghi_cnhq_vn As String = dt.Rows(0).Item("don_vi_de_nghi_cnhq_vn").ToString
            Dim dia_chi_dang_ky_kinh_doanh As String = dt.Rows(0).Item("dia_chi_dang_ky_kinh_doanh").ToString
            Dim dia_chi_danh_gia As String = dt.Rows(0).Item("dia_chi_danh_gia").ToString
            Dim nguoi_lien_he As String = dt.Rows(0).Item("nguoi_lien_he").ToString
            Dim so_dien_thoai As String = dt.Rows(0).Item("so_dien_thoai").ToString
            Dim ten_san_pham_vn As String = dt.Rows(0).Item("ten_san_pham_vn").ToString
            Dim hang_san_xuat_vn As String = dt.Rows(0).Item("hang_san_xuat_vn").ToString

            Dim quy_chuan_ky_thuat As String = dt.Rows(0).Item("quy_chuan_ky_thuat").ToString
            Dim so_thong_bao_nop_tien As String = dt.Rows(0).Item("so_thong_bao_nop_tien").ToString
            If so_thong_bao_nop_tien = "" Then so_thong_bao_nop_tien = "Chưa được cấp số"
            Dim ky_hieu As String = dt.Rows(0).Item("ky_hieu").ToString
            Dim hinh_thuc_nop_hs As String = dt.Rows(0).Item("hinh_thuc_nop_hs").ToString
            Dim phuong_thuc_chung_nhan As String = dt.Rows(0).Item("phuong_thuc_chung_nhan").ToString

            Dim so_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("so_dang_ky_ktcl_pt7").ToString
            Dim ngay_xac_nhan_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("ngay_xac_nhan_dang_ky_ktcl_pt7").ToString

            Dim so_ket_qua_do_kiem As String = dt.Rows(0).Item("so_ket_qua_do_kiem").ToString
            Dim ngay_cap_ket_qua_do As String = dt.Rows(0).Item("ngay_cap_ket_qua_do").ToString
            Dim ten_don_vi_do_kiem_vn As String = dt.Rows(0).Item("ten_don_vi_do_kiem_vn").ToString
            Dim loai_chung_chi As String = dt.Rows(0).Item("loai_chung_chi").ToString

            Dim nguoi_tham_dinh As String = dt.Rows(0).Item("nguoi_tham_dinh").ToString
            Dim nguoi_xu_ly As String = dt.Rows(0).Item("nguoi_xu_ly").ToString
            Dim ma_nhom_san_pham_ppp As String = dt.Rows(0).Item("ma_nhom_san_pham_ppp").ToString
            Dim nguon_goc_nhap_khau_sxtn As String = dt.Rows(0).Item("nguon_goc_nhap_khau_sxtn").ToString
            Dim so_gcn As String = dt.Rows(0).Item("so_gcn").ToString
            Dim stt As String = dt.Rows(0).Item("stt").ToString

            Dim ngaydx As String = $"ngày {Now.Day:00} tháng {Now.Month:00} năm {Now.Year}"
            Dim tbpFilePath As String = $"{TbpFolder}\HS-{ToSafeFileName(so_ho_so)}-PĐG-PT{phuong_thuc_chung_nhan}-KH-{ToSafeFileName(ky_hieu)}-{stt}.docx"

            sql = $"SELECT y_kien,DATE_FORMAT(created, '%d/%m/%Y') created,nguoi_y_kien,ghi_chu FROM tblykienxl WHERE so_ho_so='{sohoso}' AND idtn={id} ORDER BY id"
            dt = MyLoadDataTable(sql)

            '==================================Phiếu đánh giá==================================
            document = DocumentModel.Load($"{RootFolder}\temps\pdghs.docx")
            Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(1), Table)

            For i As Integer = 0 To dt.Rows.Count - 1
                Dim row As New TableRow(document)
                table.Rows.Add(row)
                AddOneCell(row, $"{CleanInvalidXmlChars(dt.Rows(i).Item(0).ToString)}",,,,,, 12.5)
                AddOneCell(row, $"{dt.Rows(i).Item(1)}",,,,,, 12.5)
                AddOneCell(row, $"{dt.Rows(i).Item(2)}",,,,,, 12.5)
                AddOneCell(row, $"{dt.Rows(i).Item(3)}",,,,,, 12.5)
            Next

            If IsDate(ngay_xac_nhan_dang_ky_ktcl_pt7) Then
                ngay_xac_nhan_dang_ky_ktcl_pt7 = $"{Convert.ToDateTime(ngay_xac_nhan_dang_ky_ktcl_pt7):dd/MM/yyyy}"
            End If

            document.Content.Replace("#nam", Now.Year.ToString)
            document.Content.Replace("#ngaydx", ngaydx)
            document.Content.Replace("#tendn", don_vi_de_nghi_cnhq_vn)
            document.Content.Replace("#diachidn", dia_chi_dang_ky_kinh_doanh)
            document.Content.Replace("#diachidg", dia_chi_danh_gia)
            document.Content.Replace("#ngaytn", $"{Convert.ToDateTime(ngay_tiep_nhan):dd/MM/yyyy}")
            document.Content.Replace("#ngaydg", ngaydg)
            document.Content.Replace("#sohoso", so_ho_so)
            document.Content.Replace("#kyhieu", ky_hieu)

            document.Content.Replace("Nộp trực tiếp", hinh_thuc_nop_hs)

            If phuong_thuc_chung_nhan = "1" Then
                document.Content.Replace("05 năm", "03 năm")
            End If
            If phuong_thuc_chung_nhan = "7" Then
                document.Content.Replace("05 năm", "Theo lô hàng")
            End If

            document.Content.Replace("#kqdk", frmTiepNhanEdit1.GhepChuoi(so_ket_qua_do_kiem, ngay_cap_ket_qua_do, ten_don_vi_do_kiem_vn))

            document.Content.Replace("#nguoi_lien_he", nguoi_lien_he)
            document.Content.Replace("#so_dien_thoai", so_dien_thoai)
            document.Content.Replace("#ten_san_pham_vn", ten_san_pham_vn)
            document.Content.Replace("#hang_san_xuat_vn", hang_san_xuat_vn)

            document.Content.Replace("#quy_chuan_ky_thuat", quy_chuan_ky_thuat)
            document.Content.Replace("#tbp", so_thong_bao_nop_tien)
            Dim thanhtien As Double = CInt(MyGetOneValue($"SELECT SUM(thanhtien) FROM `tblbaophi` WHERE sothongbaonoptien='{so_thong_bao_nop_tien}' AND Tick = 1",, True))
            document.Content.Replace("#sotien", $"{(thanhtien * 1.1):n0}")
            document.Content.Replace("#kqdl", so_dang_ky_ktcl_pt7)
            document.Content.Replace("#ngaydkcl", ngay_xac_nhan_dang_ky_ktcl_pt7)

            document.Content.Replace("#nguoixl", nguoi_xu_ly)
            document.Content.Replace("#nguoitd", nguoi_tham_dinh)
            document.Content.Replace("#so_gcn", so_gcn)
            document.Content.Replace("#ppp", ma_nhom_san_pham_ppp)
            document.Content.Replace("#nguongoc", nguon_goc_nhap_khau_sxtn)
            Dim noicap As String = so_gcn.Substring(0, 1).ToUpper
            Dim noicapvn As String
            Select Case noicap
                Case "A"
                    noicapvn = "Hà Nội"
                Case "B"
                    noicapvn = "Tp. Hồ Chí Minh"
                Case "C"
                    noicapvn = "Đà Nẵng"
                Case Else
                    noicapvn = "Chưa xác định"
            End Select
            document.Content.Replace("#mien", noicapvn)
            If FileExists(tbpFilePath) = True Then
                Try
                    Kill(tbpFilePath)
                Catch ex As Exception
                    MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
                End Try
            End If

            document.Save(tbpFilePath)


        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Sub frmPdg_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim dt As DataTable = MyLoadDataTable($"SELECT `Chọn`, so_ho_so 'Số hồ sơ',stt STT, ky_hieu 'Ký hiệu',id 'ID' FROM tblcnhq WHERE so_ho_so='{sohoso}' ORDER BY stt")
        GridControl1.DataSource = dt
        FormatGrid(GridView1, True, False)
        With GridView1
            .PopulateColumns()
            .Columns(1).OptionsColumn.AllowEdit = False
            .Columns(2).OptionsColumn.AllowEdit = False
            .Columns(3).OptionsColumn.AllowEdit = False
            .Columns(4).OptionsColumn.AllowEdit = False
            .BestFitColumns()
        End With
    End Sub
End Class