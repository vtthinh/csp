Imports System.Threading.Tasks
Imports GemBox.Spreadsheet
Imports MySqlConnector


Module dbMySql
    Public Const taobangsp As String = "DROP TABLE tbltensp;CREATE TABLE tbltensp AS SELECT DISTINCT ten_san_pham_vn,ten_san_pham_en,ma_nhom_san_pham_ppp FROM `tbltn` ORDER by ten_san_pham_vn;"
    Public Const Header55Fields As String = "so_ho_so, ngay_tiep_nhan, nguoi_tiep_nhan, don_vi_de_nghi_cnhq_vn, don_vi_de_nghi_cnhq_en, ma_so_dn, 
    dia_chi_dang_ky_kinh_doanh, email_nhan_hoa_don, ten_don_vi_bao_phi, ma_so_dn_bao_phi, dia_chi_dkkd_don_vi_bao_phi, nguoi_lien_he, so_dien_thoai, 
    nguoi_xu_ly, nguoi_tham_dinh, ten_san_pham_vn, ten_san_pham_en, ky_hieu, thong_tin_bo_sung, ma_hs, hang_san_xuat_vn, hang_san_xuat_en, 
    nha_may_san_xuat, dia_chi_noi_san_xuat, phuong_thuc_chung_nhan, so_gcn_iso_pt1, ngay_cap_iso_pt1, ngay_het_han_iso_pt1, to_chuc_cap_iso_pt1, 
    so_dang_ky_ktcl_pt7, ngay_xac_nhan_dang_ky_ktcl_pt7, so_to_khai_hai_quan_pt7, ngay_to_khai_hai_quan_pt7, so_luong_sp_cua_lo_hang_pt7, 
    ghi_chu_thong_tin_lo_hang_pt7, ma_nhom_san_pham_ppp, ma_nguon_goc_tl, nguon_goc_nhap_khau_sxtn, nguon_goc_sp_mau, so_ket_qua_do_kiem, 
    ngay_cap_ket_qua_do, ten_don_vi_do_kiem_vn, ten_don_vi_do_kiem_en, serial_mau_san_pham_do_kiem, so_gcn, so_thong_bao_nop_tien, ngay_cap_gcn, 
    ngay_het_han_gcn, quy_chuan_ky_thuat, ghi_chu_qcvn, so_serial_phoi_gcn, ngay_an_thong_tin, ghi_chu_ve_hieu_luc_gcn, gcnthaythe, loai_chung_chi"

    Public loi As String
    'Private Const host As String = "tqc.gov.vn" ' "103.138.88.18"
    'Private Const host As String = "103.138.88.26"
    'Private Const user As String = "tqc34486_rating"
    'Private Const password As String = "Ttdl@1234"
    'Private Const dbname As String = "tqc34486_rating"

    'Private Const host As String = "103.200.23.98"
    'Private Const user As String = "vtthinhc_tqc"
    'Private Const password As String = "VAsyE4@j@PUuEuk"
    'Private Const dbname As String = "vtthinhc_btsreport"
    'Private Const port As String = "3306"

    Private Const host2 As String = "116.105.225.201"
    Private Const user2 As String = "pkd_user"
    Private Const password2 As String = "zBb0JNp@la9QSw"
    Private Const dbname2 As String = "db_phongchungnhan"
    Private Const port2 As String = "3310"

    'Private ReadOnly conn As New MySqlConnection($"host={host};user={user};password={password};port={port};database={dbname};charset=utf8;SSLMode=None;ConvertZeroDateTime=True;Pooling=true; Min Pool Size=0; Max Pool Size=50; Connection Lifetime=60;")
    'Public ReadOnly conn As New MySqlConnection($"host={host2};user={user2};password={password2};port={port2};database={dbname2};charset=utf8;SSLMode=None;ConvertZeroDateTime=True;Allow User Variables=True;Pooling=true; Min Pool Size=0; Max Pool Size=50; Connection Lifetime=60;")
    Public conStringCnhq As String = $"host={host2};user={user2};password={password2};port={port2};database={dbname2};charset=utf8;SSLMode=None;ConvertZeroDateTime=True;Allow User Variables=True;Pooling=true; Min Pool Size=0; Max Pool Size=50; Connection Lifetime=60;UseAffectedRows=true;"
    Public ReadOnly conn As New MySqlConnection(conStringCnhq)
    Public ReadOnly con2 As New MySqlConnection(conStringCnhq)

    Public Function MyLoadDataSet(ByVal Query As String, ByVal TableName As String) As DataSet
        Try
            conn.Open()
            Dim Search As New MySqlDataAdapter(Query, conn)
            Dim ds As New DataSet
            Search.Fill(ds, TableName)
            conn.Close()
            Return ds
        Catch ex As Exception
            MsgBox(ex.Message)
            conn.Close()
            Return Nothing
        End Try
    End Function

    Public Sub savelog(ByVal action As String, Optional ByVal tenbang As String = "")
        Dim sql As String
        If tenbang = "" Then
            sql = $"INSERT INTO tbllog(emaillogin,action,biosserial,version) VALUES('{email}','{action}','{serial}',{Application.ProductVersion.Replace(",", ".")})"
        Else
            sql = $"INSERT INTO tbllog(emaillogin,action,bang,biosserial,version) VALUES('{email}','{action}','{tenbang}','{serial}',{Application.ProductVersion.Replace(",", ".")})"
        End If
        MyUpdateData(sql)
    End Sub

    Public Function MyUpdateFile(ByVal filePath As String, ByVal field As String) As Boolean
        Try
            Dim fileBytes As Byte() = IO.File.ReadAllBytes(filePath)
            Dim sql As String = $"UPDATE tblmau SET {field} = @file WHERE id = @id"

            Using localConn As New MySqlConnection(conStringCnhq)
                localConn.Open()
                Using cmd As New MySqlCommand(sql, localConn)
                    cmd.Parameters.Add("@file", MySqlDbType.MediumBlob).Value = fileBytes
                    cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = 1
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

    Public Function MyUploadUpdateFile(ByVal filePath As String, ByVal field As String) As Boolean
        Try
            Dim fileBytes As Byte() = IO.File.ReadAllBytes(filePath)
            Dim sql As String = $"UPDATE version_tn SET {field} = @file,version=@version WHERE id = @id AND version<@version"
            Using localConn As New MySqlConnection(conStringCnhq)
                localConn.Open()
                Using cmd As New MySqlCommand(sql, localConn)
                    cmd.Parameters.Add("@file", MySqlDbType.MediumBlob).Value = fileBytes
                    cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = 1
                    cmd.Parameters.Add("@version", MySqlDbType.Double).Value = Application.ProductVersion
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

    Public Function MyCheckDataExists(ByVal Query As String) As Boolean
        Dim dt As DataTable = MyLoadDataTable(Query)
        If IsNothing(dt) = False Then
            If dt.Rows.Count > 0 Then
                Return True
            Else
                Return False
            End If
        Else
            loi = "Kết nối đến cơ sở dữ liệu không thành công!"
            Return False
        End If
    End Function

    Public Function MyLoadDataTable(ByVal Query As String) As DataTable
        loi = ""
        Try
            Using conn As New MySqlConnection(conStringCnhq)
                Dim Search As New MySqlDataAdapter(Query, conn)
                Dim dt As New DataTable
                Search.Fill(dt)
                Return dt
            End Using
        Catch ex As Exception
            loi = ex.Message
            Select Case loi
                Case "Unable to connect to any of the specified MySQL hosts."
                    loi = "Không thể kết nối đến CSDL. Kiểm tra lại kết nối Internet!"
            End Select
            Return Nothing
        End Try
    End Function

    Public Async Function MyLoadDataTableAsync(Query As String) As Task(Of DataTable)
        Using conn As New MySqlConnection(conStringCnhq)
            Await conn.OpenAsync()
            Using cmd As New MySqlCommand(Query, conn)
                Using reader = Await cmd.ExecuteReaderAsync(CommandBehavior.CloseConnection)
                    Dim dt As New DataTable
                    dt.Load(reader)
                    Return dt
                End Using
            End Using
        End Using

    End Function

    Public Function MyUpdateDataReturnRowAffect(sql As String, Optional connectionString As String = "conStringCnhq") As Tuple(Of Boolean, Integer)
        If connectionString = "conStringCnhq" Then
            connectionString = conStringCnhq
        End If
        Using conn As New MySqlConnection(connectionString)
            Using cmd As New MySqlCommand(sql, conn)
                Try
                    conn.Open()
                    Dim rows As Integer = cmd.ExecuteNonQuery()
                    ' Trả về Tuple gồm (True/False, Số dòng)
                    Return Tuple.Create(True, rows)
                Catch ex As Exception
                    ' Thất bại trả về False và 0 dòng
                    MsgBox(ex.Message)
                    Return Tuple.Create(False, 0)
                End Try
            End Using
        End Using
    End Function

    Public Function MyUpdateData(ByVal strLenh As String, Optional ByVal ThongBao As Boolean = True) As Boolean
        'Debug.Print(strLenh)
        strLenh = strLenh.Replace("'NULL'", "NULL")
        Try
            Using conn As New MySqlConnection(conStringCnhq)
                conn.Open()
                Dim cmd As New MySqlCommand(strLenh, conn) 'With {.CommandTimeout = 300}
                cmd.ExecuteNonQuery()
                Return True
            End Using
        Catch ex As Exception
            If ThongBao = True Then
                MsgBox(ex.Message)
            End If
            Return False
        End Try
    End Function

    Public Sub MyDataTableToCombobox(ByVal ComboBoxEdit As DevExpress.XtraEditors.ComboBoxEdit, ByVal SQLQuery As String, Optional ByVal DropDownRows As Integer = 10)
        Dim dt As DataTable = MyLoadDataTable(SQLQuery)
        If dt IsNot Nothing Then
            ComboBoxEdit.Properties.Items.Clear()
            For i As Integer = 0 To dt.Rows.Count - 1
                Application.DoEvents()
                If IsDBNull(dt.Rows(i).Item(0)) = False Then
                    ComboBoxEdit.Properties.Items.Add(dt.Rows(i).Item(0))
                End If
            Next
            ComboBoxEdit.Properties.DropDownRows = DropDownRows
        End If
    End Sub

    Public Sub MyDataTableToCheckedCombobox(ByVal CheckedComboBoxEdit As DevExpress.XtraEditors.CheckedComboBoxEdit, ByVal SQLQuery As String, Optional ByVal cot As Integer = 0, Optional ByVal Checked As Boolean = False)
        Dim dt As DataTable
        Dim i As Integer
        dt = MyLoadDataTable(SQLQuery)
        CheckedComboBoxEdit.Properties.Items.Clear()
        If dt IsNot Nothing Then
            For i = 0 To dt.Rows.Count - 1
                Application.DoEvents()
                Dim kyhieu As String = $"{dt.Rows(i).Item(cot)}"
                If CheckedComboBoxEdit.Properties.Items.Contains(kyhieu) = False Then
                    CheckedComboBoxEdit.Properties.Items.Add(kyhieu)
                    If Checked = True Then
                        CheckedComboBoxEdit.Properties.Items(CheckedComboBoxEdit.Properties.Items.Count - 1).CheckState = CheckState.Checked
                    End If
                End If
            Next
            CheckedComboBoxEdit.Properties.DropDownRows = 15
        End If
    End Sub

    Public Sub MyDataTableToCombobox(ByVal ComboBoxEdit As DevExpress.XtraEditors.ComboBoxEdit, ByVal tencot As String, ByVal tenbang As String)
        Dim dt As DataTable
        Dim i As Integer
        dt = MyLoadDataTable($"SELECT DISTINCT {tencot} FROM {tenbang} ORDER BY {tencot}")
        ComboBoxEdit.Properties.Items.Clear()
        If dt IsNot Nothing Then
            For i = 0 To dt.Rows.Count - 1
                Application.DoEvents()
                If IsDBNull(dt.Rows(i).Item(0)) = False Then
                    ComboBoxEdit.Properties.Items.Add(dt.Rows(i).Item(0))
                End If
            Next
            ComboBoxEdit.Properties.DropDownRows = 30
        End If
    End Sub

    Public Sub MyDataTableToListBox(ByVal ListBoxControl As DevExpress.XtraEditors.ListBoxControl, ByVal SQLQuery As String, Optional Cot As Integer = 0)
        Dim dt As DataTable
        Dim i As Integer
        dt = MyLoadDataTable(SQLQuery)
        ListBoxControl.Items.Clear()
        For i = 0 To dt.Rows.Count - 1
            Application.DoEvents()
            ListBoxControl.Items.Add(dt.Rows(i).Item(Cot))
            'ls.Items(ls.ItemCount - 1).CheckState = CheckState.Checked
        Next
    End Sub

    Public Sub MyDataTableToListBox(ByVal ListBoxControl As DevExpress.XtraEditors.CheckedListBoxControl, ByVal SQLQuery As String, Optional Cot As Integer = 0)
        Dim dt As DataTable
        Dim i As Integer
        dt = MyLoadDataTable(SQLQuery)
        ListBoxControl.Items.Clear()
        For i = 0 To dt.Rows.Count - 1
            Application.DoEvents()
            ListBoxControl.Items.Add(dt.Rows(i).Item(Cot))
            'ls.Items(ls.ItemCount - 1).CheckState = CheckState.Checked
        Next
    End Sub

    Public Function MyCheckField(ByVal TableName As String, ByVal FieldName As String) As Boolean
        Dim dt As DataTable = MyLoadDataTable($"SHOW COLUMNS FROM `{TableName}` LIKE '{FieldName}'")
        Return dt.Rows.Count > 0
    End Function

    Public Function MyCheckTable(ByVal TableName As String, Optional ByVal ThongBao As Boolean = True) As Boolean
        Try
            Dim dt As DataTable = MyLoadDataTable($"SELECT * FROM information_schema.TABLES WHERE TABLE_SCHEMA LIKE '{dbname2}' AND TABLE_TYPE LIKE 'BASE TABLE' AND TABLE_NAME = '{TableName}';")
            If IsNothing(dt) = True Then
                MsgBox("Kiểm tra dữ liệu bị lỗi!", vbInformation)
                Return False
            Else
                If dt.Rows.Count = 0 Then
                    If ThongBao = True Then MsgBox(String.Format("Bảng {0} không tồn tại!", TableName), vbInformation)
                    Return False
                Else
                    Return True
                End If
            End If
        Catch ex As Exception
            MsgBox("Kiểm tra dữ liệu gặp lỗi không xác định!", vbInformation)
            Return False
        End Try
    End Function

    Public Function MyGetOneValue(ByVal SQLQuery As String, Optional ByVal colIndex As Integer = 0, Optional ByVal ReturnAsInt As Boolean = False) As Object
        Try
            Dim dt As DataTable
            Dim r As Object
            dt = MyLoadDataTable(SQLQuery)
            If dt IsNot Nothing AndAlso dt.Rows.Count > 0 Then
                If IsDBNull(dt.Rows(0).Item(colIndex)) = False Then
                    Return dt.Rows(0).Item(colIndex)
                Else
                    r = IIf(ReturnAsInt = True, 0, "")
                End If
            Else
                r = IIf(ReturnAsInt = True, 0, "")
            End If
            Return r
        Catch ex As Exception
            Return IIf(ReturnAsInt = True, -1, ex.Message)
        End Try

    End Function

    Public Sub ExportToSheet(ByVal workbook As ExcelFile, sheetname As String, ByVal dt1 As DataTable, Optional ByVal C_Header As Boolean = False)
        SpreadsheetInfo.SetLicense("E69J-CI8R-K729-J7EZ")
        Dim StartRow As Integer = 0
        Dim worksheet = workbook.Worksheets.Add(sheetname)
        If IsNothing(dt1) = False Then
            worksheet.Parent.Styles.Normal.Font.Name = "Times New Roman"
            worksheet.Rows(0).Height = 45 * 20 ' Chiều cao tính theo twips (1 điểm = 20 twips)
            For c As Integer = 0 To dt1.Columns.Count - 1
                worksheet.Cells(0, c).Value = dt1.Columns(c).Caption
                If C_Header = True Then
                    StartRow = 1
                    worksheet.Cells(StartRow, c).Value = $"C{c + 1}"
                    worksheet.Cells(StartRow, c).Style.Font.Weight = ExcelFont.BoldWeight
                    worksheet.Cells(StartRow, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
                    worksheet.Cells(StartRow, c).Style.VerticalAlignment = VerticalAlignmentStyle.Center
                End If
                worksheet.Cells(0, c).Style.FillPattern.SetSolid(SpreadsheetColor.FromName(ColorName.Background1Darker25Pct))
                worksheet.Cells(0, c).Style.Font.Weight = ExcelFont.BoldWeight
                worksheet.Cells(0, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
                worksheet.Cells(0, c).Style.VerticalAlignment = VerticalAlignmentStyle.Center
            Next
            For r As Integer = 0 To dt1.Rows.Count - 1
                For c As Integer = 0 To dt1.Columns.Count - 1
                    Dim v0 = dt1.Columns(c).ColumnName
                    Dim v = dt1.Rows(r).Item(c)
                    Select Case v0.Trim.ToLower
                        Case "so_dien_thoai", "ma_so_dn", "ma_so_dn_bao_phi", "mã hs", "số điện thoại", "mã số dn", "mã số dn báo phí"
                        Case Else
                            Debug.Print(v0)
                            If IsDate(v) = True Then
                                v = Convert.ToDateTime(dt1.Rows(r).Item(c)).Date
                                worksheet.Cells(r + 1 + StartRow, c).Style.NumberFormat = "dd/MM/yyyy"
                            ElseIf IsNumeric(v) = True Then
                                v = Math.Round(Convert.ToDouble(v), 4)
                            End If
                    End Select

                    worksheet.Cells(r + 1 + StartRow, c).Value = v
                    worksheet.Cells(r + 1, c).Style.VerticalAlignment = VerticalAlignmentStyle.Center
                    If IsNumeric(v) = True Then
                        worksheet.Cells(r + 1, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
                    End If
                Next
            Next
            AutoFitCol(worksheet, False)
        End If
    End Sub

    Public Sub PhuLuc2(Optional ByVal StartRow As Integer = 1)
        SpreadsheetInfo.SetLicense("E69J-CI8R-K729-J7EZ")
        Dim workbook As New ExcelFile
        Dim worksheet = workbook.Worksheets.Add("Phụ lục II")
        worksheet.Parent.Styles.Normal.Font.Name = "Times New Roman"
        worksheet.Rows(0).Height = 45 * 20 ' Chiều cao tính theo twips (1 điểm = 20 twips)
        Dim dt As DataTable = MyLoadDataTable($"SELECT stt,ky_hieu,so_luong_sp_cua_lo_hang_pt7 FROM `tblcnhq` WHERE so_ho_so='{sohoso}' ORDER BY stt")
        SetCellValue(worksheet, 0, 0, "Số hồ sơ")
        SetCellValue(worksheet, 0, 1, "ID ký hiệu")
        SetCellValue(worksheet, 0, 2, "STT/No")
        SetCellValue(worksheet, 0, 3, "Kiểu loại/Model")
        SetCellValue(worksheet, 0, 4, "Serial Number/IMEI")
        Dim ind As Integer = StartRow
        For i As Integer = 0 To dt.Rows.Count - 1
            Dim sl As Integer = CInt(dt.Rows(i).Item("so_luong_sp_cua_lo_hang_pt7"))
            Dim stt As Integer = CInt(dt.Rows(i).Item("stt"))
            Dim kyh As String = CStr(dt.Rows(i).Item("ky_hieu"))
            For j As Integer = 0 To sl - 1
                SetCellValue(worksheet, ind, 0, sohoso)
                SetCellValue(worksheet, ind, 1, stt.ToString)
                SetCellValue(worksheet, ind, 2, (j + 1).ToString)
                SetCellValue(worksheet, ind, 3, kyh)
                ind += 1
            Next
        Next
        Dim columnCount As Integer = worksheet.CalculateMaxUsedColumns()
        Dim Cell2 As String = worksheet.Cells(worksheet.Rows.Count - 1, columnCount - 1).Name
        Dim dataRange = worksheet.Cells.GetSubrange($"A1", Cell2)
        dataRange.Style.Borders.SetBorders(MultipleBorders.Outside Or MultipleBorders.Inside, SpreadsheetColor.FromName(ColorName.Black), LineStyle.Thin)
        AutoFitCol(worksheet, False)
        Dim output As String = $"C:\CNHQ\Phụ lục II - {sohoso.ToString.Replace("/", "-")}.xlsx"
        workbook.Save(output)
        OpenFile(output)

    End Sub

    Public Sub SetCellValue(ByVal worksheet As ExcelWorksheet, ByVal hang As Integer, ByVal c As Integer, ByVal noidung As String, Optional ByVal HorizontalAlignment As HorizontalAlignmentStyle = HorizontalAlignmentStyle.Center, Optional ByVal VerticalAlignment As VerticalAlignmentStyle = VerticalAlignmentStyle.Center)
        worksheet.Cells(hang, c).Value = noidung
        worksheet.Cells(hang, c).Style.VerticalAlignment = VerticalAlignment
        worksheet.Cells(hang, c).Style.WrapText = True
        worksheet.Cells(hang, c).Style.HorizontalAlignment = HorizontalAlignment
    End Sub

    Public Sub ExportToExistsWorkbook(ByVal workbook As ExcelFile, ByVal dt1 As DataTable, Optional ByVal StartRow As Integer = 1)
        SpreadsheetInfo.SetLicense("E69J-CI8R-K729-J7EZ")
        Dim worksheet = workbook.Worksheets(0)
        If IsNothing(dt1) = False Then
            worksheet.Parent.Styles.Normal.Font.Name = "Times New Roman"
            'worksheet.Rows(0).Height = 45 * 20 ' Chiều cao tính theo twips (1 điểm = 20 twips)

            For r As Integer = 0 To dt1.Rows.Count - 1
                For c As Integer = 0 To dt1.Columns.Count - 1
                    Dim v = dt1.Rows(r).Item(c)
                    worksheet.Cells(r + StartRow, c).Value = v
                    worksheet.Cells(r + StartRow, c).Style.VerticalAlignment = VerticalAlignmentStyle.Center
                    worksheet.Cells(r + StartRow, c).Style.WrapText = True
                    If IsNumeric(v) = True Then
                        worksheet.Cells(r + StartRow, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
                    End If
                Next
            Next
            Dim columnCount As Integer = worksheet.CalculateMaxUsedColumns()
            Dim Cell2 As String = worksheet.Cells(worksheet.Rows.Count - 1, columnCount - 1).Name
            Dim dataRange = worksheet.Cells.GetSubrange($"A1", Cell2)
            dataRange.Style.Borders.SetBorders(MultipleBorders.Outside Or MultipleBorders.Inside, SpreadsheetColor.FromName(ColorName.Black), LineStyle.Thin)

            workbook.Save(Application.StartupPath + "\temps\mota_1.xlsx")
            OpenFile(Application.StartupPath + "\temps\mota_1.xlsx")
        End If
    End Sub

    Public Sub MyDatatableToExcelMultiSheet(ByVal sql As String(), ByVal sheetName As String(), Optional ByVal C_Header As Boolean = False)
        Dim filesave As SaveFileDialog = New SaveFileDialog
        filesave.Filter = "Excel (*.xlsx)|*.xlsx"
        filesave.FileName = $"{sheetName(0)}.xlsx"
        If sheetName.Length > 1 Then
            filesave.FileName = "Nhập tên file"
        End If
        If filesave.ShowDialog = DialogResult.OK Then
            Dim FilePath As String = filesave.FileName
            If FilePath <> "" Then
                Dim workbook = New ExcelFile
                For i As Integer = 0 To sql.Length - 1
                    Dim dt1 As DataTable
                    dt1 = MyLoadDataTable(sql(i))
                    If dt1.Rows.Count > 0 Then
                        ExportToSheet(workbook, sheetName(i), dt1, C_Header)
                    End If
                Next
                If workbook.Worksheets.Count > 0 Then
                    Try
                        workbook.Save(FilePath)
                        OpenFile(FilePath)
                    Catch ex As Exception
                        MsgBox(ex.Message)
                    End Try
                Else
                    MsgBox("Không có dữ liệu!", vbInformation)
                End If
            End If
        End If
    End Sub

    Public Function MyDatatableToExcelMultiSheet(ByVal FilePath As String, ByVal sql As String(), ByVal sheetName As String(), Optional ByVal C_Header As Boolean = False) As Boolean
        Dim workbook = New ExcelFile
        For i As Integer = 0 To sql.Length - 1
            Dim dt1 As DataTable
            dt1 = MyLoadDataTable(sql(i))
            If dt1.Rows.Count > 0 Then
                ExportToSheet(workbook, sheetName(i), dt1, C_Header)
            End If
        Next
        If workbook.Worksheets.Count > 0 Then
            Try
                workbook.Save(FilePath)
                OpenFile(FilePath)
                Return True
            Catch ex As Exception
                MsgBox(ex.Message)
                Return False
            End Try
        Else
            Return False
        End If
    End Function

    Private Sub AutoFitCol(ByVal worksheet As ExcelWorksheet, Optional ByVal val As Boolean = True)
        Dim columnCount As Integer = worksheet.CalculateMaxUsedColumns()
        If worksheet.Rows.Count > 1 Then
            For i As Integer = 0 To columnCount - 1
                worksheet.Cells(0, i).Style.FillPattern.SetSolid(SpreadsheetColor.FromName(ColorName.Accent1))
                worksheet.Cells(0, i).Style.Font.Weight = ExcelFont.BoldWeight
                worksheet.Cells(0, i).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
                worksheet.Cells(0, i).Style.VerticalAlignment = VerticalAlignmentStyle.Center
                Dim maxLength As Integer = 0
                ' Tính chiều dài tối đa của chuỗi trong cột i
                For j As Integer = 0 To worksheet.Rows.Count - 1
                    Dim cellValue As String = $"{worksheet.Cells(j, i).Value}"
                    ' Tính chiều dài chuỗi
                    maxLength = Math.Max(maxLength, cellValue.Length)
                Next
                'If maxLength < 5 Then maxLength = 5
                If maxLength > 25 Then maxLength = 25
                If val = False Then
                    worksheet.Columns(i).Width = (maxLength + 3) * 256 ' Chiều rộng tính theo ký tự (giống Excel)
                    worksheet.Columns(i).Style.WrapText = True
                Else
                    worksheet.Columns(i).AutoFit(1, worksheet.Rows(0), worksheet.Rows(worksheet.Rows.Count - 1))
                End If
            Next

            Dim Cell2 As String = worksheet.Cells(worksheet.Rows.Count - 1, columnCount - 1).Name
            Dim dataRange = worksheet.Cells.GetSubrange($"A1", Cell2)
            dataRange.Style.Borders.SetBorders(MultipleBorders.Outside Or MultipleBorders.Inside, SpreadsheetColor.FromName(ColorName.Black), LineStyle.Thin)
        End If

    End Sub

    Public Sub ExportToBaoCaoThang(ByVal workbook As ExcelFile, sheetname As String, ByVal dt1 As DataTable, ByVal thang As String, ByVal nam As String)
        SpreadsheetInfo.SetLicense("E69J-CI8R-K729-J7EZ")
        Dim StartRow As Integer = 0
        Dim worksheet = workbook.Worksheets.Add(sheetname)
        If IsNothing(dt1) = False Then
            worksheet.Parent.Styles.Normal.Font.Name = "Times New Roman"
            'worksheet.Rows(0).Height = 45 * 20 ' Chiều cao tính theo twips (1 điểm = 20 twips)

            StartRow = 0
            worksheet.Cells(StartRow, 0).Value = "TRUNG TÂM ĐO LƯỜNG CHẤT LƯỢNG VIỄN THÔNG"
            worksheet.Cells(StartRow, 0).Style.Font.Weight = ExcelFont.BoldWeight
            worksheet.Cells(StartRow, 0).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            worksheet.Cells(StartRow, 0).Style.VerticalAlignment = VerticalAlignmentStyle.Center

            Dim range = worksheet.Cells.GetSubrange($"A{StartRow + 1}", $"H{StartRow + 1}")
            range.Merged = True
            range.Style.HorizontalAlignment = HorizontalAlignmentStyle.Left
            range.Style.VerticalAlignment = VerticalAlignmentStyle.Center

            StartRow = 3
            worksheet.Cells(StartRow, 0).Value = "BẢNG KÊ HÓA ĐƠN, CHỨNG TỪ HÀNG HÓA, DỊCH VỤ BÁN RA"
            worksheet.Cells(StartRow, 0).Style.Font.Weight = ExcelFont.BoldWeight
            worksheet.Cells(StartRow, 0).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            worksheet.Cells(StartRow, 0).Style.VerticalAlignment = VerticalAlignmentStyle.Center
            range = worksheet.Cells.GetSubrange($"A{StartRow + 1}", $"H{StartRow + 1}")

            range.Merged = True
            range.Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            range.Style.VerticalAlignment = VerticalAlignmentStyle.Center

            StartRow = 4
            worksheet.Cells(StartRow, 0).Value = IIf(thang <> "", "Kỳ tính thuế: Tháng " + thang + " năm " + nam, "Kỳ tính thuế: Năm " + nam)
            worksheet.Cells(StartRow, 0).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            worksheet.Cells(StartRow, 0).Style.VerticalAlignment = VerticalAlignmentStyle.Center

            range = worksheet.Cells.GetSubrange($"A{StartRow + 1}", $"H{StartRow + 1}")
            range.Merged = True
            range.Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            range.Style.VerticalAlignment = VerticalAlignmentStyle.Center

            StartRow += 2
            worksheet.Cells(StartRow, 0).Value = "Đơn vị tiền: đồng Việt Nam"
            worksheet.Cells(StartRow, 0).Style.HorizontalAlignment = HorizontalAlignmentStyle.Right
            worksheet.Cells(StartRow, 0).Style.VerticalAlignment = VerticalAlignmentStyle.Center

            range = worksheet.Cells.GetSubrange($"A{StartRow + 1}", $"H{StartRow + 1}")
            range.Merged = True
            range.Style.HorizontalAlignment = HorizontalAlignmentStyle.Right
            range.Style.VerticalAlignment = VerticalAlignmentStyle.Center

            StartRow += 1

            For c As Integer = 0 To dt1.Columns.Count - 1
                worksheet.Cells(0 + StartRow, c).Value = dt1.Columns(c).Caption
                worksheet.Cells(0 + StartRow, c).Style.FillPattern.SetSolid(SpreadsheetColor.FromName(ColorName.Background1Darker25Pct))
                worksheet.Cells(0 + StartRow, c).Style.Font.Weight = ExcelFont.BoldWeight
                worksheet.Cells(0 + StartRow, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
                worksheet.Cells(0 + StartRow, c).Style.VerticalAlignment = VerticalAlignmentStyle.Center
            Next

            For r As Integer = 0 To dt1.Rows.Count - 1
                For c As Integer = 0 To dt1.Columns.Count - 1
                    Dim v = dt1.Rows(r).Item(c)
                    If IsDate(v) = True Then
                        v = Convert.ToDateTime(dt1.Rows(r).Item(c)).Date
                        worksheet.Cells(r + 1 + StartRow, c).Style.NumberFormat = "dd/MM/yyyy"
                    End If
                    If IsNumeric(v) = True Then
                        If c >= 5 Then
                            v = Math.Round(Convert.ToDouble(v), 2)
                            worksheet.Cells(r + 1 + StartRow, c).Style.NumberFormat = "#,##0"
                        End If
                    End If

                    worksheet.Cells(r + 1 + StartRow, c).Value = v
                    worksheet.Cells(r + 1 + StartRow, c).Style.VerticalAlignment = VerticalAlignmentStyle.Center
                    If IsNumeric(v) = True Then
                        worksheet.Cells(r + 1 + StartRow, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Right
                    End If
                    If c = 0 Then
                        worksheet.Cells(r + 1 + StartRow, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
                    End If
                Next
            Next
            AutoFitCol(worksheet, False, "A8")
        End If
    End Sub

    Public Sub ExportToTheoDoiHoSo(ByVal workbook As ExcelFile, sheetname As String, ByVal dt1 As DataTable, ByVal nam As String)
        SpreadsheetInfo.SetLicense("E69J-CI8R-K729-J7EZ")
        Dim StartRow As Integer = 0
        Dim worksheet = workbook.Worksheets.Add(sheetname)
        If IsNothing(dt1) = False Then
            worksheet.Parent.Styles.Normal.Font.Name = "Times New Roman"
            'worksheet.Rows(0).Height = 45 * 20 ' Chiều cao tính theo twips (1 điểm = 20 twips)

            StartRow = 0
            worksheet.Cells(StartRow, 0).Value = "TRUNG TÂM ĐO LƯỜNG CHẤT LƯỢNG VIỄN THÔNG"
            worksheet.Cells(StartRow, 0).Style.Font.Weight = ExcelFont.BoldWeight
            worksheet.Cells(StartRow, 0).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            worksheet.Cells(StartRow, 0).Style.VerticalAlignment = VerticalAlignmentStyle.Center

            Dim range = worksheet.Cells.GetSubrange($"A{StartRow + 1}", $"M{StartRow + 1}")
            range.Merged = True
            range.Style.HorizontalAlignment = HorizontalAlignmentStyle.Left
            range.Style.VerticalAlignment = VerticalAlignmentStyle.Center

            StartRow = 3
            worksheet.Cells(StartRow, 0).Value = "BẢNG KÊ CHI TIẾT THU PHÍ CHỨNG NHẬN HỢP QUY"
            worksheet.Cells(StartRow, 0).Style.Font.Weight = ExcelFont.BoldWeight
            worksheet.Cells(StartRow, 0).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            worksheet.Cells(StartRow, 0).Style.VerticalAlignment = VerticalAlignmentStyle.Center
            range = worksheet.Cells.GetSubrange($"A{StartRow + 1}", $"M{StartRow + 1}")

            range.Merged = True
            range.Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            range.Style.VerticalAlignment = VerticalAlignmentStyle.Center

            StartRow = 4
            worksheet.Cells(StartRow, 0).Value = "Năm " + nam
            worksheet.Cells(StartRow, 0).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            worksheet.Cells(StartRow, 0).Style.VerticalAlignment = VerticalAlignmentStyle.Center

            range = worksheet.Cells.GetSubrange($"A{StartRow + 1}", $"M{StartRow + 1}")
            range.Merged = True
            range.Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
            range.Style.VerticalAlignment = VerticalAlignmentStyle.Center

            StartRow += 2
            worksheet.Cells(StartRow, 0).Value = ""
            worksheet.Cells(StartRow, 0).Style.HorizontalAlignment = HorizontalAlignmentStyle.Right
            worksheet.Cells(StartRow, 0).Style.VerticalAlignment = VerticalAlignmentStyle.Center

            range = worksheet.Cells.GetSubrange($"A{StartRow + 1}", $"M{StartRow + 1}")
            range.Merged = True
            range.Style.HorizontalAlignment = HorizontalAlignmentStyle.Right
            range.Style.VerticalAlignment = VerticalAlignmentStyle.Center

            StartRow += 1

            For c As Integer = 0 To dt1.Columns.Count - 1
                worksheet.Cells(0 + StartRow, c).Value = dt1.Columns(c).Caption
                worksheet.Cells(0 + StartRow, c).Style.FillPattern.SetSolid(SpreadsheetColor.FromName(ColorName.Background1Darker25Pct))
                worksheet.Cells(0 + StartRow, c).Style.Font.Weight = ExcelFont.BoldWeight
                worksheet.Cells(0 + StartRow, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
                worksheet.Cells(0 + StartRow, c).Style.VerticalAlignment = VerticalAlignmentStyle.Center
            Next

            For r As Integer = 0 To dt1.Rows.Count - 1
                For c As Integer = 0 To dt1.Columns.Count - 1
                    Dim v = dt1.Rows(r).Item(c)
                    Dim h As String = dt1.Columns(c).ColumnName

                    Select Case h
                        Case "Mã số thuế", "Số điện thoại", "Mã số doanh nghiệp"
                        Case Else
                            If v.ToString.Length > 5 Then
                                If IsDate(v) = True Then
                                    v = Convert.ToDateTime(dt1.Rows(r).Item(c)).Date
                                    worksheet.Cells(r + 1 + StartRow, c).Style.NumberFormat = "dd/MM/yyyy"
                                End If
                            End If
                            If IsNumeric(v) = True Then
                                If c >= 5 Then
                                    v = Math.Round(Convert.ToDouble(v), 2)
                                    worksheet.Cells(r + 1 + StartRow, c).Style.NumberFormat = "#,##0"
                                End If
                            End If
                    End Select


                    worksheet.Cells(r + 1 + StartRow, c).Value = v
                    worksheet.Cells(r + 1 + StartRow, c).Style.VerticalAlignment = VerticalAlignmentStyle.Center
                    If IsNumeric(v) = True Then
                        worksheet.Cells(r + 1 + StartRow, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Right
                    End If
                    If c = 0 Then
                        worksheet.Cells(r + 1 + StartRow, c).Style.HorizontalAlignment = HorizontalAlignmentStyle.Center
                    End If
                Next
            Next
            AutoFitCol2(worksheet, False, "A8")
        End If
    End Sub

    Private Sub AutoFitCol2(ByVal worksheet As ExcelWorksheet, Optional ByVal val As Boolean = True, Optional ByVal Cell1 As String = "A1")
        Dim columnCount As Integer = worksheet.CalculateMaxUsedColumns()
        If worksheet.Rows.Count > 1 Then
            worksheet.Columns(0).Width = 5 * 256 : worksheet.Columns(0).Style.WrapText = True
            worksheet.Columns(1).Width = 15 * 256 : worksheet.Columns(1).Style.WrapText = True
            worksheet.Columns(2).Width = 20 * 256 : worksheet.Columns(2).Style.WrapText = True
            worksheet.Columns(3).Width = 20 * 256 : worksheet.Columns(3).Style.WrapText = True
            worksheet.Columns(4).Width = 30 * 256 : worksheet.Columns(4).Style.WrapText = True
            worksheet.Columns(5).Width = 20 * 256 : worksheet.Columns(5).Style.WrapText = True
            worksheet.Columns(6).Width = 20 * 256 : worksheet.Columns(6).Style.WrapText = True
            worksheet.Columns(7).Width = 20 * 256 : worksheet.Columns(7).Style.WrapText = True
            worksheet.Columns(8).Width = 15 * 256
            worksheet.Columns(9).Width = 15 * 256
            worksheet.Columns(10).Width = 20 * 256
            worksheet.Columns(11).Width = 15 * 256
            Dim Cell2 As String = worksheet.Cells(worksheet.Rows.Count - 1, columnCount - 1).Name
            Dim dataRange = worksheet.Cells.GetSubrange(Cell1, Cell2)
            dataRange.Style.Borders.SetBorders(MultipleBorders.Outside Or MultipleBorders.Inside, SpreadsheetColor.FromName(ColorName.Black), LineStyle.Thin)
        End If
    End Sub

    Private Sub AutoFitCol(ByVal worksheet As ExcelWorksheet, Optional ByVal val As Boolean = True, Optional ByVal Cell1 As String = "A1")
        Dim columnCount As Integer = worksheet.CalculateMaxUsedColumns()
        If worksheet.Rows.Count > 1 Then
            worksheet.Columns(0).Width = 5 * 256 : worksheet.Columns(0).Style.WrapText = True
            worksheet.Columns(1).Width = 15 * 256 : worksheet.Columns(1).Style.WrapText = True
            worksheet.Columns(2).Width = 20 * 256 : worksheet.Columns(2).Style.WrapText = True
            worksheet.Columns(3).Width = 30 * 256 : worksheet.Columns(3).Style.WrapText = True
            worksheet.Columns(4).Width = 20 * 256 : worksheet.Columns(4).Style.WrapText = True
            worksheet.Columns(5).Width = 20 * 256 : worksheet.Columns(5).Style.WrapText = True
            worksheet.Columns(6).Width = 20 * 256 : worksheet.Columns(6).Style.WrapText = True
            worksheet.Columns(7).Width = 20 * 256 : worksheet.Columns(7).Style.WrapText = True

            Dim Cell2 As String = worksheet.Cells(worksheet.Rows.Count - 1, columnCount - 1).Name
            Dim dataRange = worksheet.Cells.GetSubrange(Cell1, Cell2)
            dataRange.Style.Borders.SetBorders(MultipleBorders.Outside Or MultipleBorders.Inside, SpreadsheetColor.FromName(ColorName.Black), LineStyle.Thin)
        End If
    End Sub

    Public Function TransposeTable(dt As DataTable) As DataTable
        Dim newDt As New DataTable()

        newDt.Columns.Add("STT")
        ' Tạo cột mới (từ các dòng cũ)
        newDt.Columns.Add("TÊN TRƯỜNG DỮ LIỆU")

        For i As Integer = 0 To dt.Rows.Count - 1
            newDt.Columns.Add("SẢN PHẨM " & (i + 1))
        Next

        ' Đổ dữ liệu
        Dim stt As Integer = -1
        For Each col As DataColumn In dt.Columns

            Dim newRow = newDt.NewRow()
            stt += 1
            newRow(0) = stt
            newRow(1) = col.ColumnName

            For i As Integer = 0 To dt.Rows.Count - 1
                newRow(i + 2) = dt.Rows(i)(col)
            Next

            newDt.Rows.Add(newRow)
        Next

        Return newDt
    End Function

    Public Sub ImportExcelToTempTable2()
        Dim filesave As OpenFileDialog = New OpenFileDialog
        filesave.Filter = "Excel (*.xlsx)|*.xlsx"
        filesave.FileName = $""
        If filesave.ShowDialog = DialogResult.OK Then
            Dim FilePath As String = filesave.FileName
            If FilePath <> "" Then
                Application.DoEvents()

                Dim workbook = New ExcelFile

                Dim filepaths() As String = Split(FilePath, "\")
                Dim filename As String = filepaths(filepaths.Length - 1)

                Dim wb = ExcelFile.Load(FilePath)
                Dim ws = wb.Worksheets(0)

                Dim sqlCreateTam As String = "CREATE TABLE Tam ("

                Dim dencot As Integer = ws.CalculateMaxUsedColumns - 1
                For cot As Integer = 0 To dencot
                    Dim giatri As String = $"{ws.Cells(0, cot).Value}".Trim
                    If giatri = "" Then
                        MsgBox($"Cột {cot + 1} không có tiêu đề!", vbInformation)
                        Exit For
                    End If

                    If cot < ws.CalculateMaxUsedColumns - 1 Then
                        sqlCreateTam += $"`{giatri}` TEXT,"
                    Else
                        sqlCreateTam += $"`{giatri}` TEXT)"
                    End If
                Next

                Debug.Print($"{FilePath} - {wb.Worksheets(0).Name} - Số cột: {ws.CalculateMaxUsedColumns - 1}")
                Dim temptable As String = "Tam"
                Debug.Print($"DROP TABLE IF EXISTS {temptable};{sqlCreateTam}")
                MyUpdateData($"DROP TABLE IF EXISTS {temptable};{sqlCreateTam}")

                Dim giatris As String = ""
                For hang As Integer = 1 To ws.Rows.Count - 1
                    Dim CellA As String = $"{ws.Cells(hang, 0).Value}"
                    If CellA.Length > 0 Then
                        Dim values As String = ""
                        For cot As Integer = 0 To ws.CalculateMaxUsedColumns - 1
                            Dim giatri As String = $"{ws.Cells(hang, cot).Value}"
                            If IsDate(giatri) = True Then
                                Dim dgiatri As Date = Convert.ToDateTime(giatri)
                                giatri = $"{dgiatri:yyyy-MM-dd}"
                                'Debug.Print(giatri)
                            End If
                            If cot = 0 Then
                                If giatri = "" Then
                                    values += $"NULL"
                                Else
                                    values += $"'{giatri.Replace("'", "''")}'"
                                End If
                            Else
                                If giatri = "" Then
                                    values += $",NULL"
                                Else
                                    values += $",'{giatri.Replace("'", "''")}'"
                                End If
                            End If
                        Next
                        If giatris = "" Then
                            giatris = "(" + values + ")"
                        Else
                            giatris += ",(" + values + ")"
                        End If
                    End If
                Next
                Debug.Print($"INSERT INTO {temptable} VALUES{giatris}")
                MyUpdateData($"INSERT INTO {temptable} VALUES{giatris}")

                MsgBox("Nhập dữ liệu từ Excel vào MySql hoàn thành!", vbInformation)
            End If
        End If
    End Sub
End Module
