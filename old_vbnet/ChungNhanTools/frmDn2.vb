Public Class frmDn2
    Private Sub frmDn2_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        TextEdit5.Text = MyGetOneValue($"SELECT don_vi_de_nghi_cnhq_vn FROM tbldn1 WHERE id={idDN1}").ToString
    End Sub

    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        If TextEdit1.Text = "" Then
            TextEdit1.Focus()
            Exit Sub
        End If
        Dim sql As String = $"INSERT INTO tbldn2(`id1`, `ten_don_vi_bao_phi`, `ma_so_dn_bao_phi`, `dia_chi_dkkd_don_vi_bao_phi`, `email_dvbp`) 
        VALUES('{idDN1}','{TextEdit1.Text}','{TextEdit2.Text}','{TextEdit3.Text}','{TextEdit4.Text}')"
        Debug.Print(sql)
        MyUpdateData(sql)

        Me.Close()
    End Sub
End Class