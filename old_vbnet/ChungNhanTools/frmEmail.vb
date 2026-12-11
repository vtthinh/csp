Public Class frmEmail
    Private Sub frmEmail_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        MyDataTableToCombobox(cbEmailTo, "SELECT email from tblcanbo ORDER BY level DESC")
        MyDataTableToCombobox(cbEmailCc, "SELECT email from tblcanbo ORDER BY level DESC")
        cbEmailTo.Text = GetFromReg("cbEmailTo")
        cbEmailCc.Text = GetFromReg("cbEmailCc")
        txtEmail.Text = email
        txtPassword.Text = GetFromReg("emailPass")
    End Sub

    Private Sub CheckEdit1_CheckedChanged(sender As Object, e As EventArgs) Handles CheckEdit1.CheckedChanged
        If CheckEdit1.Checked = True Then
            txtPassword.Properties.PasswordChar = ControlChars.NullChar
        Else
            txtPassword.Properties.PasswordChar = "*"c
        End If
    End Sub

    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        SaveToReg("cbEmailTo", cbEmailTo.Text)
        SaveToReg("cbEmailCc", cbEmailCc.Text)
        SaveToReg("emailPass", txtPassword.Text)
        MsgBox("Mật khẩu của bạn đã lưu thành công vào máy tính của bạn!", vbInformation)
        Me.Close()
    End Sub
End Class