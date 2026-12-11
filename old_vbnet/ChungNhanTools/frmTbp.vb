Imports GemBox.Document
Imports GemBox.Document.Tables
Imports MySqlConnector

Public Class frmTbp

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
        sotiepnhan = cbTn.Text
        btExportTbp1.Enabled = False

        CreateFolder(TbpFolder)

        Dim sql As String = $"SELECT so_ho_so,ngay_tiep_nhan,email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,
        don_vi_de_nghi_cnhq_vn,ma_so_dn,dia_chi_dang_ky_kinh_doanh,so_thong_bao_nop_tien,so_tbg,
        group_concat(so_luong_sp_cua_lo_hang_pt7 separator ';') so_luong_sp_cua_lo_hang_pt7,
        group_concat(so_dang_ky_ktcl_pt7 separator '#*') so_dang_ky_ktcl_pt7,
        group_concat(so_gcn_iso_pt1 separator '#*') 'caciso',group_concat(quy_chuan_ky_thuat separator ',') 'cacqcvn',group_concat(so_gcn separator ', ') 'cacsogcn',phuong_thuc_chung_nhan,COUNT(*) soluong FROM {BangCnhq} WHERE so_ho_so = '{cbTn.Text}' GROUP BY so_ho_so"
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
        Debug.Print(cacqcvn)
        Dim soluong As Integer = CInt(dt.Rows(0).Item("soluong"))
        'Debug.Print(sql)
        Dim cacsogcn As String = dt.Rows(0).Item("cacsogcn").ToString

        Dim pre_sobgs As String() = Split(so_ho_so, "/")
        Dim pre_sobg As String = ""
        If pre_sobgs.Length = 3 Then
            pre_sobg = $"{pre_sobgs(0)}/{pre_sobgs(1)}/"
        Else
            MsgBox($"Số tiếp nhận ({so_thong_bao_nop_tien}) không đúng cấu trúc!", vbInformation)
            Exit Sub
        End If

        Select Case phongban.ToLower
            Case "chi nhánh miền nam"
                mien = "Tp. Hồ Chí Minh"
                bank = "67889898 tại Ngân hàng Thương mại Cổ phần Á châu - Chi nhánh HCM"
            Case "chi nhánh miền trung"
                mien = "Đà Nẵng"
                bank = "401704068886789 tại Ngân hàng Quốc tế (VIB) - Chi nhánh Đà Nẵng"
            Case Else
                mien = "Hà Nội"
                bank = "0300 1010 222 685 tại Ngân hàng TMCP Hàng Hải (MSB) - Chi nhánh Hà Nội"
        End Select

        Dim ngaytbp As String = $"ngày {dateNgayTbp.DateTime.Day:00} tháng {dateNgayTbp.DateTime.Month:00} năm {dateNgayTbp.DateTime:yyyy}"
        Dim tbpFilePath As String = $"{TbpFolder}\TBP-{so_thong_bao_nop_tiens(1)}-{so_thong_bao_nop_tiens(0)} HS-{pre_sobgs(1)}-{pre_sobgs(0)}.docx"
        document = DocumentModel.Load($"{RootFolder}\temps\tbp.docx")
        Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(2), Table)

        Dim sql1 As String = $"SELECT * FROM tblthongbaophi WHERE sohoso='{cbTn.Text}' AND Tick=True ORDER BY id"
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
        document.Content.Replace("#ngaytbp", ngaytbp)
        document.Content.Replace("#donvibaophi", ten_don_vi_bao_phi)
        document.Content.Replace("#diachi", dia_chi_dkkd_don_vi)
        document.Content.Replace("#sotbp", so_thong_bao_nop_tien)
        document.Content.Replace("#ngaybg", $"{ngaybg:dd/MM/yyyy}")
        document.Content.Replace("#so_thong_bao_nop_tien", so_tbg)
        document.Content.Replace("#mien", mien)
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
    End Sub

    Private Sub frmTbp_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")

        If chucdanh = "" Then
            frmCauHinh.ShowDialog()
        End If
        cbTn.Text = sohoso
        'dateNgayTbp.EditValue = Date.ParseExact(stringngaycapgcn, "dd/MM/yyyy", Globalization.CultureInfo.InvariantCulture)
        'Dim WHERE As String = ""
        If level <> 0 Then
            'WHERE = $"WHERE nguoi_xu_ly = '{hoten}'"
        End If
        'MyDataTableToCombobox(cbTn, $"SELECT DISTINCT so_ho_so FROM {BangCnhq} {WHERE} ORDER BY so_ho_so DESC")

        If GcnThayThe = "" Then
            btExportTbp1.Enabled = True
            btExportTbp2.Enabled = False
        Else
            btExportTbp1.Enabled = False
            btExportTbp2.Enabled = True
        End If
    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Dim sql As String = $"SELECT id, sohoso 'Số hồ sơ', Tick, stt STT, loaiphi 'Loại phí', dongia 'Đơn giá', ghichu 'Ghi chú', soluong 'Số lượng', thanhtien 'Thành tiền' FROM tblthongbaophi WHERE sohoso='{cbTn.Text}' ORDER BY id"
        adapter1 = New MySqlDataAdapter(sql, conn)
        builder1 = New MySqlCommandBuilder(adapter1)

        dt1 = New DataTable()
        adapter1.Fill(dt1)
        GridControl1.DataSource = dt1
        With GridView1
            .Columns(0).Visible = False
            .Columns(1).Visible = False
            .Columns(2).Width = 40 : .Columns(2).OptionsColumn.FixedWidth = True
            .Columns(3).Width = 40 : .Columns(3).OptionsColumn.FixedWidth = True
            .Columns(5).Width = 99 : .Columns(5).OptionsColumn.FixedWidth = True
            .Columns(8).Width = 99 : .Columns(8).OptionsColumn.FixedWidth = True
            .Columns(7).Width = 60 : .Columns(7).OptionsColumn.FixedWidth = True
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
        FormatGrid(GridView1, True, False)
    End Sub

    Private Sub cbTn_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbTn.SelectedIndexChanged
        If cbTn.Text <> "" Then
            TimerLoad.Enabled = True
        End If
    End Sub

    Private Sub btExportTbp2_Click(sender As Object, e As EventArgs) Handles btExportTbp2.Click
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")
        Dim TbpFolder As String = $"{RootFolder}\Thông báo phí"
        FolderBrowserDialog.SelectedPath = GetFromReg("tbpfolder")
        If FolderBrowserDialog.ShowDialog = DialogResult.OK Then
            TbpFolder = FolderBrowserDialog.SelectedPath
            SaveToReg("tbpfolder", FolderBrowserDialog.SelectedPath)
        End If
        sotiepnhan = cbTn.Text
        btExportTbp1.Enabled = False
        '
        CreateFolder(TbpFolder)

        Dim sql As String = $"SELECT so_ho_so,ngay_tiep_nhan,email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,
        don_vi_de_nghi_cnhq_vn,ma_so_dn,dia_chi_dang_ky_kinh_doanh,so_thong_bao_nop_tien,group_concat(so_luong_sp_cua_lo_hang_pt7 separator ';') so_luong_sp_cua_lo_hang_pt7,
        group_concat(so_gcn_iso_pt1 separator '#*') 'caciso',group_concat(quy_chuan_ky_thuat separator ',') 'cacqcvn',group_concat(so_gcn separator ', ') 'cacsogcn',phuong_thuc_chung_nhan,COUNT(*) soluong FROM {BangCnhq} WHERE so_ho_so = '{cbTn.Text}' GROUP BY so_ho_so"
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
                mien = "Tp. Hồ Chí Minh"
                bank = "67889898 tại Ngân hàng Thương mại Cổ phần Á châu - Chi nhánh HCM"
            Case "chi nhánh miền trung"
                mien = "Đà Nẵng"
                bank = "401704068886789 tại Ngân hàng Quốc tế (VIB) - Chi nhánh Đà Nẵng"
            Case Else
                mien = "Hà Nội"
                bank = "0300 1010 222 685 tại Ngân hàng TMCP Hàng Hải (MSB) - Chi nhánh Hà Nội"
        End Select

        Dim ngaytbp As String = $"ngày {dateNgayTbp.DateTime.Day:00} tháng {dateNgayTbp.DateTime.Month:00} năm {dateNgayTbp.DateTime:yyyy}"
        Dim tbpFilePath As String = $"{TbpFolder}\TBP-{so_thong_bao_nop_tiens(1)}-{so_thong_bao_nop_tiens(0)} HS-{pre_sobgs(1)}-{pre_sobgs(0)}.docx"
        document = DocumentModel.Load($"{RootFolder}\temps\tbp.docx")
        Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(2), Table)


        Dim sql1 As String = $"SELECT loaiphi,dongia,ghichu FROM tbltbp WHERE pt='{phuong_thuc_chung_nhan}' ORDER BY id"
        Dim dt1 As DataTable = MyLoadDataTable(sql1)
        MyUpdateData($"DELETE FROM tblthongbaophi WHERE sohoso='{cbTn.Text}'")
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
                If phuong_thuc_chung_nhan = "1" Then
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
                        'MyUpdateData($"INSERT INTO tblthongbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) VALUES({stt},'{loaiphi}',{dongia2},'Quy chuẩn áp dụng',{soluong2},{tong3},'{cbTn.Text}')")
                    ElseIf dtqcvn.Rows.Count > 1 Then
                        Dim row As New TableRow(document)
                        table.Rows.Add(row)
                        AddOneCell(row, (stt).ToString,,,, HorizontalAlignment.Center)
                        AddOneCell(row, loaiphi)
                        table.Rows(table.Rows.Count - 1).Cells(1).ColumnSpan = 4
                        'MyUpdateData($"INSERT INTO tblthongbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) VALUES({stt},'{loaiphi}',0,'',0,0,'{cbTn.Text}')")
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
                            'MyUpdateData($"INSERT INTO tblthongbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) VALUES({stt}.{q + 1},'{dtqcvn.Rows(q).Item("qcvn")}',{dongia2},'Quy chuẩn áp dụng',{soluong2},{tong3},'{cbTn.Text}')")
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
                MyUpdateData($"INSERT INTO tblthongbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) 
                VALUES({stt - 1},'{loaiphi}',{dongia},'{ghichu}',{soluong},{tong2},'{cbTn.Text}')")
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
        document.Content.Replace("#mien", mien)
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
        Luu()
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
        sotiepnhan = cbTn.Text
        btTinhTbp.Enabled = False
        Cursor = Cursors.WaitCursor
        Dim sql As String = $"SELECT so_ho_so,ngay_tiep_nhan,email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,
        don_vi_de_nghi_cnhq_vn,ma_so_dn,dia_chi_dang_ky_kinh_doanh,so_thong_bao_nop_tien,
        group_concat(so_luong_sp_cua_lo_hang_pt7 separator ';') so_luong_sp_cua_lo_hang_pt7,
        group_concat(so_dang_ky_ktcl_pt7 separator '#*') so_dang_ky_ktcl_pt7,
        group_concat(so_gcn_iso_pt1 separator '#*') 'caciso',group_concat(quy_chuan_ky_thuat separator ',') 'cacqcvn',group_concat(so_gcn separator ', ') 'cacsogcn',phuong_thuc_chung_nhan,COUNT(*) soluong FROM {BangCnhq} WHERE so_ho_so = '{cbTn.Text}' GROUP BY so_ho_so"
        Dim dt As DataTable = MyLoadDataTable(sql)

        Dim so_ho_so As String = dt.Rows(0).Item("so_ho_so").ToString
        Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString

        Dim email_nhan_hoa_don As String = dt.Rows(0).Item("email_nhan_hoa_don").ToString
        Dim ten_don_vi_bao_phi As String = dt.Rows(0).Item("ten_don_vi_bao_phi").ToString
        Dim ma_so_dn_bao_phi As String = dt.Rows(0).Item("ma_so_dn_bao_phi").ToString
        Dim dia_chi_dkkd_don_vi As String = dt.Rows(0).Item("dia_chi_dkkd_don_vi_bao_phi").ToString
        Dim so_thong_bao_nop_tien As String = dt.Rows(0).Item("so_thong_bao_nop_tien").ToString
        Dim so_thong_bao_nop_tiens As String() = Split(so_thong_bao_nop_tien, "/")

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
        Debug.Print(cacqcvn)
        Dim soluong As Integer = CInt(dt.Rows(0).Item("soluong"))
        'Debug.Print(sql)
        Dim cacsogcn As String = dt.Rows(0).Item("cacsogcn").ToString

        Dim pre_sobgs As String() = Split(so_ho_so, "/")
        Dim pre_sobg As String = ""
        If pre_sobgs.Length = 3 Then
            pre_sobg = $"{pre_sobgs(0)}/{pre_sobgs(1)}/"
        Else
            MsgBox($"Số tiếp nhận ({so_thong_bao_nop_tien}) không đúng cấu trúc!", vbInformation)
            Exit Sub
        End If

        Dim sqlqcvn As String = $"SET @list = CONVERT('{cacqcvn}' USING utf8mb4) COLLATE utf8mb4_unicode_ci;
            WITH RECURSIVE split_cte AS (
                SELECT 
                    TRIM(SUBSTRING_INDEX(@list, ',', 1)) AS qcvn,
                    CASE  WHEN LOCATE(',', @list) > 0 THEN SUBSTRING(@list, LOCATE(',', @list) + 1)  ELSE ''  END AS rest
                UNION ALL
                SELECT  TRIM(SUBSTRING_INDEX(rest, ',', 1)),
                    CASE WHEN LOCATE(',', rest) > 0 THEN SUBSTRING(rest, LOCATE(',', rest) + 1) ELSE '' END
                FROM split_cte WHERE rest <> ''),
            qcvn_count AS (SELECT qcvn, COUNT(*) AS soluong FROM split_cte GROUP BY qcvn)
            SELECT  c.qcvn, c.soluong, t.dongia FROM qcvn_count c LEFT JOIN tblqcvn t ON t.qcvn = c.qcvn ORDER BY c.qcvn;"

        Dim dtqcvn As DataTable = MyLoadDataTable(sqlqcvn)

        Dim sql1 As String = $"SELECT loaiphi,dongia,ghichu FROM tbltbp WHERE pt='{phuong_thuc_chung_nhan}' ORDER BY id"
        Dim dt1 As DataTable = MyLoadDataTable(sql1)
        MyUpdateData($"DELETE FROM tblthongbaophi WHERE sohoso='{cbTn.Text}'")
        Dim tong1 As Double = 0
        For j As Integer = 0 To dt1.Rows.Count - 1
            Dim loaiphi As String = dt1.Rows(j).Item("loaiphi").ToString
            Dim ghichu As String = dt1.Rows(j).Item("ghichu").ToString
            Dim sdongia As String = dt1.Rows(j).Item("dongia").ToString
            If sdongia = "" Then sdongia = "0"
            Dim dongia As Double = Convert.ToDouble(sdongia)
            Dim tong2 As Double = soluong * dongia

            If loaiphi = "Phí xem xét phương thức" Then
                If phuong_thuc_chung_nhan = "1" Then
                    Dim items = Split(caciso, "#*").Select(Function(x) x.Trim()).Distinct().ToList()
                    soluong = items.Count
                    If items(items.Count - 1).Length < 2 Then
                        soluong = CInt(items(items.Count - 1))
                    End If
                ElseIf phuong_thuc_chung_nhan = "7" Then
                    Dim items = Split(so_dang_ky_ktcl_pt7, "#*").Select(Function(x) x.Trim()).Distinct().ToList()
                    soluong = items.Count
                Else
                    soluong = 1
                End If
            Else
                soluong = CInt(dt.Rows(0).Item("soluong"))
            End If

            tong2 = soluong * dongia
            If loaiphi = "Phí đánh giá sự phù hợp" Then
                Dim tong3 As Double
                If dtqcvn.Rows.Count = 1 Then
                    Dim tenqcvn As String = dtqcvn.Rows(0).Item("qcvn").ToString
                    Dim sdongia2 As String = dtqcvn.Rows(0).Item("dongia").ToString
                    If sdongia2 = "" Then sdongia2 = "0"
                    Dim dongia2 As Double = Convert.ToDouble(sdongia2)
                    Dim soluong2 As Double = Convert.ToDouble(dtqcvn.Rows(0).Item("soluong"))
                    tong3 = soluong2 * dongia2

                    tong1 += tong3
                    MyUpdateData($"INSERT INTO tblthongbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) 
                    VALUES({j + 1},'{loaiphi} {tenqcvn}',{dongia2},'Quy chuẩn áp dụng',{soluong2},{tong3},'{cbTn.Text}')")
                ElseIf dtqcvn.Rows.Count > 1 Then
                    MyUpdateData($"INSERT INTO tblthongbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) 
                        VALUES({j + 1},'{loaiphi}',null,null,null,null,'{cbTn.Text}')")
                    For q As Integer = 0 To dtqcvn.Rows.Count - 1
                        Dim sdongia2 As String = dtqcvn.Rows(q).Item("dongia").ToString
                        If sdongia2 = "" Then sdongia2 = "0"
                        Dim dongia2 As Double = Convert.ToDouble(sdongia2)
                        Dim soluong2 As Double = Convert.ToDouble(dtqcvn.Rows(q).Item("soluong"))
                        tong3 = soluong2 * dongia2
                        tong1 += tong3
                        MyUpdateData($"INSERT INTO tblthongbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) 
                        VALUES({j + 1}.{q + 1},'{dtqcvn.Rows(q).Item("qcvn").ToString.Replace("2G3G4G", "2G, 3G và 4G")}',{dongia2},'Quy chuẩn áp dụng',{soluong2},{tong3},'{cbTn.Text}')")
                    Next
                End If
            ElseIf loaiphi = "Phí đánh giá lô hàng" Then
                Dim tong3 As Double
                If so_luong_sp_cua_lo_hang_pt7s.Length >= 0 Then
                    Dim listQty As String = String.Join(",", so_luong_sp_cua_lo_hang_pt7s)
                    Dim sqlpt7 As String = $"SET @list_qty = '{listQty}';
                    WITH RECURSIVE qty AS (
                        SELECT 
                            CAST(TRIM(SUBSTRING_INDEX(@list_qty, ',', 1)) AS UNSIGNED) AS sl,
                            CASE WHEN LOCATE(',', @list_qty) > 0 THEN SUBSTRING(@list_qty, LOCATE(',', @list_qty) + 1) ELSE '' END AS rest
                        UNION ALL
                        SELECT 
                            CAST(TRIM(SUBSTRING_INDEX(rest, ',', 1)) AS UNSIGNED),
                            CASE WHEN LOCATE(',', rest) > 0 THEN SUBSTRING(rest, LOCATE(',', rest) + 1) ELSE '' END
                        FROM qty WHERE rest <> ''
                    )
                    SELECT t.lohang, t.dongia, COUNT(*) AS soluong
                    FROM qty q JOIN tblpt7 t
                        ON CAST(TRIM(SUBSTRING_INDEX(t.lohang, ' ', 1)) AS UNSIGNED) <= q.sl
                        AND (CASE 
                                WHEN t.lohang LIKE '%tới%' THEN CAST(TRIM(SUBSTRING_INDEX(t.lohang, 'tới', -1)) AS UNSIGNED)
                                WHEN t.lohang LIKE '%trở lên%' THEN 999999999 END) >= q.sl
                    GROUP BY t.lohang, t.dongia
                    ORDER BY MIN(q.sl);"
                    Debug.Print(sqlpt7)
                    Dim dtpt7 As DataTable = MyLoadDataTable(sqlpt7)
                    For l As Integer = 0 To dtpt7.Rows.Count - 1
                        If dtpt7.Rows.Count > 0 Then
                            Dim ghichu2 As String = $"Lô hàng kích cỡ từ {dtpt7.Rows(l).Item("lohang")} sản phẩm"
                            If dtpt7.Rows(l).Item("lohang").ToString = "500001 trở lên" Then
                                ghichu2 = $"Lô hàng kích cỡ từ 500001 sản phẩm trở lên"
                            End If
                            Dim dongia2 As Double = Convert.ToDouble(dtpt7.Rows(l).Item("dongia"))
                            Dim soluong2 As Double = Convert.ToDouble(dtpt7.Rows(l).Item("soluong"))
                            tong3 = soluong2 * dongia2
                            tong1 += tong3
                            MyUpdateData($"INSERT INTO tblthongbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) 
                            VALUES({j + 1},'{loaiphi}',{dongia2},'{ghichu2}',{soluong2},{tong3},'{cbTn.Text}')")
                        End If
                    Next
                End If

            Else
                Dim stt As Integer = j + 1
                If loaiphi = "Phí cấp giấy" Then
                    If IsNumeric(so_luong_sp_cua_lo_hang_pt7) = True Then
                        If Convert.ToDouble(so_luong_sp_cua_lo_hang_pt7) = 1 Then
                            stt = j
                        End If
                    End If
                End If
                tong1 += tong2
                MyUpdateData($"INSERT INTO tblthongbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso) 
                VALUES({stt},'{loaiphi}',{dongia},'{ghichu}',{soluong},{tong2},'{cbTn.Text}')")
            End If
        Next
        TimerLoad.Enabled = True
        btTinhTbp.Enabled = True
        Cursor = Cursors.Arrow
    End Sub
End Class