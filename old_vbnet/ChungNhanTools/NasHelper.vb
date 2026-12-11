Imports System.Threading.Tasks

Module NasHelper
    Public _api As New NasApiClient("https://vtthinh.io.vn/itqc/modules/apinas.php")
    Public Const KdTbpTrinhKyNhay As String = "/KIEMDINH/6.Thông báo phí trình ký nháy"
    Public Const KdTbpDaKyNhay As String = "/KIEMDINH/7.Thông báo phí đã ký nháy"
    Public Const KdSoatXetGCN As String = "/KIEMDINH/9.Soát xét GCN"

    Public Async Function RunWithProgressAsync(dialogTitle As String,
    taskFunc As Func(Of IProgress(Of Integer), IProgress(Of String), IProgress(Of String), Task(Of Boolean))) As Task(Of Boolean)

        Dim owner = Form.ActiveForm
        Dim dlg As New FormProgressDialog(dialogTitle)

        ' Khai báo rõ interface IProgress(Of T) để gọi .Report() không bị báo lỗi
        Dim percentProgress As IProgress(Of Integer) = New Progress(Of Integer)(Sub(p) dlg.UpdatePercent(p))
        Dim statusProgress As IProgress(Of String) = New Progress(Of String)(Sub(s) dlg.UpdateStatus(s))
        Dim skipProgress As IProgress(Of String) = New Progress(Of String)(Sub(item) dlg.AddSkippedItem(item))

        If owner IsNot Nothing Then
            dlg.Show(owner)
            owner.Enabled = False
        Else
            dlg.Show()
        End If

        ' Dùng TaskCompletionSource để đợi form đóng một cách chuẩn tắc (không dùng vòng lặp Await)
        Dim tcsFormClose As New TaskCompletionSource(Of Boolean)()
        AddHandler dlg.FormClosed, Sub() tcsFormClose.TrySetResult(True)

        Dim result As Boolean = False

        Try
            result = Await taskFunc(percentProgress, statusProgress, skipProgress)
        Catch ex As Exception
            skipProgress.Report("Ngoại lệ: " & ex.Message)
            result = False
        End Try

        ' Xử lý sau khi tác vụ chạy xong (ĐẶT NGOÀI KHỐI FINALLY ĐỂ DÙNG ĐƯỢC AWAIT)
        dlg.SetComplete(dlg.HasErrors)

        ' Nếu có file lỗi/bỏ qua, chờ người dùng bấm nút Đóng/dấu X trên form
        If dlg.HasErrors Then
            Await tcsFormClose.Task
        End If

        ' Phục hồi trạng thái form cha và giải phóng dialog
        If owner IsNot Nothing AndAlso Not owner.IsDisposed Then
            owner.Enabled = True
        End If

        If Not dlg.IsDisposed Then
            dlg.Close()
            dlg.Dispose()
        End If

        Return result
    End Function

    Public Async Sub UploadFileToNas(ByVal localFilePath As String, ByVal destNasFolder As String)
        If Not System.IO.File.Exists(localFilePath) Then
            MessageBox.Show($"File không tồn tại trên máy: {localFilePath}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If

        Dim fileName = System.IO.Path.GetFileName(localFilePath)

        ' Upload trực tiếp qua RunWithProgressAsync mà không cần check trước
        ' Nếu gặp lỗi 407 (trùng/không quyền đè), form tiến trình sẽ tự hiển thị lý do và nút Đóng
        Dim ok = Await RunWithProgressAsync(
        "Đang tải file lên NAS...",
        Async Function(p, s, skip)
            s.Report($"Đang tải: {fileName}")

            Dim result = Await _api.UploadFileWithProgressAsync(localFilePath, destNasFolder, p)

            If Not result.Success Then
                If result.IsPermissionDenied Then
                    skip.Report($"[Trùng/Không quyền đè] {fileName} -> {destNasFolder}")
                Else
                    skip.Report($"[Lỗi upload] {fileName}: {result.ErrorMessage}")
                End If
                Return False
            End If

            Return True
        End Function
    )
    End Sub

    Public Async Sub UploadFolderToNas(ByVal localFolder As String, ByVal destNasFolder As String)
        If Not System.IO.Directory.Exists(localFolder) Then Return

        Await RunWithProgressAsync("Đang tải thư mục lên NAS...",
        Async Function(p, s, skip)
            Return Await _api.UploadFolderWithProgressAsync(localFolder, destNasFolder, p, s, skip)
        End Function)
    End Sub
End Module
