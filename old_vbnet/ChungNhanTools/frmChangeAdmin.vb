Public Class frmChangeAdmin
    Private Sub frmChangeAdmin_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        MyDataTableToCombobox(cbCanbo, "SELECT hoten FROM tblcanbo ORDER BY hoten")
    End Sub

    Private Sub btTraoQuyenAdmin_Click(sender As Object, e As EventArgs) Handles btTraoQuyenAdmin.Click
        If cbCanbo.Text <> "" AndAlso ckcDongy.Checked = True Then
            MyUpdateData($"Update tblcanbo SET level=5 WHERE hoten='{hoten}';Update tblcanbo SET level=0,trangthai='Enable' WHERE hoten='{cbCanbo.Text}'")
            savelog($"Từ bỏ và trao lại quyền Admin cho ({cbCanbo.Text})", "Danh mục cán bộ")
            Me.Close()
            Dim frm = New frmLogin
            frm.ShowDialog()
        Else
            MsgBox("Bạn phải chọn người muốn trao quyền và tick chọn vào Xác nhận...")
        End If
    End Sub
End Class