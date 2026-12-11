Public Class frmViewDocx
    Private Sub frmViewDocx_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ViewDocx.LoadDocument(DocxFilePath)
    End Sub
End Class