<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmTiepNhan_Phieu
    Inherits DevExpress.XtraEditors.XtraForm

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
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
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.ckcHSGom = New DevExpress.XtraEditors.CheckedListBoxControl()
        Me.btExportPhieuNhan = New System.Windows.Forms.Button()
        Me.FolderBrowserDialog = New System.Windows.Forms.FolderBrowserDialog()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.txtGhiChu = New System.Windows.Forms.TextBox()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.GC1 = New DevExpress.XtraEditors.GroupControl()
        Me.QrCode = New System.Windows.Forms.PictureBox()
        CType(Me.ckcHSGom, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GC1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GC1.SuspendLayout()
        CType(Me.QrCode, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'ckcHSGom
        '
        Me.ckcHSGom.CheckOnClick = True
        Me.ckcHSGom.Location = New System.Drawing.Point(18, 59)
        Me.ckcHSGom.Name = "ckcHSGom"
        Me.ckcHSGom.Size = New System.Drawing.Size(341, 168)
        Me.ckcHSGom.TabIndex = 0
        '
        'btExportPhieuNhan
        '
        Me.btExportPhieuNhan.Location = New System.Drawing.Point(278, 366)
        Me.btExportPhieuNhan.Name = "btExportPhieuNhan"
        Me.btExportPhieuNhan.Size = New System.Drawing.Size(123, 44)
        Me.btExportPhieuNhan.TabIndex = 3
        Me.btExportPhieuNhan.Text = "Xuất phiếu tiếp nhận"
        Me.btExportPhieuNhan.UseVisualStyleBackColor = True
        '
        'FolderBrowserDialog
        '
        Me.FolderBrowserDialog.RootFolder = System.Environment.SpecialFolder.MyComputer
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(18, 40)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(150, 13)
        Me.LabelControl2.TabIndex = 4
        Me.LabelControl2.Text = "Tick chọn các thành phần hồ sơ"
        '
        'txtGhiChu
        '
        Me.txtGhiChu.Location = New System.Drawing.Point(18, 254)
        Me.txtGhiChu.Multiline = True
        Me.txtGhiChu.Name = "txtGhiChu"
        Me.txtGhiChu.Size = New System.Drawing.Size(341, 68)
        Me.txtGhiChu.TabIndex = 5
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(18, 235)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(79, 13)
        Me.LabelControl3.TabIndex = 6
        Me.LabelControl3.Text = "Nội dung ghi chú"
        '
        'GC1
        '
        Me.GC1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GC1.Controls.Add(Me.QrCode)
        Me.GC1.Controls.Add(Me.LabelControl2)
        Me.GC1.Controls.Add(Me.LabelControl3)
        Me.GC1.Controls.Add(Me.ckcHSGom)
        Me.GC1.Controls.Add(Me.txtGhiChu)
        Me.GC1.Location = New System.Drawing.Point(12, 12)
        Me.GC1.Name = "GC1"
        Me.GC1.Size = New System.Drawing.Size(645, 339)
        Me.GC1.TabIndex = 7
        Me.GC1.Text = "GC1"
        '
        'QrCode
        '
        Me.QrCode.Location = New System.Drawing.Point(365, 59)
        Me.QrCode.Name = "QrCode"
        Me.QrCode.Size = New System.Drawing.Size(263, 263)
        Me.QrCode.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage
        Me.QrCode.TabIndex = 7
        Me.QrCode.TabStop = False
        Me.QrCode.WaitOnLoad = True
        '
        'frmTiepNhan_Phieu
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(670, 433)
        Me.Controls.Add(Me.GC1)
        Me.Controls.Add(Me.btExportPhieuNhan)
        Me.MaximizeBox = False
        Me.Name = "frmTiepNhan_Phieu"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Phiếu nhận hồ sơ"
        CType(Me.ckcHSGom, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GC1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GC1.ResumeLayout(False)
        Me.GC1.PerformLayout()
        CType(Me.QrCode, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents ckcHSGom As DevExpress.XtraEditors.CheckedListBoxControl
    Friend WithEvents btExportPhieuNhan As Button
    Friend WithEvents FolderBrowserDialog As FolderBrowserDialog
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtGhiChu As TextBox
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents GC1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents QrCode As PictureBox
End Class
