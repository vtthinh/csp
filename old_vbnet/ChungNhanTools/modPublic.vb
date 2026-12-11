Imports System.IO
Imports System.Management
Imports DevExpress.XtraEditors
Imports GemBox.Spreadsheet

Module modPublic
    Public NeedChangePass As Boolean = False
    Public ngay_tiep_nhan As Date
    Public hinhthucCombo As String
    Public PdfPathToView As String
    Public stt As String = ""
    Public abc As String = ""
    Public Loaded As Boolean = False
    Public autoupdate As Boolean = False
    Public NeedReload As Boolean = False
    Public ReturnValue As String = ""
    Public mien As String
    Public tinh As String
    Public ldtt As String
    Public chucdanh As String
    Public nguongoc As String
    Public CapGcn As Boolean = False
    Public idpheduyet As String = ""
    Public ma_i As String = "" ' A,B,C
    Public sotiepnhan As String = ""
    Public phongban As String = ""
    Public GCNFolder As String = "C:\CNHQ\GCN"

    Public WordTempTbp As String
    Public WordTempGcn As String
    Public email As String = ""
    Public hoten As String = ""
    Public nguoixuly As String = ""
    Public nguoithamdinh As String = ""
    Public gioitinh As String = ""
    Public level As Integer = 0
    Public macb As String = ""
    Public Them As Boolean
    Public soFieldImport As Integer = 29
    Public gcnfrom As Integer
    Public gcnto As Integer
    Public stringngaycapgcn As String
    Public GcnThayThe As String = ""
    Public trangthai As Integer = 1
    Public trang_thai_hs As String = ""
    Public serial As String
    Public quyentn As Boolean = False
    Public quyengv As Boolean = False
    Public quyenpd As Boolean = False
    Public quyenkt As Boolean = False

    Public quyendn As Boolean = False
    Public quyensp As Boolean = False
    Public quyenhsx As Boolean = False
    Public quyendvdk As Boolean = False
    Public quyenqc As Boolean = False
    Public quyenseri As Boolean = False
    Public quyeniso As Boolean = False

    Public quyenxl As Boolean = False
    Public quyentd As Boolean = False

    Public quyencn As Boolean = False ' Quyền cấp CODE và NAM
    Public quyenlc As Boolean = False ' Quyền phê duyệt luân chuyển
    Public quyentdtt As Boolean = False ' Quyền thẩm định tập trung
    Public sohoso As String = ""
    Public phuongthuc As String = ""
    Public sogcn As String
    Public id1 As Integer
    Public kyhieu As String = ""
    Public ThongTinBoSung As String = ""
    Public BangCnhq As String = "tbltn"
    Public temps As String = "C:\CNHQ\temps\temps.zip"
    Public bm01 As String = "C:\CNHQ\temps\BM01.docx"
    Public khdg1 As String = "C:\CNHQ\temps\khdg1.docx"
    Public khdg5 As String = "C:\CNHQ\temps\khdg5.docx"
    Public khdg7 As String = "C:\CNHQ\temps\khdg7.docx"
    Public pdg1 As String = "C:\CNHQ\temps\pdg1.docx"
    Public pdg5 As String = "C:\CNHQ\temps\pdg5.docx"
    Public pdg7 As String = "C:\CNHQ\temps\pdg7.docx"
    Public qdct As String = "C:\CNHQ\temps\qdct.docx"
    Public pdghs As String = "C:\CNHQ\temps\pdghs.docx"
    Public TrangthaiNXL As String = "trang_thai NOT IN('')"
    Public TrangthaiNTD As String = "trang_thai IN('Chờ thẩm định','Đang thẩm định')"
    Public them_y_kien As Boolean
    Public sua_y_kien As Boolean
    Public xoa_y_kien As Boolean
    Public hanh_dong_chuyen As String
    Public idDN1 As String
    Public idDN2 As String
    Public idDN3 As String
    Public tendn As String
    Public diachi As String

    Public UpdateHsx As Boolean = False

    Public Function Tenviettat(ByVal tendaydu As String) As String
        Dim viettat As String = String.Concat(BoDauTiengViet(tendaydu).Split(" "c).Where(Function(x) x <> "").Select(Function(x) x.Substring(0, 1).ToUpper()))
        Return viettat
    End Function

    Public Function BoDauTiengViet(input As String) As String
        If String.IsNullOrEmpty(input) Then Return input

        Dim normalized As String = input.Normalize(System.Text.NormalizationForm.FormD)
        Dim sb As New System.Text.StringBuilder(normalized.Length)

        For i As Integer = 0 To normalized.Length - 1
            Dim c As Char = normalized(i)
            If Globalization.CharUnicodeInfo.GetUnicodeCategory(c) <> Globalization.UnicodeCategory.NonSpacingMark Then
                If c = "đ"c Then
                    sb.Append("d"c)
                ElseIf c = "Đ"c Then
                    sb.Append("D"c)
                Else
                    sb.Append(c)
                End If
            End If
        Next

        Return sb.ToString()
    End Function

    Public Function GetBIOSSerialNumber() As String
        Try
            Dim searcher As New ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS")
            For Each obj As ManagementObject In searcher.Get()
                Dim sn As Object = obj("SerialNumber")
                If sn IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(sn.ToString()) Then
                    Return sn.ToString().Trim()
                End If
            Next
        Catch ex As Exception
            Return ex.Message
        End Try
        Return ""
    End Function

    Public Function SaveFileFromBytes(ByVal SaveFilePath As String, ByVal Bytes As Byte()) As Boolean
        Try
            If FileExists(SaveFilePath) = True Then Kill(SaveFilePath)
            Dim fs As New FileStream(SaveFilePath, FileMode.Create, FileAccess.ReadWrite)
            fs.Write(Bytes, 0, Bytes.Length)
            fs.Close()
            Return True
        Catch ex As Exception
            MsgBox($"Lỗi ghi file dữ liệu ({SaveFilePath}): {ex.Message}", vbInformation)
            Return False
        End Try
    End Function

    Public Sub SaveToReg(ByVal Settings As String, ByVal Giatri As String)
        My.Computer.Registry.SetValue("HKEY_CURRENT_USER\Software\TQC\PCN", Settings, Giatri)
    End Sub

    Public Function GetFromReg(ByVal Settings As String) As String
        Try
            Dim regValue = My.Computer.Registry.GetValue("HKEY_CURRENT_USER\Software\TQC\PCN", Settings, Nothing)
            If regValue IsNot Nothing Then
                Return regValue.ToString()
            Else
                SaveToReg(Settings, "")
                Return ""
            End If
        Catch ex As Exception
            SaveToReg(Settings, "")
            Return ""
        End Try
    End Function

    Public Function GetFromReg2(ByVal Settings As String) As String
        Try
            Return My.Computer.Registry.GetValue("HKEY_CURRENT_USER\Software\TQC\PCN", Settings, "").ToString
        Catch ex As Exception
            SaveToReg(Settings, "")
            Return ""
        End Try
    End Function

    Delegate Sub SetTextBox(bt As Control, b As String)

    Public Sub AppendTextbox(ByVal bt As Control, ByVal b As String)
        If bt.InvokeRequired Then
            Dim d As New SetTextBox(AddressOf AppendTextbox)
            bt.Invoke(d, New Object() {bt, b})
        Else
            bt.Text = $"{Now:yyyy-MM-dd hh:mm:ss} => " + b + vbCrLf + bt.Text
        End If
    End Sub

    Delegate Sub EnableButton(bt As Control, b As Boolean)

    Public Sub SetEnable(ByVal bt As Control, ByVal b As Boolean)
        If bt.InvokeRequired Then
            Dim d As New EnableButton(AddressOf SetEnable)
            bt.Invoke(d, New Object() {bt, b})
        Else
            bt.Enabled = b
        End If
    End Sub

    Delegate Sub EnableControlButton(bt As DevExpress.XtraEditors.ProgressBarControl, b As Integer)

    Public Sub SetProgressBar(ByVal bt As DevExpress.XtraEditors.ProgressBarControl, ByVal giatri As Integer)
        If bt.InvokeRequired Then
            Dim d As New EnableControlButton(AddressOf SetProgressBar)
            bt.Invoke(d, New Object() {bt, giatri})
        Else
            bt.EditValue = giatri
            'UpdateData("INSERT ThietlapDulieuLog (ThietlapDulieuStatus) VALUES ('" & Now.ToShortDateString & " " & Now.ToLongTimeString & ": " & log & "')")
        End If
    End Sub

    Public Sub SetMaxProgressBar(ByVal bt As DevExpress.XtraEditors.ProgressBarControl, Optional ByVal max As Integer = 100)
        If bt.InvokeRequired Then
            Dim d As New EnableControlButton(AddressOf SetMaxProgressBar)
            bt.Invoke(d, New Object() {bt, max})
        Else
            bt.Properties.Maximum = max
        End If
    End Sub

    Public Function CheckLevel5(Optional ByVal thongbao As Boolean = True) As Boolean
        If level < 5 Then
            If thongbao = True Then MsgBox("Bạn chưa được phân quyền thực hiện chức năng này!", vbInformation)
            Return False
        Else
            Return True
        End If
    End Function

    Public Function CheckDiaChi(ByVal diachi As String) As String
        Dim dcs() = diachi.Split(New Char() {","c})
        If dcs.Length > 2 Then
            Dim tinh As String = dcs(dcs.Length - 1).Trim
            Dim tinh2 = tinh.Substring(0, 1).ToUpper + tinh.Substring(1)

            Dim huyen As String = dcs(dcs.Length - 2).Trim
            Dim huyen2 = huyen.Substring(0, 1).ToUpper + huyen.Substring(1)

            Dim xa As String = dcs(dcs.Length - 3).Trim
            Dim xa2 = xa.Substring(0, 1).ToUpper + xa.Substring(1)

            Dim dtTinh As DataTable = MyLoadDataTable(String.Format("SELECT tinh From tblhanhchinh Where tinh = '{0}'", tinh2))
            Dim dtHuyen As DataTable = MyLoadDataTable(String.Format("SELECT tinh From tblhanhchinh Where tinh = '{0}' AND huyen = '{1}'", tinh2, huyen2))
            Dim dtXa As DataTable = MyLoadDataTable(String.Format("SELECT tinh From tblhanhchinh Where tinh = '{0}' AND huyen = '{1}' AND xa = '{2}'", tinh2, huyen2, xa2))

            If dtTinh.Rows.Count > 0 Then
                If dtHuyen.Rows.Count > 0 Then
                    If dtXa.Rows.Count > 0 Then
                        Return "GOOD"
                    Else
                        Return $"Xã/phường ""{xa}"" không khớp với dữ liệu hiện tại, kiểm tra lại hoặc bỏ qua"
                    End If
                Else
                    Return $"Quận/huyện ""{huyen}"" không khớp với dữ liệu hiện tại, kiểm tra lại hoặc bỏ qua"
                End If
            Else
                Return $"Tỉnh/TP ""{tinh}"" không khớp với dữ liệu hiện tại, kiểm tra lại hoặc bỏ qua"
            End If
        Else
            Return $"Địa chỉ không đủ ít nhất 3 cấp"
        End If
    End Function
    Public Function FixLat(ByVal lat0 As Double, ByVal lon0 As Double) As Double
        Dim lat As Double

        If lat0 > 0 And lon0 > 0 And lat0 < lon0 Then
            If lat0 < 99 Then
                lat = lat0
            ElseIf lat0 < 999 Then
                lat = lat0 / 10
            ElseIf lat0 < 9999 Then
                lat = lat0 / 100
            ElseIf lat0 < 99999 Then
                lat = lat0 / 1000
            ElseIf lat0 < 999999 Then
                lat = lat0 / 10000
            ElseIf lat0 < 9999999 Then
                lat = lat0 / 100000
            ElseIf lat0 < 99999999 Then
                lat = lat0 / 1000000
            ElseIf lat0 < 999999999 Then
                lat = lat0 / 10000000
            ElseIf lat0 < 9999999999 Then
                lat = lat0 / 100000000
            Else
                lat = lat0 / 1000000000
            End If
        End If
        Return lat
    End Function

    Public Function FixLon(ByVal lat0 As Double, ByVal lon0 As Double) As Double
        Dim lon As Double

        If lat0 > 0 And lon0 > 0 And lat0 < lon0 Then
            If lon0 < 999 Then
                lon = lon0
            ElseIf lon0 < 9999 Then
                lon = lon0 / 10
            ElseIf lon0 < 99999 Then
                lon = lon0 / 100
            ElseIf lon0 < 999999 Then
                lon = lon0 / 1000
            ElseIf lon0 < 9999999 Then
                lon = lon0 / 10000
            ElseIf lon0 < 99999999 Then
                lon = lon0 / 100000
            ElseIf lon0 < 999999999 Then
                lon = lon0 / 1000000
            ElseIf lon0 < 9999999999 Then
                lon = lon0 / 10000000
            ElseIf lon0 < 99999999999 Then
                lon = lon0 / 100000000
            Else
                lon = lon0 / 1000000000
            End If
        End If
        Return lon
    End Function

    Public Function FormatAddress(ByVal Address As String) As String
        Dim diachi As String = Address.ToUpper
        diachi = diachi.Replace("&", " và ").Replace("  ", " ").Replace(Chr(34), "").Replace(";", ",")
        diachi = diachi.Replace("%", "").Replace(Chr(10), "").Replace(Chr(13), "").Replace("\", "").Trim
        If diachi.Substring(diachi.Length - 1) = "," Then diachi = diachi.Substring(0, diachi.Length - 1)
        If diachi.Substring(diachi.Length - 1) = "." Then diachi = diachi.Substring(0, diachi.Length - 1)
        Return diachi
    End Function

    Public Function FormatProvince(ByVal Province As String) As String
        Dim tinh As String = Province
        tinh = tinh.Replace(Chr(10), "").Replace(Chr(13), "")
        tinh = tinh.Replace("TỈNH", "").Replace("TINH", "").Replace("Tỉnh", "").Replace("Tinh", "").Replace("tỉnh", "").Replace("tinh", "")
        tinh = tinh.Replace("THÀNH PHỐ", "").Replace("TP", "").Replace("Thành phố", "").Replace("Tp", "")
        tinh = tinh.Replace("thành phố", "").Replace("tp", "").Replace("Thành Phố", "").Replace("thành Phố", "")
        tinh = tinh.Replace("  ", " ").Trim()
        If tinh.Length < 2 Then tinh = "Không xác định được"

        tinh = OaOa(tinh)

        If tinh.ToUpper = "HUẾ" Then tinh = "Thừa Thiên Huế"

        Return tinh
    End Function

    Public Function OaOa(ByVal ChuoiCanThayDoi As String) As String
        Dim chuoi As String = ChuoiCanThayDoi
        Dim chuois = chuoi.Split(New Char() {" "c})
        Dim newChuoi As String = ""
        For i As Integer = 0 To chuois.Length - 1
            chuoi = chuois(i)
            Select Case chuoi.Substring(chuoi.Length - 2)
                Case "OÀ"
                    chuoi = chuoi.Replace("OÀ", "ÒA")
                Case "oà"
                    chuoi = chuoi.Replace("oà", "òa")
                Case "OÁ"
                    chuoi = chuoi.Replace("OÁ", "ÓA")
                Case "oá"
                    chuoi = chuoi.Replace("oá", "óa")
                Case "UỶ"
                    chuoi = chuoi.Replace("UỶ", "ỦY")
                Case "uỷ"
                    chuoi = chuoi.Replace("uỷ", "ủy")
                Case "UÝ"
                    chuoi = chuoi.Replace("UÝ", "ÚY")
                Case "uý"
                    chuoi = chuoi.Replace("uý", "úy")
                Case "UỲ"
                    chuoi = chuoi.Replace("UỲ", "ÙY")
                Case "uỳ"
                    chuoi = chuoi.Replace("uỳ", "ùy")
                Case "UỴ"
                    chuoi = chuoi.Replace("UỴ", "ỤY")
                Case "uỵ"
                    chuoi = chuoi.Replace("uỵ", "ụy")
                Case Else
                    chuoi = chuoi
            End Select
            chuoi = chuoi.Trim
            If newChuoi = "" Then
                newChuoi = chuoi
            Else
                newChuoi += " " + chuoi
            End If
        Next
        Return newChuoi
    End Function

    Public Function FileExists(ByVal FilePath As String) As Boolean
        Return My.Computer.FileSystem.FileExists(FilePath)
    End Function

    Public Function KiemTraVaThongBaoFileKhongTonTai(ByVal FilePath As String) As Boolean
        If FileExists(FilePath) = False Then
            MsgBox($"Không tồn tại: {FilePath}, vui lòng Cập nhật các template hoặc liên hệ admin!", vbInformation)
            Return False
        Else
            Return True
        End If
    End Function

    Public Function FolderExists(ByVal FolderPath As String) As Boolean
        Return My.Computer.FileSystem.DirectoryExists(FolderPath)
    End Function

    Public Function CreateFolder(ByVal FolderPath As String) As Boolean
        Try
            If FolderExists(FolderPath) = False Then
                My.Computer.FileSystem.CreateDirectory(FolderPath)
            End If
            Return True
        Catch ex As Exception
            MsgBox(ex.Message)
            Return False
        End Try
    End Function

    Public Sub OpenFolder(ByVal FilePath As String)
        If FolderExists(FilePath) = True Then
            Process.Start(FilePath)
        Else
            MsgBox("Không tồn tại thư mục: " & FilePath)
        End If
    End Sub

    Public Sub OpenFile(ByVal FilePath As String)
        If FileExists(FilePath) = True Then
            Process.Start("Explorer.exe", FilePath)
        Else
            MsgBox("Không tồn tại tệp tin: " & FilePath)
        End If
    End Sub

    Public Sub bindControl(ByVal control As RichTextBox, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("text", dt, field, True, DataSourceUpdateMode.Never)
    End Sub

    Public Sub bindControl(ByVal control As Label, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("text", dt, field, True, DataSourceUpdateMode.Never)
    End Sub

    Public Sub bindControl(ByVal control As Button, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("text", dt, field)
    End Sub

    Public Sub bindControl(ByVal control As DevExpress.XtraEditors.LabelControl, ByVal dt As DataTable, ByVal field As String, Optional ByVal DateFormat As Boolean = False)
        control.DataBindings.Clear()
        control.DataBindings.Add("text", dt, field, DateFormat).FormatString = "dd/MM/yyyy"
    End Sub

    Public Sub bindControl(ByVal control As TextBox, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("text", dt, field, True, DataSourceUpdateMode.Never)
    End Sub

    Public Sub bindControl(ByVal control As DevExpress.XtraEditors.TextEdit, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("text", dt, field, True, DataSourceUpdateMode.Never)
    End Sub

    Public Sub bindControl(ByVal control As DevExpress.XtraEditors.ComboBoxEdit, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("text", dt, field, True, DataSourceUpdateMode.Never)
    End Sub

    Public Sub bindControl(ByVal control As DevExpress.XtraEditors.DateEdit, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("EditValue", dt, field, True, DataSourceUpdateMode.Never)
    End Sub

    Public Sub bindControl(ByVal control As DateTimePicker, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("text", dt, field, True, DataSourceUpdateMode.Never)
    End Sub

    Public Sub bindControl(ByVal control As DevExpress.XtraBars.BarStaticItem, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("Caption", dt, field, True, DataSourceUpdateMode.Never)
    End Sub

    Public Sub bindControl(ByVal control As DevExpress.XtraEditors.SearchLookUpEdit, ByVal dt As DataTable, ByVal field As String)
        control.DataBindings.Clear()
        control.DataBindings.Add("EditValue", dt, field, True, DataSourceUpdateMode.OnPropertyChanged)
    End Sub


    Public Function MD5Hash(ByVal input As String) As String
        If input Is Nothing Then Return Nothing

        Dim md5 = System.Security.Cryptography.MD5.Create()
        Dim data = System.Text.Encoding.UTF8.GetBytes(input)
        Dim hash = md5.ComputeHash(data)

        Dim sb As New System.Text.StringBuilder()
        For Each b As Byte In hash
            sb.Append(b.ToString("x2"))
        Next

        Return sb.ToString()
    End Function
    Public Function ToSafeFileName(input As String) As String
        If String.IsNullOrWhiteSpace(input) Then Return ""

        ' 1. Chuẩn hoá Unicode (loại bỏ dấu tiếng Việt)
        Dim normalized As String = input.Normalize(Text.NormalizationForm.FormD)
        Dim sb As New System.Text.StringBuilder()

        For Each c As Char In normalized
            Dim unicodeCategory = Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
            If unicodeCategory <> Globalization.UnicodeCategory.NonSpacingMark Then
                sb.Append(c)
            End If
        Next

        Dim result As String = sb.ToString().Normalize(Text.NormalizationForm.FormC)

        ' 2. Thay ký tự không hợp lệ bằng "-"
        For Each invalidChar In IO.Path.GetInvalidFileNameChars()
            result = result.Replace(invalidChar, "-"c)
        Next

        ' 3. Thay khoảng trắng thành "-"
        result = result.Replace(" ", "-")

        ' 4. Chỉ giữ a-z, A-Z, 0-9 và "-"
        result = System.Text.RegularExpressions.Regex.Replace(result, "[^a-zA-Z0-9._-]", "-")

        ' 5. Gộp nhiều dấu "-" liên tiếp
        result = System.Text.RegularExpressions.Regex.Replace(result, "-{2,}", "-")

        ' 6. Trim "-"
        result = result.Trim("-"c)

        Return result
    End Function

    Public Function ValidateData(ByVal ws As ExcelWorksheet, ByVal Bang As String, ByVal CotCheck As String) As String
        Dim kq As String = ""
        For j As Integer = 1 To ws.Rows.Count - 1
            For i As Integer = 0 To ws.CalculateMaxUsedColumns - 1
                Dim giatri0 As String = $"{ws.Cells(0, i).Value}".Trim
                If giatri0.Length > 1 Then
                    If giatri0 = CotCheck Then
                        Dim giatris As String() = Split($"{ws.Cells(j, i).Value}".Trim, "#*")
                        For k As Integer = 0 To giatris.Length - 1
                            Dim giatri1 As String = giatris(k).Trim
                            If giatri1 <> "" Then
                                If MyCheckDataExists($"SELECT {CotCheck} FROM {Bang} WHERE {CotCheck}='{giatri1}'") = False Then
                                    If kq = "" Then
                                        kq = $"- SP {j} => Bảng {Bang}: {k + 1}.'{giatri1}' chưa có, đã thêm và chờ phê duyệt"
                                    Else
                                        kq += $"{vbCrLf}- SP {j} => Bảng {Bang}: {k + 1}.'{giatri1}' chưa có, đã thêm và chờ phê duyệt"
                                    End If
                                End If
                            End If
                        Next
                        Exit For
                    End If
                End If
            Next
        Next
        Return kq
    End Function

    Public Function X2NhayDon(ByVal InputString As String) As String
        Return InputString.Replace("'", "''")
    End Function
End Module
