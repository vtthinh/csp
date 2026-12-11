Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Views.Base
Imports DevExpress.XtraGrid.Views.Grid
Imports GemBox.Document
Imports GemBox.Document.Tables
Imports MySqlConnector

Public Class frmLaymau
    Dim dt1 As DataTable
    Private ChuaLuu As Boolean = False
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt2 As DataTable

    Private Sub BtExportBBLV_Click(sender As Object, e As EventArgs) Handles BtExportBBLV.Click
        If ChuaLuu = True Then
            BtLuu_Click(Nothing, Nothing)
        End If
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")
        Dim TbpFolder As String = $"{RootFolder}\DANH GIA - LAY MAU"

        CreateFolder(TbpFolder)

        Dim sql As String = $"SELECT * FROM {BangCnhq} WHERE so_ho_so = '{sohoso}'"
        Dim dt As DataTable = MyLoadDataTable(sql)

        Dim so_ho_so As String = dt.Rows(0).Item("so_ho_so").ToString
        Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString
        Dim ngaydg As String = dt.Rows(0).Item("ngaydg").ToString
        If ngaydg = "" Then ngaydg = Now.ToShortDateString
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

        Dim nguoi_dai_dien As String = dt.Rows(0).Item("dai_dien_lay_mau").ToString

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
        Dim dgtdn As String = ""

        sql = $"SELECT STT,ten_san_pham_vn,ky_hieu,serial_mau_san_pham_do_kiem,nguon_goc_nhap_khau_sxtn,quy_chuan_ky_thuat,
        so_gcn_iso_pt1,ngay_cap_iso_pt1,ngay_het_han_iso_pt1,so_dang_ky_ktcl_pt7,so_to_khai_hai_quan_pt7,ngay_to_khai_hai_quan_pt7,
        ngay_xac_nhan_dang_ky_ktcl_pt7,so_luong_sp_cua_lo_hang_pt7,loai_chung_chi
        FROM tblcnhq WHERE so_ho_so='{so_ho_so}' ORDER BY id"
        dt = MyLoadDataTable(sql)

        '==================================Biên bản làm việc==================================
        document = DocumentModel.Load($"{RootFolder}\temps\bblv{phuong_thuc_chung_nhan}.docx")
        Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(0), Table)

        For i As Integer = 0 To dt.Rows.Count - 1
            Dim STT As String = dt.Rows(i).Item("STT").ToString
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
            Dim lohang As String = dt2.Rows(i).Item("lohang").ToString
            Dim somau As String = dt2.Rows(i).Item("somau").ToString
            If dt.Rows.Count = 1 Then
                noidung = $"Lô hàng gồm {dt.Rows(i).Item("so_luong_sp_cua_lo_hang_pt7")} chiếc ký hiệu {dt.Rows(i).Item(2)}, xuất xứ ..."
                dgtdn = $"Đoàn đánh giá đã lấy ngẫu nhiên {somau}/{lohang} sản phẩm thuộc lô hàng sản phẩm để đánh giá tính đồng nhất (danh sách tại Phụ lục kèm theo). Theo đó, các sản phẩm đồng nhất về ký hiệu, quy cách đóng gói, dán nhãn."
            Else
                If i < dt.Rows.Count - 1 Then
                    dgtdn += $"Lô hàng {i + 1}: Đoàn đánh giá đã lấy ngẫu nhiên {somau}/{lohang} sản phẩm thuộc lô hàng sản phẩm; "
                Else
                    dgtdn += $"Lô hàng {i + 1}: Đoàn đánh giá đã lấy ngẫu nhiên {somau}/{lohang} sản phẩm thuộc lô hàng sản phẩm để đánh giá tính đồng nhất (danh sách tại Phụ lục kèm theo). Theo đó, các sản phẩm đồng nhất về ký hiệu, quy cách đóng gói, dán nhãn."
                End If

                noidung += $"{vbCrLf}+ Lô hàng {i + 1}: gồm {dt.Rows(i).Item("so_luong_sp_cua_lo_hang_pt7")} chiếc ký hiệu {dt.Rows(i).Item(2)}, xuất xứ ..."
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

        Next
        If 1 = 1 Then
            Dim prelohang As String = ""
            dt = MyLoadDataTable($"SELECT id_lo_hang, stt, ky_hieu, serial, ghi_chu FROM `tbllaymau2` WHERE so_ho_so='{sohoso}'")
            For i As Integer = 0 To dt.Rows.Count - 1
                Dim curlohang As String = $"{dt.Rows(i).Item(0)}"
                If curlohang.ToLower <> "lô hàng" Then
                    If prelohang <> curlohang Then
                        Dim row0 As New TableRow(document)
                        table.Rows.Add(row0)
                        AddOneCell(row0, curlohang,, 4,,, True)
                        prelohang = curlohang
                    End If
                End If
                Dim row As New TableRow(document)
                table.Rows.Add(row)
                AddOneCell(row, $"{dt.Rows(i).Item(1)}",,,, HorizontalAlignment.Center)
                AddOneCell(row, $"{dt.Rows(i).Item(2)}")
                AddOneCell(row, $"{dt.Rows(i).Item(3)}")
                AddOneCell(row, $"{dt.Rows(i).Item(4)}")
            Next
        End If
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
        document.Content.Replace("#dgtdn", dgtdn)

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

    Private Sub frmLaymau_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim sql1 As String = $"SELECT id,id_lo_hang 'Lô hàng', stt 'STT',stt_ky_hieu 'STTKH', ky_hieu 'Ký hiệu', serial 'Số Serial', ghi_chu 'Ghi chú' FROM tbllaymau2 WHERE so_ho_so='{sohoso}' ORDER BY id_lo_hang, stt"
        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1)

        dt1 = New DataTable()
        adapter1.Fill(dt1)
        Dim sql As String = $"SELECT a.id, a.so_ho_so, a.ky_hieu,a.dai_dien_lay_mau, a.so_luong_sp_cua_lo_hang_pt7 AS lohang, a.stt,
        (SELECT b.somau FROM tbllaymau b WHERE b.lohang >= a.so_luong_sp_cua_lo_hang_pt7 ORDER BY b.lohang LIMIT 1) AS somau
        FROM tblcnhq a WHERE a.so_ho_so = '{sohoso}' ORDER BY a.id"
        dt2 = MyLoadDataTable(sql)
        bindControl(txtDaiDien, dt2, "dai_dien_lay_mau")
        If dt1.Rows.Count = 0 Then
            Dim values As New List(Of String)
            For i As Integer = 0 To dt2.Rows.Count - 1
                Dim somau As Integer = CInt(dt2.Rows(i).Item("somau").ToString)
                Dim kyhieu As String = dt2.Rows(i).Item("ky_hieu").ToString
                Dim stt As String = dt2.Rows(i).Item("stt").ToString
                For j As Integer = 1 To somau
                    If dt2.Rows.Count = 1 Then
                        values.Add($"('{sohoso}','Lô hàng','{j}','{kyhieu}',NULL,NULL,{stt})")
                    Else
                        values.Add($"('{sohoso}','Lô hàng {i + 1}','{j}','{kyhieu}',NULL,NULL,{stt})")
                    End If

                Next
            Next

            If values.Count > 0 Then
                Dim sql2 As String =
                "INSERT INTO tbllaymau2(so_ho_so, id_lo_hang, stt, ky_hieu, serial, ghi_chu, stt_ky_hieu) VALUES " &
                String.Join(",", values)

                MyUpdateData(sql2)
            End If

            adapter1 = New MySqlDataAdapter(sql1, conn)
            builder1 = New MySqlCommandBuilder(adapter1)

            dt1 = New DataTable()
            adapter1.Fill(dt1)
        End If

        GridControl1.DataSource = dt1

        GridControl2.DataSource = dt2
        FormatGrid(GridView1, True)
        With GridView1
            .OptionsNavigation.EnterMoveNextColumn = False
            .Columns(0).Visible = False
            .Columns(1).OptionsColumn.AllowEdit = False : .Columns(1).OptionsColumn.FixedWidth = True : .Columns(1).Width = 80
            .Columns(2).OptionsColumn.AllowEdit = False : .Columns(2).OptionsColumn.FixedWidth = True : .Columns(2).Width = 60
            .Columns(3).OptionsColumn.AllowEdit = False : .Columns(3).OptionsColumn.FixedWidth = True : .Columns(3).Width = 60
            .Columns(4).OptionsColumn.AllowEdit = False : .Columns(4).OptionsColumn.FixedWidth = True : .Columns(4).Width = 300
        End With
        FormatGrid(GridView2, False, False)
        With GridView2
            .OptionsNavigation.EnterMoveNextColumn = False
            .Columns(0).OptionsColumn.AllowEdit = False : .Columns(0).OptionsColumn.FixedWidth = True : .Columns(0).Width = 120
            .Columns(1).OptionsColumn.AllowEdit = False : .Columns(1).OptionsColumn.FixedWidth = True : .Columns(1).Width = 300
        End With

    End Sub
    Private Sub GridView1_CustomRowCellEditForEditing(sender As Object, e As CustomRowCellEditEventArgs) Handles GridView1.CustomRowCellEditForEditing
        ' Kiểm tra cột
        If e.Column.FieldName = "Ghi chú" Then
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo({"", "Sản phẩm được niêm phong"})
            e.RepositoryItem = repoCombo
        End If

    End Sub
    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub

    Private Sub GridView1_EditorKeyDown(sender As Object, e As KeyEventArgs) Handles GridView1.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.Handled = True
            Dim row = GridView1.FocusedRowHandle
            Dim col = GridView1.FocusedColumn
            GridView1.PostEditor()
            GridView1.UpdateCurrentRow()
            If row < GridView1.RowCount - 1 Then
                GridView1.FocusedRowHandle = row + 1
                GridView1.FocusedColumn = col
                GridView1.ShowEditor()
            End If
        End If
    End Sub

    Private Sub BtLuu_Click(sender As Object, e As EventArgs) Handles BtLuu.Click
        MyUpdateData($"Update tblcnhq Set dai_dien_lay_mau='{txtDaiDien.Text.Replace("'", "")}' WHERE so_ho_so='{sohoso}';
        Update tblcnhq a JOIN tbllaymau2 b ON a.stt=b.stt_ky_hieu AND a.ky_hieu=b.ky_hieu AND a.so_ho_so=b.so_ho_so Set a.serial_mau_san_pham_do_kiem = b.serial 
        WHERE a.so_ho_so='{sohoso}' AND b.ghi_chu='Sản phẩm được niêm phong'")
        Try
            GridView1.PostEditor()
            GridView1.UpdateCurrentRow()

            If dt1.GetChanges() IsNot Nothing Then
                adapter1.Update(dt1)
                dt1.AcceptChanges()
                dt1.Clear()
                adapter1.Fill(dt1)
                BtLuu.Enabled = False
                ChuaLuu = False
            End If

        Catch ex As Exception
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try

    End Sub

    Private Sub GridView1_CellValueChanged(sender As Object, e As CellValueChangedEventArgs) Handles GridView1.CellValueChanged
        ChuaLuu = True
        BtLuu.Enabled = True
    End Sub

    Private Sub frmLaymau_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        If ChuaLuu = True Then
            e.Cancel = True
            BtLuu_Click(Nothing, Nothing)
        End If
    End Sub

    Private Sub BtReset_Click(sender As Object, e As EventArgs) Handles BtReset.Click
        If MyUpdateData($"DELETE FROM tbllaymau2 WHERE so_ho_so='{sohoso}'") = True Then
            frmLaymau_Load(Nothing, Nothing)
        End If
    End Sub
End Class