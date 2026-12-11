<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmChuyen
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmChuyen))
        Me.GroupControl2 = New DevExpress.XtraEditors.GroupControl()
        Me.cbemailntd = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.cbemailnxl = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl4 = New DevExpress.XtraEditors.LabelControl()
        Me.cbNguoithamdinh = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.cbNguoixuly = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl5 = New DevExpress.XtraEditors.LabelControl()
        Me.GroupBox1 = New System.Windows.Forms.GroupBox()
        Me.btToTd = New DevExpress.XtraEditors.SimpleButton()
        Me.ckcSendEmail = New DevExpress.XtraEditors.CheckEdit()
        Me.btTD2 = New DevExpress.XtraEditors.SimpleButton()
        Me.btTD1 = New DevExpress.XtraEditors.SimpleButton()
        Me.txtSohs = New DevExpress.XtraEditors.LabelControl()
        Me.GroupBox2 = New System.Windows.Forms.GroupBox()
        Me.cbSanPham = New DevExpress.XtraEditors.CheckedComboBoxEdit()
        Me.LabelControl6 = New DevExpress.XtraEditors.LabelControl()
        Me.txtYKien = New System.Windows.Forms.TextBox()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl2.SuspendLayout()
        CType(Me.cbemailntd.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbemailnxl.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbNguoithamdinh.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbNguoixuly.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupBox1.SuspendLayout()
        CType(Me.ckcSendEmail.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupBox2.SuspendLayout()
        CType(Me.cbSanPham.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GroupControl2
        '
        Me.GroupControl2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupControl2.Controls.Add(Me.cbemailntd)
        Me.GroupControl2.Controls.Add(Me.LabelControl1)
        Me.GroupControl2.Controls.Add(Me.LabelControl3)
        Me.GroupControl2.Controls.Add(Me.cbemailnxl)
        Me.GroupControl2.Controls.Add(Me.LabelControl4)
        Me.GroupControl2.Controls.Add(Me.cbNguoithamdinh)
        Me.GroupControl2.Controls.Add(Me.cbNguoixuly)
        Me.GroupControl2.Controls.Add(Me.LabelControl5)
        Me.GroupControl2.Enabled = False
        Me.GroupControl2.Location = New System.Drawing.Point(12, 40)
        Me.GroupControl2.Name = "GroupControl2"
        Me.GroupControl2.ShowCaption = False
        Me.GroupControl2.Size = New System.Drawing.Size(607, 77)
        Me.GroupControl2.TabIndex = 2
        Me.GroupControl2.Text = "Thông báo phí"
        '
        'cbemailntd
        '
        Me.cbemailntd.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cbemailntd.Location = New System.Drawing.Point(406, 42)
        Me.cbemailntd.Name = "cbemailntd"
        Me.cbemailntd.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbemailntd.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbemailntd.Size = New System.Drawing.Size(189, 20)
        Me.cbemailntd.TabIndex = 36
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(295, 45)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(105, 13)
        Me.LabelControl1.TabIndex = 38
        Me.LabelControl1.Text = "Email Người thẩm định"
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(295, 19)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(82, 13)
        Me.LabelControl3.TabIndex = 39
        Me.LabelControl3.Text = "Email Người xử lý"
        '
        'cbemailnxl
        '
        Me.cbemailnxl.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cbemailnxl.Location = New System.Drawing.Point(406, 16)
        Me.cbemailnxl.Name = "cbemailnxl"
        Me.cbemailnxl.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbemailnxl.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbemailnxl.Size = New System.Drawing.Size(189, 20)
        Me.cbemailnxl.TabIndex = 37
        '
        'LabelControl4
        '
        Me.LabelControl4.Location = New System.Drawing.Point(17, 45)
        Me.LabelControl4.Name = "LabelControl4"
        Me.LabelControl4.Size = New System.Drawing.Size(78, 13)
        Me.LabelControl4.TabIndex = 35
        Me.LabelControl4.Text = "Người thẩm định"
        '
        'cbNguoithamdinh
        '
        Me.cbNguoithamdinh.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cbNguoithamdinh.Location = New System.Drawing.Point(128, 42)
        Me.cbNguoithamdinh.Name = "cbNguoithamdinh"
        Me.cbNguoithamdinh.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbNguoithamdinh.Size = New System.Drawing.Size(161, 20)
        Me.cbNguoithamdinh.TabIndex = 34
        '
        'cbNguoixuly
        '
        Me.cbNguoixuly.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cbNguoixuly.Location = New System.Drawing.Point(128, 16)
        Me.cbNguoixuly.Name = "cbNguoixuly"
        Me.cbNguoixuly.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbNguoixuly.Size = New System.Drawing.Size(161, 20)
        Me.cbNguoixuly.TabIndex = 29
        '
        'LabelControl5
        '
        Me.LabelControl5.Location = New System.Drawing.Point(17, 19)
        Me.LabelControl5.Name = "LabelControl5"
        Me.LabelControl5.Size = New System.Drawing.Size(55, 13)
        Me.LabelControl5.TabIndex = 27
        Me.LabelControl5.Text = "Người xử lý"
        '
        'GroupBox1
        '
        Me.GroupBox1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupBox1.Controls.Add(Me.btToTd)
        Me.GroupBox1.Controls.Add(Me.ckcSendEmail)
        Me.GroupBox1.Controls.Add(Me.btTD2)
        Me.GroupBox1.Controls.Add(Me.btTD1)
        Me.GroupBox1.Location = New System.Drawing.Point(12, 282)
        Me.GroupBox1.Name = "GroupBox1"
        Me.GroupBox1.Size = New System.Drawing.Size(607, 84)
        Me.GroupBox1.TabIndex = 38
        Me.GroupBox1.TabStop = False
        '
        'btToTd
        '
        Me.btToTd.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btToTd.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btToTd.ImageOptions.Image = CType(resources.GetObject("btToTd.ImageOptions.Image"), System.Drawing.Image)
        Me.btToTd.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btToTd.Location = New System.Drawing.Point(281, 24)
        Me.btToTd.Name = "btToTd"
        Me.btToTd.Size = New System.Drawing.Size(150, 39)
        Me.btToTd.TabIndex = 44
        Me.btToTd.Text = "Chuyển thẩm định"
        '
        'ckcSendEmail
        '
        Me.ckcSendEmail.Location = New System.Drawing.Point(17, 35)
        Me.ckcSendEmail.Name = "ckcSendEmail"
        Me.ckcSendEmail.Properties.Caption = "Gửi email khi chuyển"
        Me.ckcSendEmail.Size = New System.Drawing.Size(122, 20)
        Me.ckcSendEmail.TabIndex = 41
        '
        'btTD2
        '
        Me.btTD2.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btTD2.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btTD2.ImageOptions.Image = CType(resources.GetObject("btTD2.ImageOptions.Image"), System.Drawing.Image)
        Me.btTD2.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btTD2.Location = New System.Drawing.Point(410, 24)
        Me.btTD2.Name = "btTD2"
        Me.btTD2.Size = New System.Drawing.Size(185, 39)
        Me.btTD2.TabIndex = 43
        Me.btTD2.Text = "Thẩm định chưa nhất trí"
        '
        'btTD1
        '
        Me.btTD1.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btTD1.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btTD1.ImageOptions.Image = CType(resources.GetObject("btTD1.ImageOptions.Image"), System.Drawing.Image)
        Me.btTD1.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btTD1.Location = New System.Drawing.Point(145, 24)
        Me.btTD1.Name = "btTD1"
        Me.btTD1.Size = New System.Drawing.Size(184, 39)
        Me.btTD1.TabIndex = 42
        Me.btTD1.Text = "Thẩm định nhất trí"
        '
        'txtSohs
        '
        Me.txtSohs.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtSohs.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.txtSohs.Appearance.Options.UseFont = True
        Me.txtSohs.Appearance.Options.UseForeColor = True
        Me.txtSohs.Location = New System.Drawing.Point(12, 12)
        Me.txtSohs.Name = "txtSohs"
        Me.txtSohs.Size = New System.Drawing.Size(50, 13)
        Me.txtSohs.TabIndex = 39
        Me.txtSohs.Text = "Số hồ sơ:"
        '
        'GroupBox2
        '
        Me.GroupBox2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupBox2.Controls.Add(Me.cbSanPham)
        Me.GroupBox2.Controls.Add(Me.LabelControl6)
        Me.GroupBox2.Controls.Add(Me.txtYKien)
        Me.GroupBox2.Controls.Add(Me.LabelControl2)
        Me.GroupBox2.Location = New System.Drawing.Point(12, 123)
        Me.GroupBox2.Name = "GroupBox2"
        Me.GroupBox2.Size = New System.Drawing.Size(607, 153)
        Me.GroupBox2.TabIndex = 40
        Me.GroupBox2.TabStop = False
        '
        'cbSanPham
        '
        Me.cbSanPham.Location = New System.Drawing.Point(128, 119)
        Me.cbSanPham.Name = "cbSanPham"
        Me.cbSanPham.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbSanPham.Size = New System.Drawing.Size(467, 20)
        Me.cbSanPham.TabIndex = 43
        '
        'LabelControl6
        '
        Me.LabelControl6.Location = New System.Drawing.Point(17, 119)
        Me.LabelControl6.Name = "LabelControl6"
        Me.LabelControl6.Size = New System.Drawing.Size(74, 13)
        Me.LabelControl6.TabIndex = 42
        Me.LabelControl6.Text = "Chọn sản phẩm"
        '
        'txtYKien
        '
        Me.txtYKien.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.txtYKien.Location = New System.Drawing.Point(128, 20)
        Me.txtYKien.Multiline = True
        Me.txtYKien.Name = "txtYKien"
        Me.txtYKien.Size = New System.Drawing.Size(467, 93)
        Me.txtYKien.TabIndex = 40
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(17, 23)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(55, 13)
        Me.LabelControl2.TabIndex = 39
        Me.LabelControl2.Text = "Ý kiến xử lý"
        '
        'frmChuyen
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(632, 385)
        Me.Controls.Add(Me.GroupBox2)
        Me.Controls.Add(Me.txtSohs)
        Me.Controls.Add(Me.GroupBox1)
        Me.Controls.Add(Me.GroupControl2)
        Me.IconOptions.LargeImage = CType(resources.GetObject("frmChuyen.IconOptions.LargeImage"), System.Drawing.Image)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmChuyen"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Chuyển bước thẩm định hồ sơ"
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl2.ResumeLayout(False)
        Me.GroupControl2.PerformLayout()
        CType(Me.cbemailntd.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbemailnxl.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbNguoithamdinh.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbNguoixuly.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupBox1.ResumeLayout(False)
        CType(Me.ckcSendEmail.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupBox2.ResumeLayout(False)
        Me.GroupBox2.PerformLayout()
        CType(Me.cbSanPham.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents GroupControl2 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents cbNguoixuly As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl5 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbemailnxl As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents cbemailntd As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl4 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbNguoithamdinh As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents GroupBox1 As GroupBox
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtSohs As DevExpress.XtraEditors.LabelControl
    Friend WithEvents GroupBox2 As GroupBox
    Friend WithEvents txtYKien As TextBox
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents ckcSendEmail As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents cbSanPham As DevExpress.XtraEditors.CheckedComboBoxEdit
    Friend WithEvents LabelControl6 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btTD1 As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btTD2 As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btToTd As DevExpress.XtraEditors.SimpleButton
End Class
