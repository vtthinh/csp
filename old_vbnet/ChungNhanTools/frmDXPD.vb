Imports GemBox.Document
Imports GemBox.Document.Tables

Public Class frmDXPD
    Private Sub frmDXPD_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim sql As String = $"SELECT stt 'STT',so_ho_so 'Số hồ sơ', RIGHT(so_ho_so,2) 'Đơn bị tiếp nhận',so_thong_bao_nop_tien 'Số TBNT',
        so_gcn 'Số GCN',nguoi_xu_ly 'Người xử lý',nguoi_tham_dinh 'Người thẩm định','' AS 'Ghi chú' 
        FROM tblcnhq WHERE so_ho_so='{sohoso}' ORDER BY stt"
        Dim dt As DataTable = MyLoadDataTable(sql)

        document = DocumentModel.Load($"{RootFolder}\temps\pdxkd.docx")
        document.Content.Replace("{ngaydexuat}", $"ngày {Now.Day:00} tháng {Now.Month:00} năm {Now.Year}")
        document.Content.Replace("{nguoidexuat}", hoten)
        Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(0), Table)

        For i As Integer = 0 To dt.Rows.Count - 1
            Dim row As New TableRow(document)
            table.Rows.Add(row)
            For j As Integer = 0 To dt.Columns.Count - 1
                Select Case j
                    Case 0
                        AddOneCell(row, $"{dt.Rows(i).Item(j)}",,,, HorizontalAlignment.Center)
                    Case Else
                        AddOneCell(row, $"{dt.Rows(i).Item(j)}")
                End Select
            Next
        Next
        Dim output As String = $"{RootFolder}\pdxkd_tam.docx"
        document.Save(output)
        RichWord.LoadDocument(output)
    End Sub

    Private Sub ExportPdf_Click(sender As Object, e As EventArgs) Handles ExportPdf.Click
        Using sfd As New SaveFileDialog()
            sfd.Filter = "PDF (*.pdf)|*.pdf"
            sfd.DefaultExt = "pdf"
            sfd.FileName = "ĐXKD.pdf"

            If sfd.ShowDialog() = DialogResult.OK Then
                RichWord.ExportToPdf(sfd.FileName)
            End If
        End Using
    End Sub

    Private Sub ExportWord_Click(sender As Object, e As EventArgs) Handles ExportWord.Click
        Using sfd As New SaveFileDialog()
            sfd.Filter = "Word 2007 (*.docx)|*.docx"
            sfd.DefaultExt = "docx"
            sfd.FileName = "ĐXKD.docx"

            If sfd.ShowDialog() = DialogResult.OK Then
                RichWord.SaveDocument(sfd.FileName, DevExpress.XtraRichEdit.DocumentFormat.OpenXml)
            End If
        End Using
    End Sub
End Class