Imports System.ComponentModel
Imports System.Security.Cryptography.X509Certificates
Imports DevExpress.XtraPdfViewer
Imports DevExpress.Pdf

Public Class frmPdfViewer

    Private Sub frmPdfViewer_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.Top = 0
        Me.Height = frmMain.Height
    End Sub

    Private Sub frmPdfViewer_Closing(sender As Object, e As CancelEventArgs) Handles Me.Closing
        Try
            PdfViewer1.CloseDocument()
        Catch ex As Exception

        End Try
    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        MyDataTableToListBox(ListBoxControl1, $"SELECT so_gcn FROM tblcnhq WHERE so_ho_so='{sohoso}' ORDER BY so_gcn")
        If ListBoxControl1.ItemCount > 0 Then
            ListBoxControl1_DoubleClick(Nothing, Nothing)
        End If
    End Sub

    Private Sub PdfViewer1_Load(sender As Object, e As EventArgs) Handles PdfViewer1.Load

    End Sub

    Private Sub ListBoxControl1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ListBoxControl1.SelectedIndexChanged

    End Sub

    Private Sub ListBoxControl1_DoubleClick(sender As Object, e As EventArgs) Handles ListBoxControl1.DoubleClick
        PdfPathToView = ""
        Dim frm = New frmExportGcn(ListBoxControl1.SelectedItem.ToString)
        frm.ShowDialog()

        If PdfPathToView <> "" Then
            ' Chọn file PDF cần mở
            Dim pdfPath As String = PdfPathToView
            Me.Text = pdfPath
            ' Kiểm tra nếu file tồn tại
            If System.IO.File.Exists(pdfPath) Then
                PdfViewer1.LoadDocument(pdfPath) ' Hiển thị PDF
            End If
        End If
    End Sub
End Class
