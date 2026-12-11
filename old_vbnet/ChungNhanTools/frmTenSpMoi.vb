Public Class frmTenSpMoi

    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        If TextEdit1.Text = "" Then
            TextEdit1.Focus()
            Exit Sub
        End If
        If MyCheckDataExists($"SELECT ten_san_pham_vn FROM tbltensp WHERE ten_san_pham_vn = UCASE('{TextEdit1.Text.Trim}')") = False Then
            Dim sql As String = $"INSERT INTO tbltensp(ten_san_pham_vn) VALUES('{TextEdit1.Text.Trim}')"
            MyUpdateData(sql)
            ReturnValue = MyGetOneValue("SELECT CONCAT(id,';',ten_san_pham_vn) FROM tbltensp ORDER BY id DESC LIMIT 1").ToString
        Else
            MsgBox("Sản phầm này đã tồn tại!", vbInformation)
        End If
        Me.Close()
    End Sub
End Class