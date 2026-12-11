Public Class frmChangePass
    Private Sub frmChangePass_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblEmail.Text = email
        If NeedChangePass = True Then
            lblTb.Text = "Bạn đang sử dụng mật khẩu mặc định (Pcn@12345 hoặc cnhq@12345)"
        Else
            lblTb.Text = ""
        End If
    End Sub

    Private Sub btChangePass_Click(sender As Object, e As EventArgs) Handles btChangePass.Click
        If txtPass1.Text.Trim = "" Or txtPass2.Text.Trim = "" Then
            MsgBox("Bạn chưa nhập mật khẩu mới!", vbInformation)
            Exit Sub
        End If

        If txtPass1.Text = txtPass2.Text Then
            Dim sql0 As String = $"SELECT * FROM tblcanbo WHERE password = MD5('{txtPass0.Text}') AND email ='{lblEmail.Text}'"
            If MyCheckDataExists(sql0) = True Then
                Dim sql1 As String = $"UPDATE tblcanbo SET password = MD5('{txtPass1.Text}') WHERE email ='{lblEmail.Text}'"
                If MyUpdateData(sql1) = True Then
                    MsgBox("Cập nhật mật khẩu mới thành công!", vbInformation)
                    NeedChangePass = False
                    LoginSuccess = True
                    savelog("Đổi mật khẩu thành công!", "Cán bộ")
                    Me.Close()
                Else
                    MsgBox("Cập nhật mật khẩu mới thất bại!", vbInformation)
                End If
            Else
                MsgBox("Mật khẩu cũ không đúng!", vbInformation)
            End If
        Else
            MsgBox("Mật khẩu mới không khớp!", vbInformation)

        End If

    End Sub
End Class