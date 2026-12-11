Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Math

Public Module modDrawLogo
    Public Function DrawLogo(Optional ByVal ma As String = "CODE") As String
        ' 1. Khởi tạo kích thước chuẩn
        Dim width As Integer = 500
        Dim height As Integer = 500
        Dim bmp As New Bitmap(width, height)

        Using g As Graphics = Graphics.FromImage(bmp)
            ' Bật chế độ khử răng cưa chất lượng cao nhất
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit

            ' Xóa nền trắng
            g.Clear(Color.White)

            ' Cấu hình cọ vẽ
            Dim blackBrush As New SolidBrush(Color.Black)
            ' Viền ngoài cùng mảnh 1px giống hệt ảnh mẫu
            Dim thinPen As New Pen(Color.Black, 1)

            ' 2. Vẽ đường viền khung ngoài (Border sát viền)
            g.DrawRectangle(thinPen, 10, 10, width - 21, height - 21)

            ' --- CÁC THÔNG SỐ TỶ LỆ CHUẨN ĐƯỢC ĐO TRỰC TIẾP TỪ ẢNH MẪU ---
            Dim CenterX As Single = 250.0F
            Dim CenterY As Single = 210.0F  ' Đẩy trọng tâm lên để chừa chỗ cho Text
            Dim OuterR As Single = 140.0F   ' Bán kính vòng ngoài
            Dim InnerR As Single = 88.0F    ' Bán kính vòng trong (chỉ áp dụng chữ C)
            Dim GapHalf As Single = 12.0F   ' Nửa độ rộng của rãnh hở giữa C và R

            ' ==========================================
            ' VẼ CHỮ C (NỬA BÊN TRÁI)
            ' ==========================================
            Dim pathC As New GraphicsPath()
            Dim angleOut As Single = CSng(Math.Asin(GapHalf / OuterR) * 180 / Math.PI)
            Dim angleIn As Single = CSng(Math.Asin(GapHalf / InnerR) * 180 / Math.PI)

            ' Cung trong (vẽ theo chiều kim đồng hồ từ dưới lên trên)
            pathC.AddArc(CenterX - InnerR, CenterY - InnerR, InnerR * 2, InnerR * 2, 90 + angleIn, 180 - 2 * angleIn)
            ' Cung ngoài (vẽ ngược chiều kim đồng hồ từ trên xuống dưới, SweepAngle âm)
            pathC.AddArc(CenterX - OuterR, CenterY - OuterR, OuterR * 2, OuterR * 2, 270 - angleOut, -(180 - 2 * angleOut))
            pathC.CloseFigure() ' Tự động nối các đầu mút tạo nét cắt ngang phẳng

            g.FillPath(blackBrush, pathC)

            ' ==========================================
            ' VẼ CHỮ R (NỬA BÊN PHẢI - KHỐI ĐẶC CÓ CHÂN CHÉO)
            ' ==========================================
            ' Toán học tính điểm giao cắt giữa chân chéo và vòng tròn ngoài
            Dim W As Single = InnerR - GapHalf
            Dim R_sq As Single = OuterR * OuterR
            Dim a_quad As Single = W * W + R_sq
            Dim b_quad As Single = -2 * OuterR * (W + OuterR)
            Dim c_quad As Single = R_sq
            Dim delta As Single = b_quad * b_quad - 4 * a_quad * c_quad

            ' Tọa độ t của phương trình giao điểm
            Dim t As Single = CSng((-b_quad - Math.Sqrt(delta)) / (2 * a_quad))

            Dim intersectU As Single = OuterR - W * t
            Dim intersectV As Single = OuterR - OuterR * t

            ' Góc giao cắt (để dừng nét vẽ vòng tròn chính xác tại mép chân R)
            Dim intersectAngle As Single = CSng(Math.Atan2(intersectV, intersectU) * 180 / Math.PI)

            Dim topGapAngle As Single = CSng(Math.Asin(GapHalf / OuterR) * 180 / Math.PI)
            Dim startAngle As Single = 270 + topGapAngle
            Dim sweepAngle As Single = (360 - startAngle) + intersectAngle

            Dim pathR As New GraphicsPath()
            ' 1. Cung ngoài cùng (Từ đỉnh chẻ dọc kéo xuống điểm giao cắt)
            pathR.AddArc(CenterX - OuterR, CenterY - OuterR, OuterR * 2, OuterR * 2, startAngle, sweepAngle)

            ' 2. Nét thẳng chéo mép ngoài của chân chữ R
            pathR.AddLine(CenterX + intersectU, CenterY + intersectV, CenterX + OuterR, CenterY + OuterR)

            ' 3. Đáy bằng phẳng của chân chữ R
            pathR.AddLine(CenterX + OuterR, CenterY + OuterR, CenterX + InnerR, CenterY + OuterR)

            ' 4. Nét vát chéo sâu vào trong trục dọc (đặc trưng của mẫu chuẩn)
            pathR.AddLine(CenterX + InnerR, CenterY + OuterR, CenterX + GapHalf, CenterY)

            ' 5. Kéo thẳng đứng lên đỉnh để đóng hình
            Dim topGapY As Single = CenterY - CSng(Math.Sqrt(OuterR * OuterR - GapHalf * GapHalf))
            pathR.AddLine(CenterX + GapHalf, CenterY, CenterX + GapHalf, topGapY)

            pathR.CloseFigure()
            g.FillPath(blackBrush, pathR)

            ' ==========================================
            ' VẼ CHỮ "TQC - CODE" BÊN DƯỚI
            ' ==========================================
            ' Font chữ Times New Roman, Bold, kích thước chuẩn
            Dim fontText As New Font("Times New Roman", 34, FontStyle.Bold)
            Dim stringFormat As New StringFormat()
            stringFormat.Alignment = StringAlignment.Center

            ' Vị trí Y=385 chừa khoảng cách hoàn hảo từ đuôi logo xuống chữ
            g.DrawString($"TQC - {ma}", fontText, blackBrush, New RectangleF(0, 385, width, 80), stringFormat)

            ' Dọn dẹp RAM
            fontText.Dispose()
            blackBrush.Dispose()
            thinPen.Dispose()
        End Using

        ' 4. Lưu ảnh
        Try
            If Not System.IO.Directory.Exists("C:\CNHQ") Then
                System.IO.Directory.CreateDirectory("C:\CNHQ")
            End If

            bmp.Save("C:\CNHQ\Logo_CR_Chuan.png", ImageFormat.Png)
            bmp.Dispose()
            Return "Tạo logo chuẩn thành công tại C:\CNHQ\Logo_CR_Chuan.png"
        Catch ex As Exception
            bmp.Dispose()
            Return "Lỗi khi lưu ảnh: " & ex.Message
        End Try
    End Function
End Module