Public Class frmDn1
    Private Sub frmDn1_Load(sender As Object, e As EventArgs) Handles MyBase.Load

    End Sub

    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        If TextEdit1.Text = "" Then
            TextEdit1.Focus()
            Exit Sub
        End If
        Dim sql As String = $"INSERT INTO tbldn1(`don_vi_de_nghi_cnhq_vn`, `don_vi_de_nghi_cnhq_en`, `ma_so_dn`, `dia_chi_dang_ky_kinh_doanh`, `email_nhan_hoa_don`) 
        VALUES('{TextEdit1.Text}','{TextEdit2.Text}','{TextEdit3.Text}','{TextEdit4.Text}','{TextEdit5.Text}')"
        Debug.Print(sql)
        MyUpdateData(sql)
        ReturnValue = MyGetOneValue("SELECT id FROM tbldn1 ORDER BY id DESC LIMIT 1").ToString
        Me.Close()
    End Sub
End Class