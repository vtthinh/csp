Imports System.Net.Http
Imports System.Text
Imports Newtonsoft.Json.Linq
Imports System.Threading.Tasks
Imports System.Net

Public Class GcnApiHelper

    ''' <summary>
    ''' Gọi API /api/qr/generate và trả về chuỗi encryptedQuery
    ''' </summary>
    Public Shared Async Function GetEncryptedQueryAsync(certificateNumber As String) As Task(Of String)
        System.Net.ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12

        Dim apiUrl As String = "https://api-dashboard.tqc.gov.vn/api/qr/generate"

        Dim jsonBody As String = $"{{""certificateNumber"":""{certificateNumber}""}}"
        Dim content As New StringContent(jsonBody, Encoding.UTF8, "application/json")

        Using client As New HttpClient()
            Try
                Dim response As HttpResponseMessage = Await client.PostAsync(apiUrl, content)
                Dim responseString As String = Await response.Content.ReadAsStringAsync()

                ' Parse JSON để lấy giá trị encryptedQuery
                Dim jsonObj As JObject = JObject.Parse(responseString)
                Dim encryptedQuery As String = jsonObj("data")?("encryptedQuery")?.ToString()

                Return "https://data-cnhq.tqc.gov.vn/?q=" + encryptedQuery
            Catch ex As Exception
                MessageBox.Show("Lỗi khi gọi API: " & ex.Message)
                Return Nothing
            End Try
        End Using
    End Function

End Class