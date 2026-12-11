Module ModGetPublicIP
    Public Function GetPublicIP() As String
        Dim urls() As String = {"https://api.ipify.org", "https://checkip.amazonaws.com", "https://ifconfig.me/ip"}

        For Each url In urls
            Try
                Using wc As New Net.WebClient()
                    Return wc.DownloadString(url).Trim()
                End Using
            Catch
            End Try
        Next

        Return ""
    End Function
End Module
