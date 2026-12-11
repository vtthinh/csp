Public Class frmCombo
    Private Sub BtUpdateCombo_Click(sender As Object, e As EventArgs) Handles BtUpdateCombo.Click
        Select Case cbHinhThuc.Text
            Case "Combo toàn phần"
                MyUpdateData($"UPDATE tblcnhq SET hinhthuc='{cbHinhThuc.Text}',cap_tbp = 0 WHERE so_ho_so='{sohoso}'")
            Case Else
                MyUpdateData($"UPDATE tblcnhq SET hinhthuc='{cbHinhThuc.Text}' WHERE so_ho_so='{sohoso}'")
        End Select

        Me.Close()
    End Sub
End Class