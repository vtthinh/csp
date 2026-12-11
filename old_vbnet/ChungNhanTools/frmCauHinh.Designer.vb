<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmCauHinh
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
        Me.GroupControl1 = New DevExpress.XtraEditors.GroupControl()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.txtChucdanhTbp = New System.Windows.Forms.TextBox()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.txtChucdanhGcn = New System.Windows.Forms.TextBox()
        Me.cbLdtt = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.CheckEdit1 = New DevExpress.XtraEditors.CheckEdit()
        Me.GroupControl2 = New DevExpress.XtraEditors.GroupControl()
        Me.CheckEdit2 = New DevExpress.XtraEditors.CheckEdit()
        CType(Me.GroupControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl1.SuspendLayout()
        CType(Me.cbLdtt.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.CheckEdit1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl2.SuspendLayout()
        CType(Me.CheckEdit2.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GroupControl1
        '
        Me.GroupControl1.Controls.Add(Me.LabelControl1)
        Me.GroupControl1.Controls.Add(Me.txtChucdanhTbp)
        Me.GroupControl1.Controls.Add(Me.LabelControl3)
        Me.GroupControl1.Controls.Add(Me.txtChucdanhGcn)
        Me.GroupControl1.Controls.Add(Me.cbLdtt)
        Me.GroupControl1.Controls.Add(Me.LabelControl2)
        Me.GroupControl1.Location = New System.Drawing.Point(12, 9)
        Me.GroupControl1.Name = "GroupControl1"
        Me.GroupControl1.Size = New System.Drawing.Size(307, 189)
        Me.GroupControl1.TabIndex = 29
        Me.GroupControl1.Text = "Thông tin người ký"
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(13, 150)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(117, 13)
        Me.LabelControl1.TabIndex = 31
        Me.LabelControl1.Text = "Chức danh người ký TBP"
        '
        'txtChucdanhTbp
        '
        Me.txtChucdanhTbp.Location = New System.Drawing.Point(139, 131)
        Me.txtChucdanhTbp.Multiline = True
        Me.txtChucdanhTbp.Name = "txtChucdanhTbp"
        Me.txtChucdanhTbp.Size = New System.Drawing.Size(151, 47)
        Me.txtChucdanhTbp.TabIndex = 30
        Me.txtChucdanhTbp.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(13, 84)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(120, 13)
        Me.LabelControl3.TabIndex = 29
        Me.LabelControl3.Text = "Chức danh người ký GCN"
        '
        'txtChucdanhGcn
        '
        Me.txtChucdanhGcn.Location = New System.Drawing.Point(139, 58)
        Me.txtChucdanhGcn.Multiline = True
        Me.txtChucdanhGcn.Name = "txtChucdanhGcn"
        Me.txtChucdanhGcn.Size = New System.Drawing.Size(151, 67)
        Me.txtChucdanhGcn.TabIndex = 28
        Me.txtChucdanhGcn.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'cbLdtt
        '
        Me.cbLdtt.Location = New System.Drawing.Point(139, 32)
        Me.cbLdtt.Name = "cbLdtt"
        Me.cbLdtt.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbLdtt.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbLdtt.Size = New System.Drawing.Size(151, 20)
        Me.cbLdtt.TabIndex = 27
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(13, 35)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(110, 13)
        Me.LabelControl2.TabIndex = 26
        Me.LabelControl2.Text = "Lãnh đạo Trung tâm ký"
        '
        'CheckEdit1
        '
        Me.CheckEdit1.Location = New System.Drawing.Point(14, 32)
        Me.CheckEdit1.Name = "CheckEdit1"
        Me.CheckEdit1.Properties.Caption = "Hiển thị cả phiên bản cũ"
        Me.CheckEdit1.Size = New System.Drawing.Size(174, 20)
        Me.CheckEdit1.TabIndex = 30
        '
        'GroupControl2
        '
        Me.GroupControl2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupControl2.Controls.Add(Me.CheckEdit2)
        Me.GroupControl2.Controls.Add(Me.CheckEdit1)
        Me.GroupControl2.Location = New System.Drawing.Point(325, 9)
        Me.GroupControl2.Name = "GroupControl2"
        Me.GroupControl2.Size = New System.Drawing.Size(265, 189)
        Me.GroupControl2.TabIndex = 31
        Me.GroupControl2.Text = "Cài đặt"
        '
        'CheckEdit2
        '
        Me.CheckEdit2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.CheckEdit2.Location = New System.Drawing.Point(14, 58)
        Me.CheckEdit2.Name = "CheckEdit2"
        Me.CheckEdit2.Properties.Caption = "Không hiển thị form Cấu hình mỗi khi khởi động"
        Me.CheckEdit2.Size = New System.Drawing.Size(246, 20)
        Me.CheckEdit2.TabIndex = 31
        '
        'frmCauHinh
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(602, 212)
        Me.Controls.Add(Me.GroupControl2)
        Me.Controls.Add(Me.GroupControl1)
        Me.MaximizeBox = False
        Me.Name = "frmCauHinh"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Cấu hình"
        CType(Me.GroupControl1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl1.ResumeLayout(False)
        Me.GroupControl1.PerformLayout()
        CType(Me.cbLdtt.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.CheckEdit1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl2.ResumeLayout(False)
        CType(Me.CheckEdit2.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents GroupControl1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtChucdanhGcn As TextBox
    Friend WithEvents cbLdtt As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtChucdanhTbp As TextBox
    Friend WithEvents CheckEdit1 As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents GroupControl2 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents CheckEdit2 As DevExpress.XtraEditors.CheckEdit
End Class
