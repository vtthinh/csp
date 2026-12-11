<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmViewDocx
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
        Me.ViewDocx = New DevExpress.XtraRichEdit.RichEditControl()
        Me.SuspendLayout()
        '
        'ViewDocx
        '
        Me.ViewDocx.Dock = System.Windows.Forms.DockStyle.Fill
        Me.ViewDocx.Location = New System.Drawing.Point(0, 0)
        Me.ViewDocx.Name = "ViewDocx"
        Me.ViewDocx.Size = New System.Drawing.Size(1092, 826)
        Me.ViewDocx.TabIndex = 0
        Me.ViewDocx.Text = "RichEditControl1"
        '
        'frmViewDocx
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1092, 826)
        Me.Controls.Add(Me.ViewDocx)
        Me.Name = "frmViewDocx"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "frmViewDocx"
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents ViewDocx As DevExpress.XtraRichEdit.RichEditControl
End Class
