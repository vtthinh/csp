Imports DevExpress.XtraEditors.Controls

Public Class frmTTBS

    Private Sub frmTTBS_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        TextBox1.Text = ThongTinBoSung
        MyDataTableToCheckedCombobox(CheckedComboBoxEdit1, "SELECT ttbs FROM tblttbs ORDER BY ttbs")
    End Sub

    Private Sub CheckedComboBoxEdit1_EditValueChanged(sender As Object, e As EventArgs) Handles CheckedComboBoxEdit1.EditValueChanged

    End Sub

    Private Sub CheckedComboBoxEdit1_Closed(sender As Object, e As ClosedEventArgs) Handles CheckedComboBoxEdit1.Closed
        TextBox1.Text = ""
        For i As Integer = 0 To CheckedComboBoxEdit1.Properties.Items.Count - 1
            If CheckedComboBoxEdit1.Properties.Items(i).CheckState = CheckState.Checked Then
                If TextBox1.Text = "" Then
                    TextBox1.Text = CheckedComboBoxEdit1.Properties.Items(i).ToString
                Else
                    TextBox1.Text += vbCrLf + CheckedComboBoxEdit1.Properties.Items(i).ToString
                End If
            End If
        Next
    End Sub

    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        Dim sql As String = $"UPDATE tblcnhq SET thong_tin_bo_sung='{TextBox1.Text}',last_edit='{hoten}' WHERE id = {sogcn}"
        MyUpdateData(sql)
        NeedReload = True
        Me.Close()
    End Sub
End Class