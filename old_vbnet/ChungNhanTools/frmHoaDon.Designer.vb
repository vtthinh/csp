<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmHoaDon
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
        Me.components = New System.ComponentModel.Container()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmHoaDon))
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.btDaNopPhi = New DevExpress.XtraEditors.SimpleButton()
        Me.lblShs = New DevExpress.XtraEditors.LabelControl()
        Me.lblTbp = New DevExpress.XtraEditors.LabelControl()
        Me.lblNgayHd = New DevExpress.XtraEditors.LabelControl()
        Me.lblSoHd = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.cbHttt = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.OptAll = New System.Windows.Forms.RadioButton()
        Me.OptMien = New System.Windows.Forms.RadioButton()
        Me.TimerLoad = New System.Windows.Forms.Timer(Me.components)
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbHttt.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GridControl1
        '
        Me.GridControl1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GridControl1.Location = New System.Drawing.Point(12, 50)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(1158, 591)
        Me.GridControl1.TabIndex = 0
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'btDaNopPhi
        '
        Me.btDaNopPhi.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btDaNopPhi.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btDaNopPhi.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.btDaNopPhi.Appearance.Options.UseFont = True
        Me.btDaNopPhi.Appearance.Options.UseForeColor = True
        Me.btDaNopPhi.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btDaNopPhi.ImageOptions.Image = CType(resources.GetObject("btDaNopPhi.ImageOptions.Image"), System.Drawing.Image)
        Me.btDaNopPhi.Location = New System.Drawing.Point(1006, 661)
        Me.btDaNopPhi.Name = "btDaNopPhi"
        Me.btDaNopPhi.Size = New System.Drawing.Size(164, 41)
        Me.btDaNopPhi.TabIndex = 35
        Me.btDaNopPhi.Text = "Xác nhận nộp phí"
        '
        'lblShs
        '
        Me.lblShs.Location = New System.Drawing.Point(41, 50)
        Me.lblShs.Name = "lblShs"
        Me.lblShs.Size = New System.Drawing.Size(41, 13)
        Me.lblShs.TabIndex = 36
        Me.lblShs.Text = "Số hồ sơ"
        '
        'lblTbp
        '
        Me.lblTbp.Location = New System.Drawing.Point(315, 50)
        Me.lblTbp.Name = "lblTbp"
        Me.lblTbp.Size = New System.Drawing.Size(31, 13)
        Me.lblTbp.TabIndex = 37
        Me.lblTbp.Text = "Số tbp"
        '
        'lblNgayHd
        '
        Me.lblNgayHd.Location = New System.Drawing.Point(540, 50)
        Me.lblNgayHd.Name = "lblNgayHd"
        Me.lblNgayHd.Size = New System.Drawing.Size(67, 13)
        Me.lblNgayHd.TabIndex = 39
        Me.lblNgayHd.Text = "Ngày hóa đơn"
        '
        'lblSoHd
        '
        Me.lblSoHd.Location = New System.Drawing.Point(432, 50)
        Me.lblSoHd.Name = "lblSoHd"
        Me.lblSoHd.Size = New System.Drawing.Size(54, 13)
        Me.lblSoHd.TabIndex = 38
        Me.lblSoHd.Text = "Số hóa đơn"
        '
        'LabelControl1
        '
        Me.LabelControl1.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.LabelControl1.Location = New System.Drawing.Point(818, 675)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(102, 13)
        Me.LabelControl1.TabIndex = 40
        Me.LabelControl1.Text = "Hình thức thanh toán"
        '
        'cbHttt
        '
        Me.cbHttt.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cbHttt.EditValue = "CK"
        Me.cbHttt.Location = New System.Drawing.Point(926, 672)
        Me.cbHttt.Name = "cbHttt"
        Me.cbHttt.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbHttt.Properties.Items.AddRange(New Object() {"CK", "TM"})
        Me.cbHttt.Size = New System.Drawing.Size(74, 20)
        Me.cbHttt.TabIndex = 41
        '
        'OptAll
        '
        Me.OptAll.AutoSize = True
        Me.OptAll.ForeColor = System.Drawing.Color.FromArgb(CType(CType(255, Byte), Integer), CType(CType(128, Byte), Integer), CType(CType(0, Byte), Integer))
        Me.OptAll.Location = New System.Drawing.Point(12, 27)
        Me.OptAll.Name = "OptAll"
        Me.OptAll.Size = New System.Drawing.Size(249, 17)
        Me.OptAll.TabIndex = 42
        Me.OptAll.Text = "Hiển thị tất cả (Chỉ xem, không được cập nhật)"
        Me.OptAll.UseVisualStyleBackColor = True
        '
        'OptMien
        '
        Me.OptMien.AutoSize = True
        Me.OptMien.Checked = True
        Me.OptMien.ForeColor = System.Drawing.Color.Blue
        Me.OptMien.Location = New System.Drawing.Point(267, 27)
        Me.OptMien.Name = "OptMien"
        Me.OptMien.Size = New System.Drawing.Size(111, 17)
        Me.OptMien.TabIndex = 43
        Me.OptMien.TabStop = True
        Me.OptMien.Text = "Hiển thị theo miền"
        Me.OptMien.UseVisualStyleBackColor = True
        '
        'TimerLoad
        '
        '
        'LabelControl2
        '
        Me.LabelControl2.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.LabelControl2.Appearance.Font = New System.Drawing.Font("Times New Roman", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelControl2.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.LabelControl2.Appearance.Options.UseFont = True
        Me.LabelControl2.Appearance.Options.UseForeColor = True
        Me.LabelControl2.Location = New System.Drawing.Point(12, 669)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(588, 22)
        Me.LabelControl2.TabIndex = 44
        Me.LabelControl2.Text = "Ghi chú: Trong trường hợp có hơn 1 TBP thì nó nằm ở Thông báo phí 2."
        '
        'frmHoaDon
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1182, 732)
        Me.Controls.Add(Me.LabelControl2)
        Me.Controls.Add(Me.OptMien)
        Me.Controls.Add(Me.OptAll)
        Me.Controls.Add(Me.cbHttt)
        Me.Controls.Add(Me.LabelControl1)
        Me.Controls.Add(Me.btDaNopPhi)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.lblNgayHd)
        Me.Controls.Add(Me.lblSoHd)
        Me.Controls.Add(Me.lblTbp)
        Me.Controls.Add(Me.lblShs)
        Me.MaximizeBox = False
        Me.Name = "frmHoaDon"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Xác nhận nộp phí"
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbHttt.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents btDaNopPhi As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblShs As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblTbp As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblNgayHd As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblSoHd As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbHttt As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents OptAll As RadioButton
    Friend WithEvents OptMien As RadioButton
    Friend WithEvents TimerLoad As Timer
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
End Class
