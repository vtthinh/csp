Public Class frmExport
    Private Sub btExport_Click(sender As Object, e As EventArgs) Handles btExport.Click
        Dim sql As String = TextBox1.Text
        Dim filepath As String = Application.StartupPath + "\Export.xlsx"
        MyDatatableToExcelMultiSheet(filepath, {sql}, {"Data"})
    End Sub
End Class