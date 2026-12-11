<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmExport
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
        Me.btExport = New DevExpress.XtraEditors.SimpleButton()
        Me.TextBox1 = New System.Windows.Forms.TextBox()
        Me.SuspendLayout()
        '
        'btExport
        '
        Me.btExport.Location = New System.Drawing.Point(473, 237)
        Me.btExport.Name = "btExport"
        Me.btExport.Size = New System.Drawing.Size(158, 38)
        Me.btExport.TabIndex = 0
        Me.btExport.Text = "Xuất ra Excel"
        '
        'TextBox1
        '
        Me.TextBox1.Location = New System.Drawing.Point(12, 25)
        Me.TextBox1.Multiline = True
        Me.TextBox1.Name = "TextBox1"
        Me.TextBox1.Size = New System.Drawing.Size(619, 206)
        Me.TextBox1.TabIndex = 1
        Me.TextBox1.Text = "SELECT DISTINCT ten_don_vi_do_kiem_vn,ten_don_vi_do_kiem_en FROM `tbltn`"
        '
        'frmExport
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(643, 288)
        Me.Controls.Add(Me.TextBox1)
        Me.Controls.Add(Me.btExport)
        Me.MaximizeBox = False
        Me.Name = "frmExport"
        Me.Text = "Xuất ra Excel theo truy vấn"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents btExport As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents TextBox1 As TextBox
End Class
