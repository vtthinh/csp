Public Class MaterialButton
    Inherits Control

    Private _borderRadius As Integer = 15
    Private _bgColor As Color = Color.FromArgb(33, 150, 243)
    Private _hoverColor As Color = Color.FromArgb(30, 136, 229)
    Private _clickColor As Color = Color.FromArgb(25, 118, 210)
    Private _borderColor As Color = Color.Transparent
    Private _textColor As Color = Color.Black

    Private _icon As Image = Nothing
    Private _iconSize As Size = New Size(25, 25)

    Private _isHover As Boolean = False
    Private _isPressed As Boolean = False

    Public Sub New()
        Me.DoubleBuffered = True
        Me.Size = New Size(160, 40)
        Me.Font = New Font("Segoe UI", 10, FontStyle.Bold)
        Me.Cursor = Cursors.Hand
    End Sub

    ' ===== PROPERTIES =====
    Public Property BorderRadius As Integer
        Get
            Return _borderRadius
        End Get
        Set(value As Integer)
            _borderRadius = value
            Me.Invalidate()
        End Set
    End Property

    Public Property ButtonColor As Color
        Get
            Return _bgColor
        End Get
        Set(value As Color)
            _bgColor = value
            Me.Invalidate()
        End Set
    End Property

    Public Property HoverColor As Color
        Get
            Return _hoverColor
        End Get
        Set(value As Color)
            _hoverColor = value
        End Set
    End Property

    Public Property ClickColor As Color
        Get
            Return _clickColor
        End Get
        Set(value As Color)
            _clickColor = value
        End Set
    End Property

    Public Property BorderColor As Color
        Get
            Return _borderColor
        End Get
        Set(value As Color)
            _borderColor = value
            Me.Invalidate()
        End Set
    End Property

    Public Property TextColor As Color
        Get
            Return _textColor
        End Get
        Set(value As Color)
            _textColor = value
            Me.Invalidate()
        End Set
    End Property

    Public Property Icon As Image
        Get
            Return _icon
        End Get
        Set(value As Image)
            _icon = value
            Me.Invalidate()
        End Set
    End Property

    Public Property IconSize As Size
        Get
            Return _iconSize
        End Get
        Set(value As Size)
            _iconSize = value
            Me.Invalidate()
        End Set
    End Property

    ' ===== DRAW =====
    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)

        Dim g = e.Graphics
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        g.TextRenderingHint = Drawing.Text.TextRenderingHint.ClearTypeGridFit

        Dim rect As New Rectangle(0, 0, Me.Width - 1, Me.Height - 1)
        Dim path = GetRoundedPath(rect, _borderRadius)

        ' ===== Chọn màu theo trạng thái =====
        Dim drawColor As Color = _bgColor

        If Not Me.Enabled Then
            drawColor = Color.Gray
        ElseIf _isPressed Then
            drawColor = _clickColor
        ElseIf _isHover Then
            drawColor = _hoverColor
        End If

        ' ===== Background =====
        Using br As New SolidBrush(drawColor)
            g.FillPath(br, path)
        End Using

        ' ===== Border =====
        If _borderColor <> Color.Transparent Then
            Using pen As New Pen(_borderColor, 1)
                g.DrawPath(pen, path)
            End Using
        End If

        ' ===== ICON + TEXT (CENTER BLOCK) =====
        Dim spacing As Integer = 8

        ' Đo text
        Dim textSize As SizeF = g.MeasureString(Me.Text, Me.Font)

        Dim totalWidth As Integer

        If _icon IsNot Nothing Then
            totalWidth = _iconSize.Width + spacing + CInt(textSize.Width)
        Else
            totalWidth = CInt(textSize.Width)
        End If

        ' Điểm bắt đầu để center
        Dim startX As Integer = (Me.Width - totalWidth) \ 2

        ' ===== Draw Icon =====
        If _icon IsNot Nothing Then
            Dim iconY As Integer = (Me.Height - _iconSize.Height) \ 2
            g.DrawImage(_icon, startX, iconY, _iconSize.Width, _iconSize.Height)

            startX += _iconSize.Width + spacing
        End If

        ' ===== Draw Text =====
        Using br As New SolidBrush(_textColor)
            Dim textY As Integer = CInt((Me.Height - CInt(textSize.Height)) \ 2)
            g.DrawString(Me.Text, Me.Font, br, startX, textY)
        End Using

    End Sub

    Private Function GetRoundedPath(rect As Rectangle, radius As Integer) As Drawing2D.GraphicsPath
        Dim path As New Drawing2D.GraphicsPath()
        Dim d = radius * 2

        path.AddArc(rect.X, rect.Y, d, d, 180, 90)
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90)
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90)
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90)
        path.CloseFigure()

        Return path
    End Function

    ' ===== EVENTS =====
    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        _isHover = True
        Me.Invalidate()
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        _isHover = False
        _isPressed = False
        Me.Invalidate()
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        _isPressed = True
        Me.Invalidate()
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        _isPressed = False
        Me.Invalidate()
    End Sub

End Class