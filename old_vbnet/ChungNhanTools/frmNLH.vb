Public Class frmNLH
    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        If TextEdit1.Text = "" Then
            TextEdit1.Focus()
            Exit Sub
        End If
        Dim sql As String = $"INSERT INTO tbldn3(`id2`, `nguoi_lien_he`, `so_dien_thoai`, `email_nlh`, `cccd`) 
        VALUES('{idDN2}','{TextEdit1.Text}','{TextEdit2.Text}','{TextEdit3.Text}','{TextEdit4.Text}')"
        Debug.Print(sql)
        MyUpdateData(sql)

        Me.Close()
    End Sub

    Private Sub frmNlh_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        TextEdit5.Text = MyGetOneValue($"SELECT ten_don_vi_bao_phi FROM tbldn2 WHERE id={idDN2}").ToString
    End Sub
End Class