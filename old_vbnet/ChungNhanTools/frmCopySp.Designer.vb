<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmCopySp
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
        Me.TextEdit1 = New DevExpress.XtraEditors.TextEdit()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.lblKyHieu = New DevExpress.XtraEditors.LabelControl()
        Me.btCopy = New ChungNhanTools.MaterialButton()
        CType(Me.TextEdit1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'TextEdit1
        '
        Me.TextEdit1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.TextEdit1.Location = New System.Drawing.Point(12, 70)
        Me.TextEdit1.Name = "TextEdit1"
        Me.TextEdit1.Size = New System.Drawing.Size(612, 20)
        Me.TextEdit1.TabIndex = 0
        '
        'LabelControl1
        '
        Me.LabelControl1.Appearance.Font = New System.Drawing.Font("Tahoma", 9.75!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelControl1.Appearance.Options.UseFont = True
        Me.LabelControl1.Location = New System.Drawing.Point(12, 48)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(443, 16)
        Me.LabelControl1.TabIndex = 1
        Me.LabelControl1.Text = "Nhập ký hiệu sản phẩm (phân cách bởi dấu ; nếu muốn Copy thành nhiều SP)"
        '
        'LabelControl2
        '
        Me.LabelControl2.Appearance.Font = New System.Drawing.Font("Tahoma", 9.75!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelControl2.Appearance.Options.UseFont = True
        Me.LabelControl2.Location = New System.Drawing.Point(12, 26)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(194, 16)
        Me.LabelControl2.TabIndex = 2
        Me.LabelControl2.Text = "Bạn đang sao chép SP có Ký hiệu:"
        '
        'lblKyHieu
        '
        Me.lblKyHieu.Appearance.Font = New System.Drawing.Font("Tahoma", 9.75!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblKyHieu.Appearance.Options.UseFont = True
        Me.lblKyHieu.Location = New System.Drawing.Point(212, 26)
        Me.lblKyHieu.Name = "lblKyHieu"
        Me.lblKyHieu.Size = New System.Drawing.Size(46, 16)
        Me.lblKyHieu.TabIndex = 3
        Me.lblKyHieu.Text = "Ký hiệu:"
        '
        'btCopy
        '
        Me.btCopy.BorderColor = System.Drawing.Color.Transparent
        Me.btCopy.BorderRadius = 18
        Me.btCopy.ButtonColor = System.Drawing.Color.FromArgb(CType(CType(33, Byte), Integer), CType(CType(150, Byte), Integer), CType(CType(243, Byte), Integer))
        Me.btCopy.ClickColor = System.Drawing.Color.FromArgb(CType(CType(25, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(210, Byte), Integer))
        Me.btCopy.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btCopy.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.btCopy.HoverColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(136, Byte), Integer), CType(CType(229, Byte), Integer))
        Me.btCopy.Icon = Global.ChungNhanTools.My.Resources.Resources.icons8_copy_48
        Me.btCopy.IconSize = New System.Drawing.Size(20, 20)
        Me.btCopy.Location = New System.Drawing.Point(238, 114)
        Me.btCopy.Name = "btCopy"
        Me.btCopy.Size = New System.Drawing.Size(160, 45)
        Me.btCopy.TabIndex = 4
        Me.btCopy.Text = "Copy"
        Me.btCopy.TextColor = System.Drawing.Color.White
        '
        'frmCopySp
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(636, 184)
        Me.Controls.Add(Me.btCopy)
        Me.Controls.Add(Me.lblKyHieu)
        Me.Controls.Add(Me.LabelControl2)
        Me.Controls.Add(Me.LabelControl1)
        Me.Controls.Add(Me.TextEdit1)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmCopySp"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Copy"
        CType(Me.TextEdit1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents TextEdit1 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblKyHieu As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btCopy As MaterialButton
End Class
