Imports System.IO
Imports System.Net.Http
Imports System.Threading.Tasks
Imports Newtonsoft.Json.Linq

Public Class NasItem
    Public Property Name As String
    Public Property Path As String
    Public Property IsDir As Boolean
    Public Property Size As Long
    Public Property ModifiedTime As String
    Public Property CreatedTime As String
End Class

Public Class NasApiClient
    Private ReadOnly _httpClient As HttpClient
    Private ReadOnly _baseUrl As String

    Public Sub New(baseUrl As String)
        _baseUrl = baseUrl
        Dim handler As New HttpClientHandler() With {
            .ServerCertificateCustomValidationCallback = Function(message, cert, chain, errors) True
        }
        _httpClient = New HttpClient(handler) With {
            .Timeout = TimeSpan.FromMinutes(10)
        }
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/128.0.0.0 Safari/537.36")
    End Sub

    ' 1. DUYỆT THƯ MỤC
    Public Async Function ListFolderAsync(folderPath As String) As Task(Of List(Of NasItem))
        Dim items As New List(Of NasItem)()
        Try
            Dim postData As New List(Of KeyValuePair(Of String, String)) From {
            New KeyValuePair(Of String, String)("action", "nas_list_folder"),
            New KeyValuePair(Of String, String)("folder_path", folderPath)
        }

            Using content As New FormUrlEncodedContent(postData)
                Dim response = Await _httpClient.PostAsync(_baseUrl, content)
                Dim rawBytes = Await response.Content.ReadAsByteArrayAsync()
                Dim responseBody = System.Text.Encoding.UTF8.GetString(rawBytes)

                If responseBody.Trim().StartsWith("<") Then
                    MessageBox.Show("Server phản hồi HTML:" & vbCrLf & responseBody, "Lỗi danh sách", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return items
                End If

                Dim json = JObject.Parse(responseBody)

                If json("status")?.ToString() = "success" AndAlso json("data") IsNot Nothing Then
                    For Each f In json("data")
                        ' Bọc Try-Catch riêng cho từng item để bỏ qua file bị lỗi định dạng/ký tự
                        Try
                            Dim itemName = f("name")?.ToString()
                            Dim itemPath = f("path")?.ToString()

                            ' Thiếu tên hoặc đường dẫn thì bỏ qua file này
                            If String.IsNullOrEmpty(itemName) OrElse String.IsNullOrEmpty(itemPath) Then
                                Continue For
                            End If

                            ' Parse is_dir an toàn
                            Dim isDir As Boolean = False
                            If f("is_dir") IsNot Nothing Then
                                Boolean.TryParse(f("is_dir").ToString(), isDir)
                            End If

                            ' Parse Size an toàn
                            Dim itemSize As Long = 0
                            If f("size") IsNot Nothing Then
                                Long.TryParse(f("size").ToString(), itemSize)
                            End If

                            items.Add(New NasItem With {
                            .Name = itemName,
                            .Path = itemPath,
                            .IsDir = isDir,
                            .Size = itemSize,
                            .ModifiedTime = f("modified_time")?.ToString(),
                            .CreatedTime = f("created_time")?.ToString()
                        })
                        Catch exItem As Exception
                            ' File này gặp lỗi đọc thuộc tính thì bỏ qua và tiếp tục nạp các file khác
                            Continue For
                        End Try
                    Next
                Else
                    MessageBox.Show(json("message")?.ToString(), "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
            End Using
        Catch ex As Exception
            MessageBox.Show("Exception List: " & ex.Message)
        End Try
        Return items
    End Function

    ' 2. UPLOAD FILE CÓ TIẾN TRÌNH
    ' Định nghĩa kết quả upload
    Public Structure UploadResult
        Public Property Success As Boolean
        Public Property IsPermissionDenied As Boolean ' Lỗi 407 / Không quyền ghi đè
        Public Property ErrorMessage As String
    End Structure

    Public Async Function UploadFileWithProgressAsync(localFilePath As String, destNasFolder As String, progress As IProgress(Of Integer)
) As Task(Of UploadResult)
        Try
            Using form As New MultipartFormDataContent()
                form.Add(New StringContent("nas_upload_file"), "action")
                form.Add(New StringContent(destNasFolder), "dest_path")

                Using fs As New FileStream(localFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                    Dim fileLength = fs.Length
                    Dim byteProgress As New Progress(Of Long)(Sub(uploadedBytes)
                                                                  If fileLength > 0 Then
                                                                      Dim p = CInt((uploadedBytes * 100) / fileLength)
                                                                      progress?.Report(Math.Min(100, p))
                                                                  End If
                                                              End Sub)

                    Dim fileContent As New ProgressableStreamContent(fs, byteProgress)
                    fileContent.Headers.ContentType = New Headers.MediaTypeHeaderValue("application/octet-stream")

                    Dim originalFileName = Path.GetFileName(localFilePath)

                    ' Khởi tạo header chuẩn form-data
                    Dim disposition As New Headers.ContentDispositionHeaderValue("form-data")
                    disposition.Name = """file"""

                    ' Thiết lập tên file theo chuẩn RFC 5987 (UTF-8)
                    disposition.FileName = $"""{originalFileName}"""
                    disposition.FileNameStar = originalFileName

                    fileContent.Headers.ContentDisposition = disposition
                    form.Add(fileContent)

                    Dim response = Await _httpClient.PostAsync(_baseUrl, form)
                    Dim rawBytes = Await response.Content.ReadAsByteArrayAsync()
                    Dim jsonStr = System.Text.Encoding.UTF8.GetString(rawBytes)
                    Dim json = JObject.Parse(jsonStr)

                    If json("status")?.ToString() = "success" Then
                        progress?.Report(100)
                        Return New UploadResult With {.Success = True}
                    Else
                        Dim errCode = json("code")?.ToString()
                        Dim msg = json("message")?.ToString()

                        ' Mã 407, 414, 418 là các mã không có quyền ghi đè / file bị cấm đè
                        Dim isDenied = (errCode = "407" OrElse errCode = "414" OrElse errCode = "418")

                        Return New UploadResult With {
                        .Success = False,
                        .IsPermissionDenied = isDenied,
                        .ErrorMessage = If(String.IsNullOrEmpty(msg), $"Lỗi NAS (Mã: {errCode})", msg)
                    }
                    End If
                End Using
            End Using
        Catch ex As Exception
            Return New UploadResult With {
            .Success = False,
            .IsPermissionDenied = False,
            .ErrorMessage = ex.Message
        }
        End Try
    End Function

    ' 3. DOWNLOAD FILE CÓ TIẾN TRÌNH
    Public Async Function DownloadFileWithProgressAsync(nasFilePath As String, localSavePath As String, progress As IProgress(Of Integer)) As Task(Of Boolean)
        Try
            Dim postData As New List(Of KeyValuePair(Of String, String)) From {
                New KeyValuePair(Of String, String)("action", "nas_download_file"),
                New KeyValuePair(Of String, String)("file_path", nasFilePath)
            }

            Using request As New HttpRequestMessage(HttpMethod.Post, _baseUrl)
                request.Content = New FormUrlEncodedContent(postData)

                Using response = Await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead)
                    If Not response.IsSuccessStatusCode Then
                        Dim err = Await response.Content.ReadAsStringAsync()
                        MessageBox.Show("Lỗi máy chủ: " & err, "Lỗi Download", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return False
                    End If

                    Dim totalBytes = response.Content.Headers.ContentLength.GetValueOrDefault(-1)

                    Using streamToRead = Await response.Content.ReadAsStreamAsync()
                        Using streamToWrite = File.Open(localSavePath, FileMode.Create, FileAccess.Write, FileShare.None)
                            Dim buffer As Byte() = New Byte(81919) {}
                            Dim totalRead As Long = 0
                            Dim bytesRead As Integer

                            Do
                                bytesRead = Await streamToRead.ReadAsync(buffer, 0, buffer.Length)
                                If bytesRead = 0 Then Exit Do

                                Await streamToWrite.WriteAsync(buffer, 0, bytesRead)
                                totalRead += bytesRead

                                If totalBytes > 0 AndAlso progress IsNot Nothing Then
                                    Dim percent = CInt((totalRead * 100) / totalBytes)
                                    progress.Report(Math.Min(100, percent))
                                End If
                            Loop While True
                        End Using
                    End Using
                End Using
            End Using
            Return True
        Catch ex As Exception
            MessageBox.Show("Lỗi Download: " & ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    ' 4. DOWNLOAD THƯ MỤC ĐỆ QUY
    Public Async Function DownloadFolderWithProgressAsync(
        nasFolderPath As String,
        localTargetDir As String,
        overallProgress As IProgress(Of Integer),
        statusText As IProgress(Of String)
    ) As Task(Of Boolean)
        Try
            statusText?.Report("Đang quét cấu trúc thư mục trên NAS...")
            Dim allFiles As New List(Of NasItem)()
            Await ScanNasFolderRecursiveAsync(nasFolderPath, allFiles)

            If allFiles.Count = 0 Then
                MessageBox.Show("Thư mục trên NAS rỗng hoặc không có file!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return True
            End If

            Dim totalFolderBytes As Long = allFiles.Sum(Function(f) f.Size)
            Dim completedBytes As Long = 0
            Dim currentFileIndex As Integer = 0

            For Each fileItem In allFiles
                currentFileIndex += 1

                Dim relativePath = fileItem.Path.Substring(nasFolderPath.Length).TrimStart("/"c).Replace("/"c, "\"c)
                Dim localFilePath = Path.Combine(localTargetDir, relativePath)
                Dim localFileDir = Path.GetDirectoryName(localFilePath)

                If Not Directory.Exists(localFileDir) Then
                    Directory.CreateDirectory(localFileDir)
                End If

                statusText?.Report($"Đang tải ({currentFileIndex}/{allFiles.Count}): {fileItem.Name}...")

                Dim fileProgress As New Progress(Of Integer)(Sub(filePercent)
                                                                 If totalFolderBytes > 0 Then
                                                                     Dim currentTotal = completedBytes + CLng(fileItem.Size * (filePercent / 100.0))
                                                                     Dim overallPercent = CInt((currentTotal * 100) / totalFolderBytes)
                                                                     overallProgress?.Report(Math.Min(100, overallPercent))
                                                                 End If
                                                             End Sub)

                Dim ok = Await DownloadFileWithProgressAsync(fileItem.Path, localFilePath, fileProgress)
                If Not ok Then Return False

                completedBytes += fileItem.Size
                If totalFolderBytes > 0 Then
                    Dim p = CInt((completedBytes * 100) / totalFolderBytes)
                    overallProgress?.Report(Math.Min(100, p))
                End If
            Next

            overallProgress?.Report(100)
            Return True
        Catch ex As Exception
            MessageBox.Show("Lỗi khi tải thư mục: " & ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    Private Async Function ScanNasFolderRecursiveAsync(nasFolderPath As String, ByVal resultList As List(Of NasItem)) As Task
        Dim items = Await ListFolderAsync(nasFolderPath)
        For Each it In items
            If it.IsDir Then
                Await ScanNasFolderRecursiveAsync(it.Path, resultList)
            Else
                resultList.Add(it)
            End If
        Next
    End Function

    ' 5. UPLOAD THƯ MỤC
    Public Async Function UploadFolderWithProgressAsync(
    localBaseDir As String,
    destNasFolder As String,
    overallProgress As IProgress(Of Integer),
    statusText As IProgress(Of String),
    skippedReporter As IProgress(Of String)
) As Task(Of Boolean)
        Try
            statusText?.Report("Đang quét các file trên máy tính...")
            Dim dirInfo As New DirectoryInfo(localBaseDir)

            If Not dirInfo.Exists Then
                statusText?.Report("Thư mục nguồn không tồn tại!")
                Return False
            End If

            Dim allFiles = dirInfo.GetFiles("*.*", SearchOption.AllDirectories)

            If allFiles.Length = 0 Then
                statusText?.Report("Thư mục không có file nào để tải lên.")
                overallProgress?.Report(100)
                Return True
            End If

            Dim totalFolderBytes As Long = allFiles.Sum(Function(f) f.Length)
            Dim completedBytes As Long = 0
            Dim currentFileIndex As Integer = 0
            Dim rootFolderName = dirInfo.Name

            For Each fileInfo In allFiles
                currentFileIndex += 1

                ' Tạo đường dẫn đích trên NAS (giữ nguyên cấu trúc thư mục con)
                Dim relativePath = fileInfo.DirectoryName.Substring(localBaseDir.Length).TrimStart("\"c).Replace("\"c, "/"c)
                Dim targetNasDir = destNasFolder.TrimEnd("/"c) & "/" & rootFolderName
                If Not String.IsNullOrEmpty(relativePath) Then
                    targetNasDir &= "/" & relativePath
                End If

                statusText?.Report($"Đang tải ({currentFileIndex}/{allFiles.Length}): {fileInfo.Name}...")

                Dim fileProgress As New Progress(Of Integer)(Sub(filePercent)
                                                                 If totalFolderBytes > 0 Then
                                                                     Dim currentTotal = completedBytes + CLng(fileInfo.Length * (filePercent / 100.0))
                                                                     Dim overallPercent = CInt((currentTotal * 100) / totalFolderBytes)
                                                                     overallProgress?.Report(Math.Min(100, overallPercent))
                                                                 End If
                                                             End Sub)

                ' TIẾN HÀNH UPLOAD TRỰC TIẾP
                Dim uploadRes = Await UploadFileWithProgressAsync(fileInfo.FullName, targetNasDir, fileProgress)

                If Not uploadRes.Success Then
                    If uploadRes.IsPermissionDenied Then
                        ' File đã có và bị lỗi 407 (không quyền đè) -> Ghi vào danh sách bỏ qua và tiếp tục
                        skippedReporter?.Report($"[Trùng/Không quyền đè] {fileInfo.Name} -> {targetNasDir}")
                    Else
                        ' Lỗi khác (mạng rớt, lỗi server...)
                        skippedReporter?.Report($"[Lỗi upload] {fileInfo.Name}: {uploadRes.ErrorMessage}")
                    End If
                End If

                ' Luôn cộng dồn bytes để progress bar tăng đều
                completedBytes += fileInfo.Length
                If totalFolderBytes > 0 Then
                    Dim p = CInt((completedBytes * 100) / totalFolderBytes)
                    overallProgress?.Report(Math.Min(100, p))
                End If
            Next

            overallProgress?.Report(100)
            Return True
        Catch ex As Exception
            statusText?.Report("Lỗi: " & ex.Message)
            Return False
        End Try
    End Function

    Public Async Function CheckFileCanUploadAsync(destNasFolder As String, fileName As String) As Task(Of (CanUpload As Boolean, Reason As String))
        Try
            Dim postData As New List(Of KeyValuePair(Of String, String)) From {
            New KeyValuePair(Of String, String)("action", "check_permission"),
            New KeyValuePair(Of String, String)("folder_path", destNasFolder),
            New KeyValuePair(Of String, String)("filename", fileName)
        }

            Using content As New FormUrlEncodedContent(postData)
                Dim response = Await _httpClient.PostAsync(_baseUrl, content)
                Dim rawBytes = Await response.Content.ReadAsByteArrayAsync()
                Dim json = JObject.Parse(System.Text.Encoding.UTF8.GetString(rawBytes))

                If json("status")?.ToString() = "success" Then
                    Dim exists = CBool(json("exists"))
                    Dim canUpload = If(json("can_upload") IsNot Nothing, CBool(json("can_upload")), True)

                    ' Chỉ chặn khi file THỰC SỰ ĐÃ TỒN TẠI và KHÔNG ĐƯỢC PHÉP ĐÈ
                    If exists AndAlso Not canUpload Then
                        Return (False, $"File '{fileName}' đã tồn tại trên NAS và tài khoản không có quyền ghi đè!")
                    End If

                    Return (True, "")
                End If
            End Using
        Catch ex As Exception
            ' Nếu có lỗi mạng hoặc API check không phản hồi, vẫn cho phép upload bình thường
        End Try

        Return (True, "")
    End Function

    Public Async Function DeletePathAsync(nasPath As String) As Task(Of (Success As Boolean, Message As String))
        Try
            Dim postData As New List(Of KeyValuePair(Of String, String)) From {
                New KeyValuePair(Of String, String)("action", "nas_delete_path"),
                New KeyValuePair(Of String, String)("path", nasPath)
            }

            Using content As New FormUrlEncodedContent(postData)
                Dim response = Await _httpClient.PostAsync(_baseUrl, content)
                Dim rawBytes = Await response.Content.ReadAsByteArrayAsync()
                Dim json = JObject.Parse(System.Text.Encoding.UTF8.GetString(rawBytes))

                If json("status")?.ToString() = "success" Then
                    Return (True, "Xóa thành công")
                Else
                    Dim msg = json("message")?.ToString()
                    Return (False, If(String.IsNullOrEmpty(msg), "Lỗi không xác định từ NAS", msg))
                End If
            End Using
        Catch ex As Exception
            Return (False, "Lỗi kết nối: " & ex.Message)
        End Try
    End Function

    Public Async Function GetFileBytesAsync(nasFilePath As String) As Task(Of Byte())
        Try
            Dim postData As New List(Of KeyValuePair(Of String, String)) From {
            New KeyValuePair(Of String, String)("action", "nas_download_file"),
            New KeyValuePair(Of String, String)("file_path", nasFilePath) ' Đổi đúng thành file_path
        }

            Using content As New FormUrlEncodedContent(postData)
                Using response = Await _httpClient.PostAsync(_baseUrl, content)
                    If response.IsSuccessStatusCode Then
                        Dim bytes = Await response.Content.ReadAsByteArrayAsync()

                        ' Kiểm tra nếu NAS trả về chuỗi JSON lỗi (chưa lấy được file)
                        If bytes.Length > 0 AndAlso bytes.Length < 500 Then
                            Dim textCheck = System.Text.Encoding.UTF8.GetString(bytes).Trim()
                            If textCheck.StartsWith("{") AndAlso textCheck.Contains("""error""") Then
                                MessageBox.Show("NAS phản hồi lỗi khi đọc file:" & vbCrLf & textCheck, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                Return Nothing
                            End If
                        End If

                        Return bytes
                    Else
                        Dim errBytes = Await response.Content.ReadAsByteArrayAsync()
                        Dim errDetail = System.Text.Encoding.UTF8.GetString(errBytes)
                        MessageBox.Show($"Server trả về {response.StatusCode}:{vbCrLf}{errDetail}", "Lỗi tải file", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End If
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Exception tại GetFileBytesAsync: " & ex.Message, "Lỗi ngoại lệ", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
        Return Nothing
    End Function
End Class