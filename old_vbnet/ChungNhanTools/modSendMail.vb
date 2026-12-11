Imports System.Net
Imports System.Net.Mail
Imports System.Threading.Tasks

Module modSendEmail
    Public Email_To As String = GetFromReg("emailnguoigiao")
    Public Email_Cc As String = GetFromReg("emailnguoinhan")
    Public NhiemVu As String = ""
    Public bSendMail As Boolean = False

    Public Sub SendMail1(ByVal content As String, ByVal title As String, ByVal nguoigui As String, Optional ByVal TqcSender As Boolean = True, Optional ByVal ThongBao As Boolean = True)
        If bSendMail = True Then
            bSendMail = False
            Dim senderEmail As String = "tqcpkd@gmail.com"
            Dim senderPass As String = "qszs qtmk jdeb uujs"
            If TqcSender = True Then
                senderEmail = "tqc@tqc.gov.vn"
                Dim dt As DataTable = MyLoadDataTable($"select key_code,gia_tri_1 from tblconfig where key_code='{senderEmail}'")
                senderPass = dt.Rows(0).Item("gia_tri_1").ToString
            End If
            Email_To = Email_To.Replace(",", ";")
            Dim emailtos As String() = Split(Email_To, ";")

            Try
                If emailtos.Length > 0 Then
                    Dim SmtpServer As New SmtpClient("smtp.gmail.com", 587)
                    SmtpServer.Credentials = New Net.NetworkCredential(senderEmail, senderPass)
                    SmtpServer.EnableSsl = True
                    Dim fromAddress As New MailAddress(senderEmail, nguoigui)
                    Dim toAddress As New MailAddress(emailtos(0), emailtos(0))
                    Dim mail As New MailMessage(fromAddress, toAddress)
                    mail.Subject = title
                    mail.Body = content
                    mail.IsBodyHtml = True
                    For i As Integer = 1 To emailtos.Length - 1
                        If IsValidEmail(emailtos(i)) = True Then
                            mail.To.Add(emailtos(i).Trim)
                        End If
                    Next
                    Dim emailccs As String() = Split(Email_Cc, ";")
                    If emailccs.Length > 0 Then
                        For i As Integer = 0 To emailccs.Length - 1
                            If IsValidEmail(emailccs(i)) = True Then
                                mail.CC.Add(emailccs(i).Trim)
                            End If
                        Next
                    End If

                    SmtpServer.Send(mail)
                    If ThongBao = True Then
                        MsgBox("Đã gửi email thành công!", MsgBoxStyle.Information)
                    End If
                Else
                    Exit Sub
                End If
            Catch ex As Exception
                MsgBox(ex.Message, MsgBoxStyle.Critical)
            End Try
        End If
    End Sub

    Public Sub SendMailThongBaoYKienMoi(ByVal sohs As String, ByVal ykien As String, ByVal nguoiykien As String)
        Dim title As String = "Thông báo: Có ý kiến xử lý mới"
        Dim borderStyle As String = """border: 1px solid blue; padding: 8px;"""
        Dim content As String = "
        <h3>Hồ sơ bạn đang xử lý/thẩm định có ý kiến xử lý mới</h3>
        <table style=""border-collapse: collapse; width: 100%;"">
            <tr><td style=" + borderStyle + ">Người ý kiến  </th><td style=" + borderStyle + ">" + nguoiykien + "</td></tr>
            <tr><td style=" + borderStyle + ">Số hồ sơ  </th><td style=" + borderStyle + ">" + sohs + "</td></tr>
            <tr><td style=" + borderStyle + ">Nôi dung </th><td style=" + borderStyle + ">" + ykien + "</td></tr>
        </table>
        "

        bSendMail = True
        Task.Run(Sub()
                     SendMail1(content, title, hoten,, False)
                 End Sub)
    End Sub

    Public Sub SendMailYeuCauCapCode(ByVal TenDoanhNghiep As String)
        Dim title As String = "Thông báo: Đề nghị cấp CODE"
        Dim borderStyle As String = """border: 1px solid blue; padding: 8px;"""
        Dim content As String = "
        <table style=""border-collapse: collapse; width: 100%;"">
            <tr><td style=" + borderStyle + ">Người đề nghị</th><td style=" + borderStyle + ">" + hoten + "</td></tr>
            <tr><td style=" + borderStyle + ">Tên doanh nghiệp</th><td style=" + borderStyle + ">" + TenDoanhNghiep + "</td></tr>
        </table>
        "
        Email_To = MyGetOneValue("SELECT GROUP_CONCAT(email) FROM tblcanbo WHERE quyencn = 1").ToString
        Email_Cc = email
        bSendMail = True
        MyUpdateData($"UPDATE tbldn1 SET ngaydenghi='{Now:yyyy-MM-dd HH:mm:ss}' WHERE don_vi_de_nghi_cnhq_vn='{TenDoanhNghiep}'")
        SendMail1(content, title, hoten)
    End Sub

    Public Sub SendMailCanhBaoLoginThietBiMoi()
        Dim title As String = "Thông báo: Đăng nhập thiết bị mới"
        Dim borderStyle As String = """border: 1px solid blue; padding: 8px;"""
        Dim content As String = "
        <h3>Tài khoản CNHQ của bạn vừa mới đăng nhập ở thiết bị mới. Nếu không phải do bạn thực hiện thì hãy đổi mật khẩu ngay lập tức!</h3>
        <table style=""border-collapse: collapse; width: 100%;"">
            <tr><td style=" + borderStyle + ">Thời gian  </th><td style=" + borderStyle + ">" + Now.ToString + "</td></tr>
            <tr><td style=" + borderStyle + ">IP public </th><td style=" + borderStyle + ">" + GetPublicIP() + "</td></tr>
        </table>
        "
        Email_To = email
        bSendMail = True
        Task.Run(Sub()
                     SendMail1(content, title, hoten,, False)
                 End Sub)
    End Sub

    Public Sub SendMailSanPhamMoi()
        Dim title As String = "Thông báo: Tên sản phẩm cần phê duyệt"
        Dim borderStyle As String = """border: 1px solid blue; padding: 8px;"""
        Dim content As String = "
        <table style=""border-collapse: collapse; width: 100%;"">
            <tr><td style=" + borderStyle + ">Người thêm  </th><td style=" + borderStyle + ">" + hoten + "</td></tr>
            <tr><td style=" + borderStyle + ">Tên sản phẩm </th><td style=" + borderStyle + ">" + NhiemVu + "</td></tr>
        </table>
        "
        Email_To = "ndtien@vnta.gov.vn"
        Email_Cc = email
        bSendMail = True
        Task.Run(Sub()
                     SendMail1(content, title, hoten)
                 End Sub)
    End Sub

    Public Sub SendMailGiaoNhiemVu()
        Dim title As String = "Thông báo: Giao nhiệm vụ"
        Dim borderStyle As String = """border: 1px solid blue; padding: 8px;"""
        Dim content As String = "
        <table style=""border-collapse: collapse; width: 100%;"">
            <tr><td style=" + borderStyle + ">Người giao  </th><td style=" + borderStyle + ">" + hoten + "</td></tr>
            <tr><td style=" + borderStyle + ">Nhiệm vụ </th><td style=" + borderStyle + ">" + NhiemVu + "</td></tr>
        </table>
        "
        Task.Run(Sub()
                     SendMail1(content, title, hoten)
                 End Sub)
    End Sub

    Public Sub SendMailResetPass()
        Dim title As String = "CNHQ: Đặt lại mật khẩu đăng nhập"
        Dim content As String = "Mật khẩu để đăng nhập ứng dụng ChungNhanTools của bạn đã được đặt lại là:<h3>cnhq@12345</h3>Vui lòng đổi ngay mật khẩu để đảm bảo an toàn cho tài khoản của bạn!"
        SendMail1(content, title, hoten)
    End Sub

    Function IsValidEmail(email As String) As Boolean
        Try
            Dim addr As New System.Net.Mail.MailAddress(email)
            Return addr.Address = email
        Catch
            Return False
        End Try
    End Function

End Module
