Imports System.Net.Http
Imports System.Text
Imports System.Threading.Tasks
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Module ApiHelper

    Public Function GetCertificateData(certificateNumber As String) As List(Of String)
        ' ✅ Danh sách kết quả mặc định rỗng
        Dim result As New List(Of String)

        ' 1️⃣ URL API
        Dim apiUrl As String = "https://api-dashboard.tqc.gov.vn/api/qr/generate"

        ' 2️⃣ Tạo JSON body
        Dim requestData = New With {
            .certificateNumber = certificateNumber
        }
        Dim jsonBody As String = JsonConvert.SerializeObject(requestData)
        Dim content As New StringContent(jsonBody, Encoding.UTF8, "application/json")

        Try
            ' 3️⃣ Gửi POST request đồng bộ
            Using client As New HttpClient()
                client.Timeout = TimeSpan.FromSeconds(10) ' Giới hạn 10 giây tránh treo
                Dim response As HttpResponseMessage = client.PostAsync(apiUrl, content).Result

                If Not response.IsSuccessStatusCode Then
                    MessageBox.Show($"Máy chủ trả về lỗi: {response.StatusCode}", "Lỗi API",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return result
                End If

                ' 4️⃣ Đọc chuỗi JSON phản hồi
                Dim responseString As String = response.Content.ReadAsStringAsync().Result

                ' 5️⃣ Kiểm tra JSON hợp lệ
                If String.IsNullOrWhiteSpace(responseString) Then
                    MessageBox.Show("Không nhận được dữ liệu từ máy chủ.", "Lỗi API",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return result
                End If

                ' 6️⃣ Parse JSON
                Dim jsonObj As JObject = JObject.Parse(responseString)
                If jsonObj("data") Is Nothing Then
                    MessageBox.Show("Dữ liệu phản hồi không đúng định dạng.", "Lỗi JSON",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return result
                End If

                Dim dataObj As JObject = CType(jsonObj("data"), JObject)

                ' 7️⃣ Lấy giá trị
                Dim certificate As String = dataObj("certificateNumber")?.ToString()
                Dim encryptedUrl As String = dataObj("encryptedUrl")?.ToString()
                Dim encryptedQuery As String = dataObj("encryptedQuery")?.ToString()

                ' 8️⃣ Thêm vào list
                result.AddRange({certificate, encryptedUrl, encryptedQuery})

            End Using

        Catch ex As TaskCanceledException
            MessageBox.Show("Kết nối tới máy chủ quá hạn (timeout).", "Lỗi mạng",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)

        Catch ex As HttpRequestException
            MessageBox.Show("Không thể kết nối tới máy chủ. Kiểm tra mạng hoặc URL API.", "Lỗi kết nối",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)

        Catch ex As JsonReaderException
            MessageBox.Show("Phản hồi từ máy chủ không phải là JSON hợp lệ.", "Lỗi JSON",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)

        Catch ex As Exception
            MessageBox.Show("Lỗi không xác định: " & ex.Message, "Lỗi hệ thống",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        Return result
    End Function

End Module
