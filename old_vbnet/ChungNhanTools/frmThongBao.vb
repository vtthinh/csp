Public Class frmThongBao

    Private _loi As String ' 👉 biến cấp class

    Public Sub New(loi As String)
        InitializeComponent() ' ⚠️ luôn cần dòng này với Form

        _loi = loi
        Me.DoubleBuffered = True
        Me.Cursor = Cursors.Hand
    End Sub

    Private Sub frmThongBao_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        RichTextBox1.Text = _loi
    End Sub

End Class