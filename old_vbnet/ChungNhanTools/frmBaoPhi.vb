Imports DevExpress.XtraGrid.Views.Grid
Imports GemBox.Document
Imports GemBox.Document.Tables
Imports MySqlConnector

Public Class frmBaoPhi

    Public bank As String
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable

    Private Sub btExportTbp_Click(sender As Object, e As EventArgs) Handles btExportTbp1.Click
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")
        Dim TbpFolder As String = $"{RootFolder}\Thông báo phí"
        FolderBrowserDialog.SelectedPath = GetFromReg("tbpfolder")
        If FolderBrowserDialog.ShowDialog = DialogResult.OK Then
            TbpFolder = FolderBrowserDialog.SelectedPath
            SaveToReg("tbpfolder", FolderBrowserDialog.SelectedPath)
        End If
        sotiepnhan = cbSoHoSo.Text
        btExportTbp1.Enabled = False

        CreateFolder(TbpFolder)

        Dim sql As String = $"SELECT so_ho_so,ngay_tiep_nhan,email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,
        don_vi_de_nghi_cnhq_vn,ma_so_dn,dia_chi_dang_ky_kinh_doanh,so_thong_bao_nop_tien,so_tbg,
        group_concat(so_luong_sp_cua_lo_hang_pt7 separator ';') so_luong_sp_cua_lo_hang_pt7,
        group_concat(so_dang_ky_ktcl_pt7 separator '#*') so_dang_ky_ktcl_pt7,
        group_concat(so_gcn_iso_pt1 separator '#*') 'caciso',group_concat(quy_chuan_ky_thuat separator ',') 'cacqcvn',
        group_concat(so_gcn ORDER BY id separator ', ') 'cacsogcn',phuong_thuc_chung_nhan,COUNT(*) soluong,cap_gcn,
        MAX(ghi_chu_tbp) AS ghi_chu_tbp
        FROM tblcnhq WHERE so_ho_so = '{cbSoHoSo.Text}' and idpheduyet ='{idpheduyet}' GROUP BY so_ho_so"
        Dim dt As DataTable = MyLoadDataTable(sql)

        Dim so_ho_so As String = dt.Rows(0).Item("so_ho_so").ToString
        Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString

        Dim email_nhan_hoa_don As String = dt.Rows(0).Item("email_nhan_hoa_don").ToString
        Dim ten_don_vi_bao_phi As String = dt.Rows(0).Item("ten_don_vi_bao_phi").ToString
        Dim ma_so_dn_bao_phi As String = dt.Rows(0).Item("ma_so_dn_bao_phi").ToString
        Dim dia_chi_dkkd_don_vi As String = dt.Rows(0).Item("dia_chi_dkkd_don_vi_bao_phi").ToString
        Dim so_thong_bao_nop_tien As String = dt.Rows(0).Item("so_thong_bao_nop_tien").ToString
        Dim so_thong_bao_nop_tiens As String() = Split(so_thong_bao_nop_tien, "/")
        Dim so_tbg As String = dt.Rows(0).Item("so_tbg").ToString.Replace("BG-BG", "BG")

        If so_thong_bao_nop_tiens.Length < 2 Then
            MsgBox($"Số thông báo nộp tiền ({so_thong_bao_nop_tien}) không đúng cấu trúc!", vbInformation)
            Exit Sub
        End If

        If ten_don_vi_bao_phi = "" Then
            ten_don_vi_bao_phi = dt.Rows(0).Item("don_vi_de_nghi_cnhq_vn").ToString
            ma_so_dn_bao_phi = dt.Rows(0).Item("ma_so_dn").ToString
            dia_chi_dkkd_don_vi = dt.Rows(0).Item("dia_chi_dang_ky_kinh_doanh").ToString
        End If
        Dim phuong_thuc_chung_nhan As String = dt.Rows(0).Item("phuong_thuc_chung_nhan").ToString

        Dim so_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("so_dang_ky_ktcl_pt7").ToString

        Dim so_luong_sp_cua_lo_hang_pt7 As String = dt.Rows(0).Item("so_luong_sp_cua_lo_hang_pt7").ToString
        Dim so_luong_sp_cua_lo_hang_pt7s As String() = Split(so_luong_sp_cua_lo_hang_pt7, ";")
        Dim cacqcvn As String = dt.Rows(0).Item("cacqcvn").ToString.Replace("2G, 3G và 4G", "2G3G4G")
        Dim caciso As String = dt.Rows(0).Item("caciso").ToString
        'Debug.Print(cacqcvn)
        Dim soluong As Integer = CInt(dt.Rows(0).Item("soluong"))
        'Debug.Print(sql)
        Dim cacsogcn As String = dt.Rows(0).Item("cacsogcn").ToString
        'Debug.Print(cacsogcn)
        Dim pre_sobgs As String() = Split(so_ho_so, "/")
        Dim pre_sobg As String
        If pre_sobgs.Length = 3 Then
            pre_sobg = $"{pre_sobgs(0)}/{pre_sobgs(1)}/"
        Else
            MsgBox($"Số tiếp nhận ({so_thong_bao_nop_tien}) không đúng cấu trúc!", vbInformation)
            Exit Sub
        End If

        Select Case phongban.ToLower
            Case "chi nhánh miền nam"
                bank = "0300 1010 222 685 tại Ngân hàng TMCP Hàng Hải (MSB) - Chi nhánh Hà Nội"
                'bank = "67889898 tại Ngân hàng Thương mại Cổ phần Á châu - Chi nhánh HCM"
            Case "chi nhánh miền trung"
                bank = "0300 1010 222 685 tại Ngân hàng TMCP Hàng Hải (MSB) - Chi nhánh Hà Nội"
                'bank = "401704068886789 tại Ngân hàng Quốc tế (VIB) - Chi nhánh Đà Nẵng"
            Case Else
                bank = "0300 1010 222 685 tại Ngân hàng TMCP Hàng Hải (MSB) - Chi nhánh Hà Nội"
        End Select
        Dim cacsogcns As String() = Split(cacsogcn, ", ")
        Dim duoi As String = cacsogcns(0).Substring(0, 5)
        If cacsogcns.Length > 1 Then
            duoi += $"-{cacsogcns(cacsogcns.Length - 1).Substring(0, 5)}"
        End If
        Dim Ngay_Tbp As Date
        If IsDate(Me.NgayTbp.Text) Then
            Ngay_Tbp = Me.NgayTbp.DateTime.Date
        Else
            Ngay_Tbp = Now.Date
        End If
        Dim ngaytbp As String = $"ngày {Ngay_Tbp.Day:00} tháng {Ngay_Tbp.Month:00} năm {Ngay_Tbp.Year}"
        Dim tbpFilePath As String = $"{TbpFolder}\TBP-{so_thong_bao_nop_tiens(1)}-{so_thong_bao_nop_tiens(0)} HS-{pre_sobgs(1)}-{pre_sobgs(0)}-{pre_sobgs(2)} {duoi}.docx"
        document = DocumentModel.Load($"{RootFolder}\temps\tbp.docx")
        Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(2), Table)

        Dim sql1 As String = $"SELECT * FROM tblbaophi WHERE sohoso='{cbSoHoSo.Text}' AND sothongbaonoptien='{cbSoTbp.Text}' AND Tick=True ORDER BY id"
        Dim dt1 As DataTable = MyLoadDataTable(sql1)
        Dim tong1 As Double
        For j As Integer = 0 To dt1.Rows.Count - 1
            Dim thanhtien As String = $"{dt1.Rows(j).Item("thanhtien")}"
            Dim dongia As String = $"{dt1.Rows(j).Item("dongia")}"
            If IsNumeric(dongia) Then
                dongia = $"{Convert.ToDouble(dongia):n0}"
            End If
            If IsNumeric(thanhtien) Then
                tong1 += Convert.ToDouble(thanhtien)
                thanhtien = $"{Convert.ToDouble(thanhtien):n0}"
            End If
            Dim row As New TableRow(document)
            table.Rows.Add(row)
            AddOneCell(row, $"{dt1.Rows(j).Item(2)}",,,, HorizontalAlignment.Center)
            AddOneCell(row, $"{dt1.Rows(j).Item(3)}")
            If dongia <> "" Then
                AddOneCell(row, $"{dongia}/{dt1.Rows(j).Item(5)}")
                AddOneCell(row, $"{dt1.Rows(j).Item(6)}",,,, HorizontalAlignment.Center)
                AddOneCell(row, $"{thanhtien}",,,, HorizontalAlignment.Right)
            Else
                table.Rows(table.Rows.Count - 1).Cells(1).ColumnSpan = 4
            End If
        Next

        Dim Arr1 As String() = {"Cộng", "Thuế GTGT (VAT 10%)", "Tổng cộng tiền thanh toán"}
        Dim Arr2 As String() = {$"{tong1:0,000}", $"{tong1 * 0.1:0,000}", $"{tong1 * 1.1:0,000}"}
        For j As Integer = 0 To 2
            Dim row As New TableRow(document)
            table.Rows.Add(row)
            AddOneCell(row, Arr1(j))
            table.Rows(table.Rows.Count - 1).Cells(0).ColumnSpan = 4
            AddOneCell(row, Arr2(j),,,, HorizontalAlignment.Right)
        Next

        Dim ngaybg As Date
        If IsDate(ngay_tiep_nhan) = True Then
            ngaybg = Convert.ToDateTime(ngay_tiep_nhan)
        End If
        If ngaybg >= New Date(2026, 7, 30) Then
            document.Content.Replace("65/QĐ-TTĐLCL ngày 17/04/2026", "192/QĐ-TTĐLCL ngày 30/07/2026")
        End If
        document.Content.Replace("#ngaytbp", ngaytbp)
        document.Content.Replace("#donvibaophi", ten_don_vi_bao_phi)
        document.Content.Replace("#diachi", dia_chi_dkkd_don_vi)
        document.Content.Replace("#sotbp", so_thong_bao_nop_tien)
        document.Content.Replace("#ngaybg", $"{ngaybg:dd/MM/yyyy}")
        document.Content.Replace("#so_thong_bao_nop_tien", so_tbg)
        document.Content.Replace("#mien", tinh)
        document.Content.Replace("#bank", bank)
        document.Content.Replace("#mst", ma_so_dn_bao_phi)
        document.Content.Replace("#email", email_nhan_hoa_don)
        Dim ghi_chu_tbp As String = dt.Rows(0).Item("ghi_chu_tbp").ToString
        If ghi_chu_tbp <> "*en**en#" Then
            document.Content.Replace("#sotienbangchu.", modNumber2Text.TienBangChu((tong1 * 1.1).ToString) + $"đồng.{vbCrLf}{ghi_chu_tbp}")
        Else
            document.Content.Replace("#sotienbangchu", modNumber2Text.TienBangChu((tong1 * 1.1).ToString) + "đồng")
        End If


        Dim cap_gcn As String = dt.Rows(0).Item("cap_gcn").ToString
        Debug.Print(cap_gcn)
        If cap_gcn = "False" Then
            document.Content.Replace(" (Giấy CNHQ số #cacsogcn)", "")
        End If

        document.Content.Replace("#cacsogcn", cacsogcn)
        document.Content.Replace("#chucdanh", chucdanh)
        document.Content.Replace("#ldtt", ldtt)
        If ldtt.ToLower = "hồ đức lượng" Then
            For Each p As Paragraph In document.GetChildElements(True).OfType(Of Paragraph)().ToList()
                If p.Content.ToString().Contains("- Giám đốc (để b/c);") Then
                    If TypeOf p.Parent Is Section Then
                        CType(p.Parent, Section).Blocks.Remove(p)
                    ElseIf TypeOf p.Parent Is TableCell Then
                        CType(p.Parent, TableCell).Blocks.Remove(p)
                    End If
                End If
            Next
        End If
        '==============================================================================================================

        ApplyItalicBetweenMarkers() ' In nghiêng cho toàn bộ chữ trong cặp *en**en#

        '=============================================================================================================
        If FileExists(tbpFilePath) = True Then
            Try
                Kill(tbpFilePath)
            Catch ex As Exception
                MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
            End Try

        End If
        document.Save(tbpFilePath)
        'document.Save(tbpFilePath.Replace(".pdf", ".docx"))
        Me.Close()
        OpenFolder(TbpFolder)
    End Sub

    Private Sub frmTbp_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If phuongthuc = "3" Then
            ckcTqcLayMau.Enabled = True
        Else
            ckcTqcLayMau.Enabled = False
        End If
        BtLuuGhiChu.Enabled = quyenxl
        Dim dt1 As DataTable = MyLoadDataTable($"SELECT 
            a.sohoso AS `Số hồ sơ`,
            COALESCE(c.so_sp_cap_gcn, 0) AS `Số sản phẩm cấp GCN`,
            COALESCE(c.so_sp_khong_cap_gcn, 0) AS `Số sản phẩm không cấp GCN`,
            a.sothongbaonoptien AS `Số thông báo phí`,
            a.ngay_tbp AS `Ngày thông báo phí`
        FROM tblbaophi a
        LEFT JOIN (
            SELECT 
                b.so_ho_so,
                b.idpheduyet,
                COUNT(CASE WHEN b.cap_gcn = 1 THEN 1 END) AS so_sp_cap_gcn,
                COUNT(CASE WHEN b.cap_gcn <> 1 THEN 1 END) AS so_sp_khong_cap_gcn
            FROM tblcnhq b
            WHERE b.so_ho_so = '{sohoso}' AND b.idpheduyet = '{idpheduyet}'
            GROUP BY b.so_ho_so, b.idpheduyet
        ) c ON a.sohoso = c.so_ho_so AND a.idpheduyet = c.idpheduyet
        WHERE a.sohoso = '{sohoso}' 
          AND a.sothongbaonoptien IS NOT NULL 
          AND a.idpheduyet = '{idpheduyet}'
        GROUP BY a.sothongbaonoptien, a.sohoso, a.ngay_tbp, c.so_sp_cap_gcn, c.so_sp_khong_cap_gcn
        ORDER BY a.sothongbaonoptien;")
        Dim dt2 As DataTable
        If dt1.Rows.Count = 0 Then
            Dim sql2 As String = $"SELECT 
                b.so_ho_so AS `Số hồ sơ`,
                COUNT(CASE WHEN b.cap_gcn = 1 THEN 1 END) AS `Số sản phẩm cấp GCN`,
                COUNT(CASE WHEN b.cap_gcn <> 1 THEN 1 END) AS `Số sản phẩm không cấp GCN`,
                b.so_thong_bao_nop_tien AS `Số thông báo phí`,
                b.ngay_tbp AS `Ngày thông báo phí`
            FROM tblcnhq b
            WHERE b.so_ho_so = '{sohoso}' AND b.idpheduyet = '{idpheduyet}'
            GROUP BY b.so_ho_so, b.idpheduyet"

            dt2 = MyLoadDataTable(sql2)
        Else
            dt2 = dt1
        End If
        If dt2.Rows.Count > 0 Then
            GridControl2.DataSource = dt2
            bindControl(cbSoHoSo, dt2, "Số hồ sơ")
            bindControl(cbSoTbp, dt2, "Số thông báo phí")
            bindControl(NgayTbp, dt2, "Ngày thông báo phí")
        End If


        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")

        If chucdanh = "" Then
            frmCauHinh.ShowDialog()
        End If
        cbSoHoSo.Properties.Items.Add(sohoso)
        cbSoHoSo.Text = sohoso

    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Dim sql As String = $"SELECT id, sohoso 'Số hồ sơ', Tick, stt STT, loaiphi 'Loại phí', dongia 'Đơn giá', ghichu 'Ghi chú', 
        soluong 'Số lượng', thanhtien 'Thành tiền' FROM tblbaophi WHERE sohoso='{cbSoHoSo.Text}' AND sothongbaonoptien='{cbSoTbp.Text}' ORDER BY id"
        adapter1 = New MySqlDataAdapter(sql, conn)
        builder1 = New MySqlCommandBuilder(adapter1)
        'Dim nguoitdtt As String = MyGetOneValue($"SELECT nguoi_tham_dinh_2 FROM tblcnhq WHERE so_ho_so='{cbSoHoSo.Text}' AND so_thong_bao_nop_tien='{cbSoTbp.Text}'").ToString
        Dim ghi_chu_tbp As String = MyGetOneValue($"SELECT ghi_chu_tbp FROM tblcnhq WHERE so_ho_so='{cbSoHoSo.Text}' AND so_thong_bao_nop_tien='{cbSoTbp.Text}'").ToString
        'Debug.Print($"SELECT nguoi_tham_dinh_2 FROM tblcnhq WHERE so_ho_so='{cbSoHoSo.Text}' AND so_thong_bao_nop_tien='{cbSoTbp.Text}'")
        dt1 = New DataTable()
        adapter1.Fill(dt1)
        If dt1.Rows.Count > 0 Then
            GridControl1.DataSource = dt1
            If hoten.ToLower = "vũ trọng thinh" Then
                btTinhTbp.Enabled = True
                btUpdateSTT.Enabled = True
                BtLuuGhiChu.Enabled = True
                FormatGrid(GridView1, True, False)
            Else
                Select Case trang_thai_hs.ToLower
                    Case "đang xử lý", "chờ thẩm định", "đang thẩm định", "thẩm định chưa nhất trí"
                        If nguoixuly = hoten Then
                            btTinhTbp.Enabled = quyenxl
                            btUpdateSTT.Enabled = quyenxl
                            BtLuuGhiChu.Enabled = quyenxl
                            FormatGrid(GridView1, quyenxl, False)
                        End If
                    Case Else
                        FormatGrid(GridView1, False, False)
                        btTinhTbp.Enabled = False
                        btUpdateSTT.Enabled = False
                        BtLuuGhiChu.Enabled = False
                End Select
            End If

            FormatGrid(GridView2, False, False)
            With GridView1
                .Columns(0).Visible = False
                .Columns(1).Visible = False
                .Columns(2).Width = 40 : .Columns(2).OptionsColumn.FixedWidth = True : .Columns(2).OptionsColumn.AllowEdit = True
                .Columns(3).Width = 40 : .Columns(3).OptionsColumn.FixedWidth = True : .Columns(3).OptionsColumn.AllowEdit = False
                .Columns(4).OptionsColumn.AllowEdit = False
                .Columns(5).Width = 99 : .Columns(5).OptionsColumn.FixedWidth = True : .Columns(5).OptionsColumn.AllowEdit = False
                .Columns(6).OptionsColumn.AllowEdit = False
                .Columns(7).Width = 60 : .Columns(7).OptionsColumn.FixedWidth = True : .Columns(7).OptionsColumn.AllowEdit = True
                .Columns(8).Width = 99 : .Columns(8).OptionsColumn.FixedWidth = True : .Columns(8).OptionsColumn.AllowEdit = False
                .OptionsView.ShowFooter = True

            End With
            With GridView1.Columns("Đơn giá")
                .DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                .DisplayFormat.FormatString = "n0"
            End With
            With GridView1.Columns("Số lượng")
                .DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                .DisplayFormat.FormatString = "n0"
            End With
            With GridView1.Columns("Thành tiền")
                .DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
                .DisplayFormat.FormatString = "n0"
            End With
            txtGhiChu.Text = ghi_chu_tbp
            If cbSoTbp.Text = "" Then
                MsgBox("Hồ sơ này chưa được cấp số thông báo phí nào!", vbInformation)
                Me.Close()
            End If
        Else
            If GridView2.RowCount > 0 Then
                If GridView1.RowCount = 0 Then
                    btTinhTbp.PerformClick()
                End If
            Else
                MsgBox("Hồ sơ/Sản phầm này không cấp/chưa có số TBP", vbInformation)
            End If
        End If
    End Sub

    Private Sub GridView1_CustomDrawFooter(sender As Object, e As DevExpress.XtraGrid.Views.Base.RowObjectCustomDrawEventArgs) Handles GridView1.CustomDrawFooter
        ' Vẽ nền mặc định của Footer
        e.DefaultDraw()

        ' Tính tổng các dòng được Tick
        Dim truocVAT As Decimal = 0
        For i As Integer = 0 To GridView1.DataRowCount - 1
            Dim isTick As Boolean = Convert.ToBoolean(GridView1.GetRowCellValue(i, "Tick"))
            If isTick Then
                Dim val = GridView1.GetRowCellValue(i, "Thành tiền")
                If val IsNot Nothing AndAlso Not IsDBNull(val) Then
                    truocVAT += Convert.ToDecimal(val)
                End If
            End If
        Next

        Dim vat As Decimal = truocVAT * 0.1D
        Dim thanhTien As Decimal = truocVAT + vat

        Dim textHienThi As String = $"Tổng trước VAT = {truocVAT:n0}   |   VAT = {vat:n0}   |   Thành tiền = {thanhTien:n0}   "

        ' Vẽ chữ in đậm căn phải trên thanh Footer
        Using fontDam As New Font(e.Appearance.Font, FontStyle.Bold)
            Dim sf As New StringFormat() With {.Alignment = StringAlignment.Far, .LineAlignment = StringAlignment.Center}
            e.Graphics.DrawString(textHienThi, fontDam, Brushes.Black, e.Bounds, sf)
        End Using

        e.Handled = True
    End Sub

    Private Sub cbSoTbp_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbSoTbp.SelectedIndexChanged
        If cbSoTbp.Text <> "" Then
            TimerLoad.Enabled = True
        End If
    End Sub

    Private Sub btExportTbp2_Click(sender As Object, e As EventArgs)
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")
        Dim TbpFolder As String = $"{RootFolder}\Thông báo phí"
        FolderBrowserDialog.SelectedPath = GetFromReg("tbpfolder")
        If FolderBrowserDialog.ShowDialog = DialogResult.OK Then
            TbpFolder = FolderBrowserDialog.SelectedPath
            SaveToReg("tbpfolder", FolderBrowserDialog.SelectedPath)
        End If
        sotiepnhan = cbSoHoSo.Text
        btExportTbp1.Enabled = False
        '
        CreateFolder(TbpFolder)

        Dim sql As String = $"SELECT so_ho_so,ngay_tiep_nhan,email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,
        don_vi_de_nghi_cnhq_vn,ma_so_dn,dia_chi_dang_ky_kinh_doanh,so_thong_bao_nop_tien,group_concat(so_luong_sp_cua_lo_hang_pt7 separator ';') so_luong_sp_cua_lo_hang_pt7,
        group_concat(so_gcn_iso_pt1 separator '#*') 'caciso',group_concat(quy_chuan_ky_thuat separator ',') 'cacqcvn',
        group_concat(so_gcn separator ', ') 'cacsogcn',phuong_thuc_chung_nhan,COUNT(*) soluong 
        FROM tblcnhq WHERE so_ho_so = '{cbSoHoSo.Text}' GROUP BY so_ho_so"
        Dim dt As DataTable = MyLoadDataTable(sql)

        Dim so_ho_so As String = dt.Rows(0).Item("so_ho_so").ToString
        Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString

        Dim email_nhan_hoa_don As String = dt.Rows(0).Item("email_nhan_hoa_don").ToString
        Dim ten_don_vi_bao_phi As String = dt.Rows(0).Item("ten_don_vi_bao_phi").ToString
        Dim ma_so_dn_bao_phi As String = dt.Rows(0).Item("ma_so_dn_bao_phi").ToString
        Dim dia_chi_dkkd_don_vi As String = dt.Rows(0).Item("dia_chi_dkkd_don_vi_bao_phi").ToString
        Dim so_thong_bao_nop_tien As String = dt.Rows(0).Item("so_thong_bao_nop_tien").ToString
        Dim so_thong_bao_nop_tiens As String() = Split(so_thong_bao_nop_tien, "/")
        Dim so_tbg As String = dt.Rows(0).Item("so_tbg").ToString

        If ten_don_vi_bao_phi = "" Then
            ten_don_vi_bao_phi = dt.Rows(0).Item("don_vi_de_nghi_cnhq_vn").ToString
            ma_so_dn_bao_phi = dt.Rows(0).Item("ma_so_dn").ToString
            dia_chi_dkkd_don_vi = dt.Rows(0).Item("dia_chi_dang_ky_kinh_doanh").ToString
        End If
        Dim phuong_thuc_chung_nhan As String = dt.Rows(0).Item("phuong_thuc_chung_nhan").ToString
        Dim so_luong_sp_cua_lo_hang_pt7 As String = dt.Rows(0).Item("so_luong_sp_cua_lo_hang_pt7").ToString
        Dim so_luong_sp_cua_lo_hang_pt7s As String() = Split(so_luong_sp_cua_lo_hang_pt7, ";")
        Dim cacqcvn As String = dt.Rows(0).Item("cacqcvn").ToString.Replace("2G, 3G và 4G", "2G3G4G")
        Dim cacqcvns As String() = Split(cacqcvn, "#*")

        Dim caciso As String = dt.Rows(0).Item("caciso").ToString
        'Debug.Print(cacqcvn)
        Dim soluong As Integer = CInt(dt.Rows(0).Item("soluong"))
        'Debug.Print(sql)
        Dim cacsogcn As String = dt.Rows(0).Item("cacsogcn").ToString

        Dim pre_sobgs As String() = Split(so_ho_so, "/")
        Dim pre_sobg As String = ""
        If pre_sobgs.Length = 3 Then
            pre_sobg = $"{pre_sobgs(0)}/{pre_sobgs(1)}/"
        Else
            pre_sobg = "Sai định dạng số tiếp nhận"
        End If
        Select Case phongban.ToLower
            Case "chi nhánh miền nam"
                bank = "67889898 tại Ngân hàng Thương mại Cổ phần Á châu - Chi nhánh HCM"
            Case "chi nhánh miền trung"
                bank = "401704068886789 tại Ngân hàng Quốc tế (VIB) - Chi nhánh Đà Nẵng"
            Case Else
                bank = "0300 1010 222 685 tại Ngân hàng TMCP Hàng Hải (MSB) - Chi nhánh Hà Nội"
        End Select

        Dim ngaytbp As String = $"ngày {Me.NgayTbp.DateTime.Day:00} tháng {Me.NgayTbp.DateTime.Month:00} năm {Me.NgayTbp.DateTime:yyyy}"
        Dim tbpFilePath As String = $"{TbpFolder}\TBP-{so_thong_bao_nop_tiens(1)}-{so_thong_bao_nop_tiens(0)} HS-{pre_sobgs(1)}-{pre_sobgs(0)}.docx"
        document = DocumentModel.Load($"{RootFolder}\temps\tbp.docx")
        Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(2), Table)


        Dim sql1 As String = $"SELECT loaiphi,dongia,ghichu FROM tbltbp WHERE pt='{phuong_thuc_chung_nhan}' ORDER BY id"
        Dim dt1 As DataTable = MyLoadDataTable(sql1)
        MyUpdateData($"DELETE FROM tblbaophi WHERE sohoso='{cbSoHoSo.Text}' and sothongbaonoptien='{cbSoTbp.Text}'")
        Dim tong1 As Double = 0
        Dim stt As Integer = 0
        For j As Integer = 0 To dt1.Rows.Count - 1
            Dim loaiphi As String = dt1.Rows(j).Item("loaiphi").ToString
            Dim ghichu As String = dt1.Rows(j).Item("ghichu").ToString
            Dim sdongia As String = dt1.Rows(j).Item("dongia").ToString
            If sdongia = "" Then sdongia = "0"
            Dim dongia As Double = Convert.ToDouble(sdongia)
            Dim tong2 As Double = soluong * dongia

            If loaiphi = "Phí xem xét phương thức" Then
                If phuong_thuc_chung_nhan = "1" OrElse phuong_thuc_chung_nhan = "3" Then
                    Debug.Print(caciso)
                    Dim items = Split(caciso, "#*").Select(Function(x) x.Trim()).Distinct().ToList()
                    For l As Integer = 0 To items.Count - 1
                        Debug.Print(items(l))
                    Next
                    soluong = 0
                    If items(items.Count - 1).Length < 2 Then
                        soluong = CInt(items(items.Count - 1))
                        stt += 1
                    End If
                End If
            End If

            If cacqcvns.Length = 2 Then
                stt = 2
                If loaiphi = "Phí đánh giá sự phù hợp" Then
                    cacqcvn = cacqcvns(1)
                    Dim sqlqcvn As String = $"SET @list = CONVERT('{cacqcvn}' USING utf8mb4) COLLATE utf8mb4_unicode_ci;
            WITH RECURSIVE split_cte AS (
                SELECT 
                    TRIM(SUBSTRING_INDEX(@list, ',', 1)) AS qcvn,
                    CASE 
                        WHEN LOCATE(',', @list) > 0 THEN SUBSTRING(@list, LOCATE(',', @list) + 1)
                        ELSE '' 
                    END AS rest
                UNION ALL
                SELECT 
                    TRIM(SUBSTRING_INDEX(rest, ',', 1)),
                    CASE 
                        WHEN LOCATE(',', rest) > 0 THEN SUBSTRING(rest, LOCATE(',', rest) + 1)
                        ELSE '' 
                    END
                FROM split_cte
                WHERE rest <> ''
            ),
            qcvn_count AS (
                SELECT qcvn, COUNT(*) AS soluong
                FROM split_cte
                GROUP BY qcvn
            )
            SELECT 
                c.qcvn,
                c.soluong,
                t.dongia
            FROM qcvn_count c
            LEFT JOIN tblqcvn t ON t.qcvn = c.qcvn
            ORDER BY c.qcvn;"

                    Dim dtqcvn As DataTable = MyLoadDataTable(sqlqcvn)
                    Dim tong3 As Double
                    If dtqcvn.Rows.Count = 1 Then
                        Dim sdongia2 As String = dtqcvn.Rows(0).Item("dongia").ToString
                        If sdongia2 = "" Then sdongia2 = "0"
                        Dim dongia2 As Double = Convert.ToDouble(sdongia2)
                        Dim soluong2 As Double = Convert.ToDouble(dtqcvn.Rows(0).Item("soluong"))
                        tong3 = soluong2 * dongia2
                        Dim tenqcvn As String = dtqcvn.Rows(0).Item("qcvn").ToString.Replace("2G3G4G", "2G, 3G và 4G")
                        If tenqcvn = "QCVN 117:2023/BTTTT" Then
                            'tenqcvn = "QCVN 117:2023/BTTTT (2G, 3G và 4G)"
                        End If
                        Dim row As New TableRow(document)
                        table.Rows.Add(row)
                        AddOneCell(row, (stt).ToString,,,, HorizontalAlignment.Center)
                        AddOneCell(row, $"{loaiphi} {tenqcvn}")
                        AddOneCell(row, $"{dongia2:0,000}/Quy chuẩn áp dụng")
                        AddOneCell(row, soluong2.ToString,,,, HorizontalAlignment.Center)
                        AddOneCell(row, $"{tong3:0,000}",,,, HorizontalAlignment.Right)
                        tong1 += tong3
                        'MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) VALUES({stt},'{loaiphi}',{dongia2},'Quy chuẩn áp dụng',{soluong2},{tong3},'{cbTn.Text}')")
                    ElseIf dtqcvn.Rows.Count > 1 Then
                        Dim row As New TableRow(document)
                        table.Rows.Add(row)
                        AddOneCell(row, (stt).ToString,,,, HorizontalAlignment.Center)
                        AddOneCell(row, loaiphi)
                        table.Rows(table.Rows.Count - 1).Cells(1).ColumnSpan = 4
                        'MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) VALUES({stt},'{loaiphi}',0,'',0,0,'{cbTn.Text}')")
                        For q As Integer = 0 To dtqcvn.Rows.Count - 1
                            Dim row2 As New TableRow(document)
                            table.Rows.Add(row2)
                            Dim sdongia2 As String = dtqcvn.Rows(q).Item("dongia").ToString
                            If sdongia2 = "" Then sdongia2 = "0"
                            Dim dongia2 As Double = Convert.ToDouble(sdongia2)
                            Dim soluong2 As Double = Convert.ToDouble(dtqcvn.Rows(q).Item("soluong"))
                            tong3 = soluong2 * dongia2
                            Dim tenqcvn As String = dtqcvn.Rows(q).Item("qcvn").ToString.Replace("2G3G4G", "2G, 3G và 4G")
                            If tenqcvn = "QCVN 117:2023/BTTTT" Then
                                'tenqcvn = "QCVN 117:2023/BTTTT (2G, 3G và 4G)"
                            End If
                            AddOneCell(row2, $"{stt}.{q + 1}",,,, HorizontalAlignment.Center)
                            AddOneCell(row2, tenqcvn)
                            AddOneCell(row2, $"{dongia2:0,000}/Quy chuẩn áp dụng")
                            AddOneCell(row2, soluong2.ToString,,,, HorizontalAlignment.Center)
                            AddOneCell(row2, $"{tong3:0,000}",,,, HorizontalAlignment.Right)
                            tong1 += tong3
                            'MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) VALUES({stt}.{q + 1},'{dtqcvn.Rows(q).Item("qcvn")}',{dongia2},'Quy chuẩn áp dụng',{soluong2},{tong3},'{cbTn.Text}')")
                        Next
                    End If
                End If
            End If

            If loaiphi = "Phí cấp giấy" Then
                soluong = 1
                stt += 1
            End If
            tong2 = soluong * dongia
            If loaiphi = "Phí cấp giấy" Or (loaiphi = "Phí xem xét phương thức" AndAlso stt > 0) Then
                Dim row As New TableRow(document)
                table.Rows.Add(row)
                AddOneCell(row, (stt).ToString,,,, HorizontalAlignment.Center)
                AddOneCell(row, loaiphi)
                AddOneCell(row, $"{dongia:0,000}/{ghichu}")
                AddOneCell(row, soluong.ToString,,,, HorizontalAlignment.Center)
                AddOneCell(row, $"{tong2:0,000}",,,, HorizontalAlignment.Right)
                tong1 += tong2
                MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) 
                VALUES({stt - 1},'{loaiphi}',{dongia},'{ghichu}',{soluong},{tong2},'{cbSoHoSo.Text}')")
            End If
        Next

        Dim Arr1 As String() = {"Cộng", "Thuế GTGT (VAT 10%)", "Tổng cộng tiền thanh toán"}
        Dim Arr2 As String() = {$"{tong1:0,000}", $"{tong1 * 0.1:0,000}", $"{tong1 * 1.1:0,000}"}
        For j As Integer = 0 To 2
            Dim row As New TableRow(document)
            table.Rows.Add(row)
            AddOneCell(row, Arr1(j))
            table.Rows(table.Rows.Count - 1).Cells(0).ColumnSpan = 4
            AddOneCell(row, Arr2(j),,,, HorizontalAlignment.Right)
        Next

        Dim ngaybg As Date
        If IsDate(ngay_tiep_nhan) = True Then
            ngaybg = Convert.ToDateTime(ngay_tiep_nhan)
        End If
        document.Content.Replace("#ngaytbp", ngaytbp)
        document.Content.Replace("#donvibaophi", ten_don_vi_bao_phi)
        document.Content.Replace("#diachi", dia_chi_dkkd_don_vi)
        document.Content.Replace("#sotbp", so_thong_bao_nop_tien)
        document.Content.Replace("#ngaybg", $"{ngaybg:dd/MM/yyyy}")
        document.Content.Replace("#so_thong_bao_nop_tien", so_tbg)
        document.Content.Replace("#mien", tinh)
        document.Content.Replace("#bank", bank)
        document.Content.Replace("#mst", ma_so_dn_bao_phi)
        document.Content.Replace("#email", email_nhan_hoa_don)
        document.Content.Replace("#sotienbangchu", modNumber2Text.TienBangChu((tong1 * 1.1).ToString) + "đồng")
        document.Content.Replace("#cacsogcn", cacsogcn)
        document.Content.Replace("#chucdanh", chucdanh)
        document.Content.Replace("#ldtt", ldtt)

        '==============================================================================================================

        ApplyItalicBetweenMarkers() ' In nghiêng cho toàn bộ chữ trong cặp *en**en#

        '=============================================================================================================
        If FileExists(tbpFilePath) = True Then
            Try
                Kill(tbpFilePath)
            Catch ex As Exception
                MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
            End Try

        End If
        document.Save(tbpFilePath)
        'document.Save(tbpFilePath.Replace(".pdf", ".docx"))
        Me.Close()
        OpenFolder(TbpFolder)
        Try

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub

    Private Sub GridView1_CellValueChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs) Handles GridView1.CellValueChanged
        Dim view As GridView = CType(sender, GridView)
        If e.Column.FieldName = "Số lượng" Then
            Dim cellValueSL As String = $"{ view.GetRowCellValue(e.RowHandle, "Đơn giá")}"
            If cellValueSL.Trim <> "" Then
                Dim cellValue As String = $"{ view.GetRowCellValue(e.RowHandle, "Đơn giá")}"
                If cellValue.Trim <> "" Then
                    Dim dongia As Double = Convert.ToDouble(cellValue)
                    Dim soluong As Double = Convert.ToDouble(view.GetRowCellValue(e.RowHandle, "Số lượng"))
                    view.SetRowCellValue(e.RowHandle, "Thành tiền", soluong * dongia)
                Else
                    view.SetRowCellValue(e.RowHandle, "Số lượng", DBNull.Value)
                End If
            End If
        End If
    End Sub

    Private Sub GridView1_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles GridView1.RowCellStyle
        If e.RowHandle < 0 Then Exit Sub
        Dim view As GridView = CType(sender, GridView)
        Dim cellValue As Object = view.GetRowCellValue(e.RowHandle, e.Column)
        If cellValue Is DBNull.Value OrElse cellValue Is Nothing OrElse cellValue.ToString.Trim = "" Then
            'e.Column.OptionsColumn.AllowEdit = False
        End If
        If e.Column.OptionsColumn.AllowEdit = True Then
            'e.Appearance.BackColor = System.Drawing.Color.GreenYellow
        End If
    End Sub

    Private Sub Luu()
        Try
            GridView1.PostEditor()
            GridView1.UpdateCurrentRow()

            If dt1.GetChanges() IsNot Nothing Then
                adapter1.Update(dt1)
                dt1.AcceptChanges()
                dt1.Clear()
                adapter1.Fill(dt1)
            End If

        Catch ex As Exception
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try
    End Sub

    Private Sub btTinhTbp_Click(sender As Object, e As EventArgs) Handles btTinhTbp.Click
        sotiepnhan = cbSoHoSo.Text
        btTinhTbp.Enabled = False
        Cursor = Cursors.WaitCursor
        TinhPhi(cbSoHoSo.Text, cbSoTbp.Text, $"{NgayTbp.DateTime.Date:yyyy-MM-dd}", idpheduyet, ckcTqcLayMau.Checked)
        TimerLoad.Enabled = True
        btTinhTbp.Enabled = True
        Cursor = Cursors.Arrow
    End Sub

    Private Sub btUpdateSTT_Click(sender As Object, e As EventArgs) Handles btUpdateSTT.Click
        With GridView1

            Dim STT As Integer = 0
            Dim STT2 As Integer = 0
            For i As Integer = 0 To .RowCount - 1
                Dim cellTick As Boolean = Convert.ToBoolean(.GetRowCellValue(i, "Tick"))
                If cellTick = True Then
                    Dim loaiphi As String = .GetRowCellValue(i, "Loại phí").ToString
                    Dim dongia As String = .GetRowCellValue(i, "Đơn giá").ToString
                    Debug.Print(loaiphi.Substring(0, 4))
                    If loaiphi.Substring(0, 4) <> "QCVN" Then
                        STT += 1
                        .SetRowCellValue(i, "STT", STT)
                    Else
                        STT2 += 1
                        .SetRowCellValue(i, "STT", $"{STT}.{STT2}")
                    End If
                Else
                    .SetRowCellValue(i, "STT", DBNull.Value)
                    .SetRowCellValue(i, "Thành tiền", "0")
                End If
            Next
            Luu()
        End With
    End Sub

    Private Sub cbSoTbp_TextChanged(sender As Object, e As EventArgs) Handles cbSoTbp.TextChanged
        If cbSoTbp.Text <> "" Then
            GC1.Enabled = True
        Else
            GC1.Enabled = False
        End If
    End Sub

    Private Sub GridControl2_Click(sender As Object, e As EventArgs) Handles GridControl2.Click
        TimerLoad.Start()
    End Sub

    Private Sub BtLuuGhiChu_Click(sender As Object, e As EventArgs) Handles BtLuuGhiChu.Click
        MyUpdateData($"UPDATE tblcnhq SET ghi_chu_tbp='{X2NhayDon(txtGhiChu.Text)}' WHERE so_ho_so='{cbSoHoSo.Text}' AND so_thong_bao_nop_tien='{cbSoTbp.Text}'").ToString()

    End Sub

    Private Sub BtThemPhi_Click(sender As Object, e As EventArgs) Handles BtThemPhi.Click
        Dim frm = New frmBaoPhi_Add
        frm.ShowDialog()
        TimerLoad.Enabled = NeedReload
    End Sub
End Class