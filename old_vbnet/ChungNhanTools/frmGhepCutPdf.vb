Imports System.IO
Imports GemBox.Pdf
Imports GemBox.Pdf.Content

Public Class frmGhepCutPdf

    Private pdfFiles As List(Of String)

    Private Sub btnSelectFolder_Click(sender As Object, e As EventArgs) Handles btnSelectFolder.Click
        Using fbd As New FolderBrowserDialog()
            fbd.SelectedPath = GetFromReg("folder1")
            If fbd.ShowDialog() = DialogResult.OK Then
                txtFolder.Text = fbd.SelectedPath
                SaveToReg("folder1", fbd.SelectedPath)
                pdfFiles = Directory.GetFiles(fbd.SelectedPath, "*.pdf", SearchOption.AllDirectories) _
                                    .OrderBy(Function(f) f) _
                                    .ToList()

                lstLog.Items.Add($"Tìm thấy {pdfFiles.Count} file PDF")
            End If
        End Using
    End Sub

    Public Sub VeTextPdf(ByVal page As PdfPage, ByVal txt As String, ByVal x As Double, ByVal y As Double)
        Dim text As New PdfFormattedText()
        text.Font = New PdfFont("Times New Roman", 12)
        text.FontWeight = PdfFontWeight.Bold
        text.Clear()
        text.Append(txt)
        page.Content.DrawText(text, New PdfPoint(x, y))
        text.Clear()
    End Sub

    Private Sub btnRun_Click(sender As Object, e As EventArgs) Handles btnGhep.Click

        If pdfFiles Is Nothing OrElse pdfFiles.Count = 0 Then
            MessageBox.Show("Không có file PDF")
            Exit Sub
        End If

        Dim folderPath = txtFolder.Text
        Dim outputPath = Path.Combine(folderPath, Path.GetFileName(folderPath) + ".pdf")

        ' ===== 1. TẠO INDEX =====
        Dim indexDoc As New PdfDocument()
        Dim indexPage = indexDoc.Pages.Add()

        Dim x As Double = 120
        Dim y As Double = indexPage.Size.Height - 30
        Dim startPage As Integer = 1

        VeTextPdf(indexPage, $"Hồ sơ {Path.GetFileName(folderPath).Replace("-", "/")} gồm:", x, y)
        y -= 25
        Dim filePageMap As New List(Of Tuple(Of String, Integer, Integer))

        lstLog.Items.Add("Tạo index...")

        For Each file In pdfFiles
            Using doc = PdfDocument.Load(file)
                'Dim fileName = Path.GetFileName(file)
                Dim fileName = file.Replace(folderPath & "\", "")
                Dim pageCount = doc.Pages.Count

                filePageMap.Add(Tuple.Create(fileName, startPage, pageCount))
                VeTextPdf(indexPage, $"{fileName} ({pageCount} trang)", x, y)

                y -= 20
                startPage += pageCount

                lstLog.Items.Add(fileName)
            End Using
        Next


        Dim fontSize As Double = 12

        Dim logoPath As String = $"{Application.StartupPath}\tqc1.png"
        If FileExists(logoPath) = True Then
            Dim image = PdfImage.Load(logoPath)

            Dim logoWidth As Double = 80
            Dim logoHeight As Double = 80

            Dim marginLeft As Double = 20
            Dim marginTop As Double = 20

            x = marginLeft
            Dim yLogo As Double = indexPage.Size.Height - logoHeight - marginTop

            ' Vẽ logo
            indexPage.Content.DrawImage(image, New PdfPoint(x, yLogo), New PdfSize(logoWidth, logoHeight))
        End If
        Dim pageWidth = indexPage.Size.Width
        Dim text1 = "Người ký"
        Dim x1 = GetCenterX_ByLength(pageWidth, text1, fontSize)
        VeTextPdf(indexPage, text1, x1, y - 20)
        Dim text2 = hoten
        Dim x2 = GetCenterX_ByLength(pageWidth, text2, fontSize)
        VeTextPdf(indexPage, text2, x2, y - 120)

        ' ===== 2. MERGE =====
        lstLog.Items.Add("Đang ghép...")

        Dim finalDoc As New PdfDocument()

        ' Add index page
        finalDoc.Pages.AddClone(indexDoc.Pages(0))

        For Each file In pdfFiles
            Using doc = PdfDocument.Load(file)
                For Each p In doc.Pages
                    finalDoc.Pages.AddClone(p)
                Next
            End Using
        Next

        ' ===== GHI METADATA =====
        Dim meta As String = ""

        For Each item In filePageMap
            meta &= item.Item1 & "|" & item.Item2 & "|" & item.Item3 & ";"
        Next

        finalDoc.Info.Keywords = meta

        ' ===== SAVE =====
        finalDoc.Save(outputPath)
        lstLog.Items.Add("Đã ghép xong (có chứa các thông tin để tách khi cần)")
        finalDoc.Close()
        OpenFolder(folderPath)
    End Sub

    Private Function GetCenterX_ByLength(pageWidth As Double, text As String, fontSize As Double) As Double
        ' hệ số tinh chỉnh cho Times New Roman
        Dim factor As Double = 0.45

        ' nếu có chữ hoa nhiều thì tăng nhẹ
        Dim upperCount = text.Count(Function(c) Char.IsUpper(c))
        If upperCount > text.Length / 2 Then
            factor = 0.48
        End If

        Dim approxWidth = text.Length * fontSize * factor
        Return (pageWidth / 2) - (approxWidth / 2)
    End Function

    Private Sub btnTach_Click(sender As Object, e As EventArgs) Handles btnTach.Click
        CutAuto(txtFolder.Text)
    End Sub

    Private Sub CutAuto(pdfPath As String)

        Dim folder = Path.GetDirectoryName(pdfPath)
        Dim doc = PdfDocument.Load(pdfPath)
        Dim hsFolder As String = Path.GetFileName(pdfPath).Replace(".pdf", "")
        CreateFolder(Path.Combine(folder, hsFolder))
        Dim meta = doc.Info.Keywords

        If String.IsNullOrEmpty(meta) Then
            MessageBox.Show("File không có dữ liệu tách!")
            Exit Sub
        End If

        Dim items = meta.Split(";"c)

        For Each line In items
            If String.IsNullOrWhiteSpace(line) Then Continue For

            Dim parts = line.Split("|"c)

            Dim fileName = parts(0)
            Dim startPage = Integer.Parse(parts(1))
            Dim pageCount = Integer.Parse(parts(2))

            Dim newDoc As New PdfDocument()

            For i = 0 To pageCount - 1
                newDoc.Pages.AddClone(doc.Pages(startPage + i))
            Next

            'newDoc.Save(Path.Combine(folder, hsFolder, fileName))
            Dim savePath = Path.Combine(folder, hsFolder, fileName)

            Dim saveDir = Path.GetDirectoryName(savePath)

            If Directory.Exists(saveDir) = False Then
                Directory.CreateDirectory(saveDir)
            End If

            newDoc.Save(savePath)
        Next
        OpenFolder(Path.Combine(folder, hsFOlder))
    End Sub

    Private Sub btnChonFile_Click(sender As Object, e As EventArgs) Handles btnChonFile.Click
        Using fbd As New OpenFileDialog()
            If fbd.ShowDialog() = DialogResult.OK Then
                txtFolder.Text = fbd.FileName
            End If
        End Using
    End Sub
End Class