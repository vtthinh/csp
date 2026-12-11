Public Class ucCard
    Inherits UserControl

    Public Property Title1 As String = ""
    Public Property Title2 As String = ""
    Public Property Value As String = "0"
    Public Property CardColor As Color = Color.FromArgb(0, 122, 204)
    Public Property IconImage As Image

    Private _hover As Boolean = False

    Public Event CardClick(sender As Object, e As EventArgs)

    Public Sub New()
        Me.DoubleBuffered = True
        Me.Size = New Size(250, 100)
        Me.Cursor = Cursors.Hand
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        _hover = True
        Me.Invalidate()
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        _hover = False
        Me.Invalidate()
    End Sub

    Protected Overrides Sub OnClick(e As EventArgs)
        RaiseEvent CardClick(Me, e)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)

        Dim g = e.Graphics
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        g.TextRenderingHint = Drawing.Text.TextRenderingHint.ClearTypeGridFit
        Dim rect As New Rectangle(0, 0, Me.Width - 1, Me.Height - 1)
        Dim radius As Integer = 30

        ' Bo góc
        Dim path As New Drawing2D.GraphicsPath()
        path.AddArc(rect.X, rect.Y, radius, radius, 180, 90)
        path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90)
        path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90)
        path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90)
        path.CloseAllFigures()

        ' Màu hover
        Dim baseColor = If(_hover, ControlPaint.Light(CardColor), CardColor)

        Using brush As New Drawing2D.LinearGradientBrush(rect, baseColor, ControlPaint.Light(baseColor), 45)
            g.FillPath(brush, path)
        End Using

        ' Shadow nhẹ
        If _hover Then
            Using pen As New Pen(Color.FromArgb(60, Color.Black), 2)
                g.DrawPath(pen, path)
            End Using
        End If

        ' ===== 🎯 CĂN ICON + VALUE NGANG HÀNG =====
        Dim padding As Integer = 15
        Dim iconSize As Integer = 40

        Using fValue As New Font("Segoe UI", 20, FontStyle.Bold)

            Dim sizeVal = g.MeasureString(Value, fValue)

            ' Chiều cao hàng trên
            Dim rowHeight As Integer = CInt(Math.Max(iconSize, sizeVal.Height))

            Dim yTop As Integer = 10

            ' Căn giữa theo hàng
            Dim iconY As Integer = yTop + (rowHeight - iconSize) \ 2
            Dim valueY As Integer = CInt(yTop + (rowHeight - CInt(sizeVal.Height)) \ 2)

            ' Icon
            If IconImage IsNot Nothing Then
                g.DrawImage(IconImage, padding, iconY, iconSize, iconSize)
            End If

            ' Value (bên phải)
            g.DrawString(Value, fValue, Brushes.White, Me.Width - sizeVal.Width - padding, valueY)

        End Using
        ' ==========================================

        ' Title (giữ nguyên)
        Using fTitle1 As New Font("Segoe UI", 15, FontStyle.Bold)
            g.DrawString(Title1, fTitle1, Brushes.White, padding, Me.Height - 52)
        End Using

        Using fTitle2 As New Font("Segoe UI", 12, FontStyle.Regular)
            g.DrawString(Title2, fTitle2, Brushes.White, padding, Me.Height - 28)
        End Using
    End Sub

    Public Sub AnimateValue(target As Integer)
        If target <= 0 Then
            Me.Value = "0"
            Me.Invalidate()
            Exit Sub
        End If
        Dim current As Integer = 0
        Dim stepValue As Integer = Math.Max(1, target \ 30)
        Dim t As New Timer()
        t.Interval = 20
        AddHandler t.Tick, Sub()
                               current += stepValue
                               If current >= target Then
                                   current = target
                                   t.Stop()
                               End If
                               Me.Value = current.ToString()
                               Me.Invalidate()
                           End Sub
        t.Start()
    End Sub
End Class