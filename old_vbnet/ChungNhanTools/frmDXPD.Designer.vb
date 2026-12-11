<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmDXPD
    Inherits DevExpress.XtraEditors.XtraForm

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmDXPD))
        Me.RichWord = New DevExpress.XtraRichEdit.RichEditControl()
        Me.ExportPdf = New DevExpress.XtraEditors.SimpleButton()
        Me.ExportWord = New DevExpress.XtraEditors.SimpleButton()
        Me.SuspendLayout()
        '
        'RichWord
        '
        Me.RichWord.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.RichWord.Location = New System.Drawing.Point(12, 46)
        Me.RichWord.Name = "RichWord"
        Me.RichWord.Size = New System.Drawing.Size(1051, 660)
        Me.RichWord.TabIndex = 0
        Me.RichWord.Text = "RichEditControl1"
        '
        'ExportPdf
        '
        Me.ExportPdf.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.ExportPdf.ImageOptions.Image = CType(resources.GetObject("btChuyenTDTT.ImageOptions.Image"), System.Drawing.Image)
        Me.ExportPdf.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.ExportPdf.Location = New System.Drawing.Point(12, 1)
        Me.ExportPdf.Name = "ExportPdf"
        Me.ExportPdf.Size = New System.Drawing.Size(100, 39)
        Me.ExportPdf.TabIndex = 26
        Me.ExportPdf.Text = "Xuất ra Pdf"
        '
        'ExportWord
        '
        Me.ExportWord.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.ExportWord.ImageOptions.Image = CType(resources.GetObject("SimpleButton1.ImageOptions.Image"), System.Drawing.Image)
        Me.ExportWord.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.ExportWord.Location = New System.Drawing.Point(118, 1)
        Me.ExportWord.Name = "ExportWord"
        Me.ExportWord.Size = New System.Drawing.Size(100, 39)
        Me.ExportWord.TabIndex = 27
        Me.ExportWord.Text = "Xuất ra Word"
        '
        'frmDXPD
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1075, 718)
        Me.Controls.Add(Me.ExportWord)
        Me.Controls.Add(Me.ExportPdf)
        Me.Controls.Add(Me.RichWord)
        Me.Name = "frmDXPD"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "frmDXPD"
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents RichWord As DevExpress.XtraRichEdit.RichEditControl
    Friend WithEvents ExportPdf As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents ExportWord As DevExpress.XtraEditors.SimpleButton
End Class
