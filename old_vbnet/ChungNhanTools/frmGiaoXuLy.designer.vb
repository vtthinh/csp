<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmGiaoXuLy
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmGiaoXuLy))
        Me.GroupControl2 = New DevExpress.XtraEditors.GroupControl()
        Me.SluNtd = New DevExpress.XtraEditors.SearchLookUpEdit()
        Me.GridView3 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.SluNxl = New DevExpress.XtraEditors.SearchLookUpEdit()
        Me.SearchLookUpEdit1View = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.LabelControl4 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl5 = New DevExpress.XtraEditors.LabelControl()
        Me.dateDateline = New DevExpress.XtraEditors.DateEdit()
        Me.LabelControl9 = New DevExpress.XtraEditors.LabelControl()
        Me.dateNgayGiao = New DevExpress.XtraEditors.DateEdit()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.cbemailnxl = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.CbEmailNtd1 = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.GroupBox1 = New System.Windows.Forms.GroupBox()
        Me.LblMaINxl = New DevExpress.XtraEditors.LabelControl()
        Me.ckcEmail = New DevExpress.XtraEditors.CheckEdit()
        Me.btGiaoXuLy = New DevExpress.XtraEditors.SimpleButton()
        Me.LabelControl6 = New DevExpress.XtraEditors.LabelControl()
        Me.cbEmailNguoiGv = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.txtSohs = New DevExpress.XtraEditors.LabelControl()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.GridControl2 = New DevExpress.XtraGrid.GridControl()
        Me.GridView2 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.TimerLoad = New System.Windows.Forms.Timer(Me.components)
        Me.RadioButton1 = New System.Windows.Forms.RadioButton()
        Me.RadioButton2 = New System.Windows.Forms.RadioButton()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl2.SuspendLayout()
        CType(Me.SluNtd.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView3, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.SluNxl.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.SearchLookUpEdit1View, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dateDateline.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dateDateline.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dateNgayGiao.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dateNgayGiao.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbemailnxl.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.CbEmailNtd1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupBox1.SuspendLayout()
        CType(Me.ckcEmail.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbEmailNguoiGv.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GroupControl2
        '
        Me.GroupControl2.Controls.Add(Me.SluNtd)
        Me.GroupControl2.Controls.Add(Me.SluNxl)
        Me.GroupControl2.Controls.Add(Me.LabelControl4)
        Me.GroupControl2.Controls.Add(Me.LabelControl5)
        Me.GroupControl2.Controls.Add(Me.dateDateline)
        Me.GroupControl2.Controls.Add(Me.LabelControl9)
        Me.GroupControl2.Controls.Add(Me.dateNgayGiao)
        Me.GroupControl2.Controls.Add(Me.LabelControl2)
        Me.GroupControl2.Location = New System.Drawing.Point(12, 40)
        Me.GroupControl2.Name = "GroupControl2"
        Me.GroupControl2.ShowCaption = False
        Me.GroupControl2.Size = New System.Drawing.Size(425, 101)
        Me.GroupControl2.TabIndex = 2
        Me.GroupControl2.Text = "Thông báo phí"
        '
        'SluNtd
        '
        Me.SluNtd.Location = New System.Drawing.Point(128, 42)
        Me.SluNtd.Name = "SluNtd"
        Me.SluNtd.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.SluNtd.Properties.NullText = ""
        Me.SluNtd.Properties.PopupView = Me.GridView3
        Me.SluNtd.Size = New System.Drawing.Size(285, 20)
        Me.SluNtd.TabIndex = 45
        '
        'GridView3
        '
        Me.GridView3.FocusRectStyle = DevExpress.XtraGrid.Views.Grid.DrawFocusRectStyle.RowFocus
        Me.GridView3.Name = "GridView3"
        Me.GridView3.OptionsSelection.EnableAppearanceFocusedCell = False
        Me.GridView3.OptionsView.ShowGroupPanel = False
        '
        'SluNxl
        '
        Me.SluNxl.EditValue = ""
        Me.SluNxl.Location = New System.Drawing.Point(128, 16)
        Me.SluNxl.Name = "SluNxl"
        Me.SluNxl.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.SluNxl.Properties.NullText = ""
        Me.SluNxl.Properties.PopupView = Me.SearchLookUpEdit1View
        Me.SluNxl.Size = New System.Drawing.Size(285, 20)
        Me.SluNxl.TabIndex = 44
        '
        'SearchLookUpEdit1View
        '
        Me.SearchLookUpEdit1View.FocusRectStyle = DevExpress.XtraGrid.Views.Grid.DrawFocusRectStyle.RowFocus
        Me.SearchLookUpEdit1View.Name = "SearchLookUpEdit1View"
        Me.SearchLookUpEdit1View.OptionsSelection.EnableAppearanceFocusedCell = False
        Me.SearchLookUpEdit1View.OptionsView.ShowGroupPanel = False
        '
        'LabelControl4
        '
        Me.LabelControl4.Location = New System.Drawing.Point(8, 45)
        Me.LabelControl4.Name = "LabelControl4"
        Me.LabelControl4.Size = New System.Drawing.Size(78, 13)
        Me.LabelControl4.TabIndex = 35
        Me.LabelControl4.Text = "Người thẩm định"
        '
        'LabelControl5
        '
        Me.LabelControl5.Location = New System.Drawing.Point(8, 19)
        Me.LabelControl5.Name = "LabelControl5"
        Me.LabelControl5.Size = New System.Drawing.Size(55, 13)
        Me.LabelControl5.TabIndex = 27
        Me.LabelControl5.Text = "Người xử lý"
        '
        'dateDateline
        '
        Me.dateDateline.EditValue = Nothing
        Me.dateDateline.Location = New System.Drawing.Point(296, 68)
        Me.dateDateline.Name = "dateDateline"
        Me.dateDateline.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.dateDateline.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.dateDateline.Properties.MaskSettings.Set("mask", "d")
        Me.dateDateline.Size = New System.Drawing.Size(117, 20)
        Me.dateDateline.TabIndex = 1
        '
        'LabelControl9
        '
        Me.LabelControl9.Location = New System.Drawing.Point(249, 71)
        Me.LabelControl9.Name = "LabelControl9"
        Me.LabelControl9.Size = New System.Drawing.Size(41, 13)
        Me.LabelControl9.TabIndex = 23
        Me.LabelControl9.Text = "Deadline"
        '
        'dateNgayGiao
        '
        Me.dateNgayGiao.EditValue = Nothing
        Me.dateNgayGiao.Location = New System.Drawing.Point(128, 68)
        Me.dateNgayGiao.Name = "dateNgayGiao"
        Me.dateNgayGiao.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.dateNgayGiao.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.dateNgayGiao.Properties.MaskSettings.Set("mask", "d")
        Me.dateNgayGiao.Size = New System.Drawing.Size(115, 20)
        Me.dateNgayGiao.TabIndex = 20
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(8, 71)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(70, 13)
        Me.LabelControl2.TabIndex = 1
        Me.LabelControl2.Text = "Ngày giao việc"
        '
        'cbemailnxl
        '
        Me.cbemailnxl.Location = New System.Drawing.Point(128, 20)
        Me.cbemailnxl.Name = "cbemailnxl"
        Me.cbemailnxl.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbemailnxl.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbemailnxl.Size = New System.Drawing.Size(285, 20)
        Me.cbemailnxl.TabIndex = 37
        '
        'CbEmailNtd1
        '
        Me.CbEmailNtd1.Location = New System.Drawing.Point(128, 48)
        Me.CbEmailNtd1.Name = "CbEmailNtd1"
        Me.CbEmailNtd1.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.CbEmailNtd1.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.CbEmailNtd1.Size = New System.Drawing.Size(285, 20)
        Me.CbEmailNtd1.TabIndex = 36
        '
        'GroupBox1
        '
        Me.GroupBox1.Controls.Add(Me.LblMaINxl)
        Me.GroupBox1.Controls.Add(Me.LabelControl6)
        Me.GroupBox1.Controls.Add(Me.cbEmailNguoiGv)
        Me.GroupBox1.Controls.Add(Me.LabelControl3)
        Me.GroupBox1.Controls.Add(Me.LabelControl1)
        Me.GroupBox1.Controls.Add(Me.cbemailnxl)
        Me.GroupBox1.Controls.Add(Me.CbEmailNtd1)
        Me.GroupBox1.Enabled = False
        Me.GroupBox1.Location = New System.Drawing.Point(12, 147)
        Me.GroupBox1.Name = "GroupBox1"
        Me.GroupBox1.Size = New System.Drawing.Size(425, 107)
        Me.GroupBox1.TabIndex = 38
        Me.GroupBox1.TabStop = False
        '
        'LblMaINxl
        '
        Me.LblMaINxl.Location = New System.Drawing.Point(104, 23)
        Me.LblMaINxl.Name = "LblMaINxl"
        Me.LblMaINxl.Size = New System.Drawing.Size(4, 13)
        Me.LblMaINxl.TabIndex = 44
        Me.LblMaINxl.Text = "I"
        '
        'ckcEmail
        '
        Me.ckcEmail.EditValue = True
        Me.ckcEmail.Location = New System.Drawing.Point(140, 284)
        Me.ckcEmail.Name = "ckcEmail"
        Me.ckcEmail.Properties.Caption = "Gửi email cho người xử lý và thẩm định"
        Me.ckcEmail.Size = New System.Drawing.Size(285, 20)
        Me.ckcEmail.TabIndex = 43
        '
        'btGiaoXuLy
        '
        Me.btGiaoXuLy.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btGiaoXuLy.ImageOptions.Image = CType(resources.GetObject("btGiaoXuLy.ImageOptions.Image"), System.Drawing.Image)
        Me.btGiaoXuLy.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btGiaoXuLy.Location = New System.Drawing.Point(140, 310)
        Me.btGiaoXuLy.Name = "btGiaoXuLy"
        Me.btGiaoXuLy.Size = New System.Drawing.Size(206, 50)
        Me.btGiaoXuLy.TabIndex = 42
        Me.btGiaoXuLy.Text = "GIAO XỬ LÝ VÀ THẨM ĐỊNH"
        '
        'LabelControl6
        '
        Me.LabelControl6.Location = New System.Drawing.Point(8, 77)
        Me.LabelControl6.Name = "LabelControl6"
        Me.LabelControl6.Size = New System.Drawing.Size(100, 13)
        Me.LabelControl6.TabIndex = 41
        Me.LabelControl6.Text = "Email Người giao việc"
        '
        'cbEmailNguoiGv
        '
        Me.cbEmailNguoiGv.Location = New System.Drawing.Point(128, 74)
        Me.cbEmailNguoiGv.Name = "cbEmailNguoiGv"
        Me.cbEmailNguoiGv.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbEmailNguoiGv.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbEmailNguoiGv.Size = New System.Drawing.Size(285, 20)
        Me.cbEmailNguoiGv.TabIndex = 40
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(8, 23)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(82, 13)
        Me.LabelControl3.TabIndex = 39
        Me.LabelControl3.Text = "Email Người xử lý"
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(8, 51)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(105, 13)
        Me.LabelControl1.TabIndex = 38
        Me.LabelControl1.Text = "Email Người thẩm định"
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
        'GridControl1
        '
        Me.GridControl1.Location = New System.Drawing.Point(443, 40)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(341, 579)
        Me.GridControl1.TabIndex = 40
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'GridControl2
        '
        Me.GridControl2.Location = New System.Drawing.Point(790, 40)
        Me.GridControl2.MainView = Me.GridView2
        Me.GridControl2.Name = "GridControl2"
        Me.GridControl2.Size = New System.Drawing.Size(341, 579)
        Me.GridControl2.TabIndex = 41
        Me.GridControl2.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView2})
        '
        'GridView2
        '
        Me.GridView2.GridControl = Me.GridControl2
        Me.GridView2.Name = "GridView2"
        Me.GridView2.OptionsView.ShowGroupPanel = False
        '
        'TimerLoad
        '
        '
        'RadioButton1
        '
        Me.RadioButton1.AutoSize = True
        Me.RadioButton1.Location = New System.Drawing.Point(443, 12)
        Me.RadioButton1.Name = "RadioButton1"
        Me.RadioButton1.Size = New System.Drawing.Size(167, 17)
        Me.RadioButton1.TabIndex = 42
        Me.RadioButton1.TabStop = True
        Me.RadioButton1.Text = "Tách hồ sơ theo phương thức"
        Me.RadioButton1.UseVisualStyleBackColor = True
        '
        'RadioButton2
        '
        Me.RadioButton2.AutoSize = True
        Me.RadioButton2.Checked = True
        Me.RadioButton2.Location = New System.Drawing.Point(616, 10)
        Me.RadioButton2.Name = "RadioButton2"
        Me.RadioButton2.Size = New System.Drawing.Size(198, 17)
        Me.RadioButton2.TabIndex = 43
        Me.RadioButton2.TabStop = True
        Me.RadioButton2.Text = "Không tách hồ sơ theo phương thức"
        Me.RadioButton2.UseVisualStyleBackColor = True
        '
        'frmGiaoXuLy
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1145, 631)
        Me.Controls.Add(Me.RadioButton2)
        Me.Controls.Add(Me.btGiaoXuLy)
        Me.Controls.Add(Me.ckcEmail)
        Me.Controls.Add(Me.RadioButton1)
        Me.Controls.Add(Me.GridControl2)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.txtSohs)
        Me.Controls.Add(Me.GroupBox1)
        Me.Controls.Add(Me.GroupControl2)
        Me.IconOptions.LargeImage = CType(resources.GetObject("frmGiaoXuLy.IconOptions.LargeImage"), System.Drawing.Image)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmGiaoXuLy"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Giao xử lý hồ sơ"
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl2.ResumeLayout(False)
        Me.GroupControl2.PerformLayout()
        CType(Me.SluNtd.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView3, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.SluNxl.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.SearchLookUpEdit1View, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dateDateline.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dateDateline.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dateNgayGiao.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dateNgayGiao.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbemailnxl.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.CbEmailNtd1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupBox1.ResumeLayout(False)
        Me.GroupBox1.PerformLayout()
        CType(Me.ckcEmail.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbEmailNguoiGv.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl2, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents GroupControl2 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents dateDateline As DevExpress.XtraEditors.DateEdit
    Friend WithEvents LabelControl9 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents dateNgayGiao As DevExpress.XtraEditors.DateEdit
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl5 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbemailnxl As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents CbEmailNtd1 As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl4 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents GroupBox1 As GroupBox
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl6 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbEmailNguoiGv As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents txtSohs As DevExpress.XtraEditors.LabelControl
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents GridControl2 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView2 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents btGiaoXuLy As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents ckcEmail As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents TimerLoad As Timer
    Friend WithEvents RadioButton1 As RadioButton
    Friend WithEvents RadioButton2 As RadioButton
    Friend WithEvents SluNxl As DevExpress.XtraEditors.SearchLookUpEdit
    Friend WithEvents SearchLookUpEdit1View As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents SluNtd As DevExpress.XtraEditors.SearchLookUpEdit
    Friend WithEvents GridView3 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents LblMaINxl As DevExpress.XtraEditors.LabelControl
End Class
