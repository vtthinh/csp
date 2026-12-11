Imports QRCoder
Imports System.Threading.Tasks

Module modQRCoder
    Public Function CreateQRCode(ByVal SoGcn As String, Optional ByVal tenfile As String = "") As String
        If tenfile = "" Then tenfile = SoGcn

        ' Tạo QR
        Dim generator As New QRCodeGenerator()
        Dim data As QRCodeData = generator.CreateQrCode(SoGcn, QRCodeGenerator.ECCLevel.H)
        Dim qrCode As New QRCoder.QRCode(data)

        Dim ppm As Integer = 20 ' Mỗi module bao nhiêu pixel
        Dim qrImage As Bitmap = qrCode.GetGraphic(ppm, Color.Black, Color.White, True)

        ' --- Thêm logo giữa ---
        Dim logopath As String = System.IO.Path.Combine(Application.StartupPath, "tqc.png")
        If IO.File.Exists(logopath) Then
            Using logo As New Bitmap(logopath)
                Dim overlayW As Integer = qrImage.Width \ 5
                Dim overlayH As Integer = qrImage.Height \ 5
                Using logoResized As New Bitmap(logo, New Size(overlayW, overlayH))
                    Using g2 As Graphics = Graphics.FromImage(qrImage)
                        Dim x As Integer = (qrImage.Width - overlayW) \ 2
                        Dim y As Integer = (qrImage.Height - overlayH) \ 2
                        g2.DrawImage(logoResized, x, y, overlayW, overlayH)
                    End Using
                End Using
            End Using
        End If

        ' Lưu file
        Dim qrpath As String = System.IO.Path.Combine(Application.StartupPath, "QRCode")
        CreateFolder(qrpath)

        qrpath = System.IO.Path.Combine(qrpath, $"QRCode_{tenfile}.png")
        qrImage.Save(qrpath, Imaging.ImageFormat.Png)

        Return qrpath
    End Function

    Public Function CreateQRCodeTron(ByVal sohs As String, Optional ByVal tenfile As String = "") As String
        Dim qrText As String = $"https://hoso-cnhq.tqc.gov.vn?id={sohs}"
        If sohs.Substring(0, 5) = "https" Then
            qrText = sohs
        End If
        'Dim qrText As String = GenerateQRUrl(SoGcn)
        Dim logo As Bitmap = New Bitmap(Application.StartupPath + "\tqc.jpg")
        If tenfile = "" Then tenfile = sogcn
        Dim qrpath As String = $"{RootFolder}\QRCode"
        If Not IO.Directory.Exists(qrpath) Then IO.Directory.CreateDirectory(qrpath)
        qrpath += $"\QR-HS-{tenfile}.png"

        Dim generator As New QRCodeGenerator()
        Dim data As QRCodeData = generator.CreateQrCode(qrText, QRCodeGenerator.ECCLevel.H)
        Dim modules = data.ModuleMatrix

        'Tìm vùng thực sự có module để cắt bớt quiet zone
        Dim minRow As Integer = modules.Count
        Dim minCol As Integer = modules(0).Count
        Dim maxRow As Integer = 0
        Dim maxCol As Integer = 0

        For r = 0 To modules.Count - 1
            For c = 0 To modules(r).Count - 1
                If modules(r)(c) Then
                    If r < minRow Then minRow = r
                    If c < minCol Then minCol = c
                    If r > maxRow Then maxRow = r
                    If c > maxCol Then maxCol = c
                End If
            Next
        Next

        ' thêm lại 1-2 modules trắng xung quanh cho dễ quét
        Dim pad As Integer = 1
        minRow = Math.Max(0, minRow - pad)
        minCol = Math.Max(0, minCol - pad)
        maxRow = Math.Min(modules.Count - 1, maxRow + pad)
        maxCol = Math.Min(modules(0).Count - 1, maxCol + pad)

        Dim usedRows = maxRow - minRow + 1
        Dim usedCols = maxCol - minCol + 1

        Dim moduleSize As Integer = 20
        Dim size = usedRows * moduleSize
        Dim bmp As New Bitmap(size, size)

        Using g As Graphics = Graphics.FromImage(bmp)
            g.Clear(Color.White)
            For r = minRow To maxRow
                For c = minCol To maxCol
                    If modules(r)(c) Then
                        Dim x = (c - minCol) * moduleSize
                        Dim y = (r - minRow) * moduleSize
                        g.FillEllipse(Brushes.Black, x, y, moduleSize, moduleSize)
                    End If
                Next
            Next

            ' Chèn logo như cũ
            Dim overlayW As Integer = size \ 5
            Dim overlayH As Integer = size \ 5
            Dim logoResized As New Bitmap(logo, New Size(overlayW, overlayH))
            Dim xLogo As Integer = (size - overlayW) \ 2
            Dim yLogo As Integer = (size - overlayH) \ 2
            g.DrawImage(logoResized, xLogo, yLogo, overlayW, overlayH)
        End Using

        bmp.Save(qrpath, Imaging.ImageFormat.Png)
        Return qrpath
        Try

        Catch ex As Exception
            MsgBox(ex.Message)
            Return ""
        End Try
    End Function

    Public Async Function CreateQRCodeTronAsync(ByVal SoGcn As String, Optional ByVal tenfile As String = "") As Task(Of String)
        Try
            Dim qrText As String = Await GcnApiHelper.GetEncryptedQueryAsync(SoGcn)
            'Dim qrText As String = GenerateQRUrl(SoGcn)
            Dim logo As Bitmap = New Bitmap(Application.StartupPath + "\tqc.jpg")
            If tenfile = "" Then tenfile = SoGcn
            Dim qrpath As String = $"{RootFolder}\QRCode"
            CreateFolder(qrpath)
            If Not IO.Directory.Exists(qrpath) Then IO.Directory.CreateDirectory(qrpath)
            qrpath += $"\QR-GCN-{tenfile}.png"

            Dim generator As New QRCodeGenerator()
            Dim data As QRCodeData = generator.CreateQrCode(qrText, QRCodeGenerator.ECCLevel.H)
            Dim modules = data.ModuleMatrix

            'Tìm vùng thực sự có module để cắt bớt quiet zone
            Dim minRow As Integer = modules.Count
            Dim minCol As Integer = modules(0).Count
            Dim maxRow As Integer = 0
            Dim maxCol As Integer = 0

            For r = 0 To modules.Count - 1
                For c = 0 To modules(r).Count - 1
                    If modules(r)(c) Then
                        If r < minRow Then minRow = r
                        If c < minCol Then minCol = c
                        If r > maxRow Then maxRow = r
                        If c > maxCol Then maxCol = c
                    End If
                Next
            Next

            ' thêm lại 1-2 modules trắng xung quanh cho dễ quét
            Dim pad As Integer = 1
            minRow = Math.Max(0, minRow - pad)
            minCol = Math.Max(0, minCol - pad)
            maxRow = Math.Min(modules.Count - 1, maxRow + pad)
            maxCol = Math.Min(modules(0).Count - 1, maxCol + pad)

            Dim usedRows = maxRow - minRow + 1
            Dim usedCols = maxCol - minCol + 1

            Dim moduleSize As Integer = 20
            Dim size = usedRows * moduleSize
            Dim bmp As New Bitmap(size, size)

            Using g As Graphics = Graphics.FromImage(bmp)
                g.Clear(Color.White)
                For r = minRow To maxRow
                    For c = minCol To maxCol
                        If modules(r)(c) Then
                            Dim x = (c - minCol) * moduleSize
                            Dim y = (r - minRow) * moduleSize
                            g.FillEllipse(Brushes.Black, x, y, moduleSize, moduleSize)
                        End If
                    Next
                Next

                ' Chèn logo như cũ
                Dim overlayW As Integer = size \ 5
                Dim overlayH As Integer = size \ 5
                Dim logoResized As New Bitmap(logo, New Size(overlayW, overlayH))
                Dim xLogo As Integer = (size - overlayW) \ 2
                Dim yLogo As Integer = (size - overlayH) \ 2
                g.DrawImage(logoResized, xLogo, yLogo, overlayW, overlayH)
            End Using

            bmp.Save(qrpath, Imaging.ImageFormat.Png)
            Return qrpath
        Catch ex As Exception
            MsgBox(ex.Message)
            Return ""
        End Try
    End Function

End Module
