<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmBaoPhi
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
        Me.components = New System.ComponentModel.Container()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmBaoPhi))
        Me.GroupControl3 = New DevExpress.XtraEditors.GroupControl()
        Me.cbSoTbp = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.cbSoHoSo = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.NgayTbp = New DevExpress.XtraEditors.DateEdit()
        Me.LabelControl5 = New DevExpress.XtraEditors.LabelControl()
        Me.btExportTbp1 = New System.Windows.Forms.Button()
        Me.SaveFileDialog = New System.Windows.Forms.SaveFileDialog()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.TimerLoad = New System.Windows.Forms.Timer(Me.components)
        Me.FolderBrowserDialog = New System.Windows.Forms.FolderBrowserDialog()
        Me.btTinhTbp = New System.Windows.Forms.Button()
        Me.GridControl2 = New DevExpress.XtraGrid.GridControl()
        Me.GridView2 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.btUpdateSTT = New DevExpress.XtraEditors.SimpleButton()
        Me.GC1 = New DevExpress.XtraEditors.GroupControl()
        Me.BtThemPhi = New DevExpress.XtraEditors.SimpleButton()
        Me.ckcTqcLayMau = New DevExpress.XtraEditors.CheckEdit()
        Me.txtGhiChu = New System.Windows.Forms.RichTextBox()
        Me.BtLuuGhiChu = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.GroupControl3, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl3.SuspendLayout()
        CType(Me.cbSoTbp.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbSoHoSo.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.NgayTbp.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.NgayTbp.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView2, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GC1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GC1.SuspendLayout()
        CType(Me.ckcTqcLayMau.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GroupControl3
        '
        Me.GroupControl3.Controls.Add(Me.cbSoTbp)
        Me.GroupControl3.Controls.Add(Me.LabelControl2)
        Me.GroupControl3.Controls.Add(Me.cbSoHoSo)
        Me.GroupControl3.Controls.Add(Me.LabelControl1)
        Me.GroupControl3.Controls.Add(Me.NgayTbp)
        Me.GroupControl3.Controls.Add(Me.LabelControl5)
        Me.GroupControl3.Enabled = False
        Me.GroupControl3.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.GroupControl3.Location = New System.Drawing.Point(12, 12)
        Me.GroupControl3.Name = "GroupControl3"
        Me.GroupControl3.Size = New System.Drawing.Size(818, 60)
        Me.GroupControl3.TabIndex = 25
        '
        'cbSoTbp
        '
        Me.cbSoTbp.Location = New System.Drawing.Point(306, 23)
        Me.cbSoTbp.Name = "cbSoTbp"
        Me.cbSoTbp.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbSoTbp.Size = New System.Drawing.Size(169, 20)
        Me.cbSoTbp.TabIndex = 29
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(194, 26)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(106, 13)
        Me.LabelControl2.TabIndex = 28
        Me.LabelControl2.Text = "Số thông báo nộp tiền"
        '
        'cbSoHoSo
        '
        Me.cbSoHoSo.Location = New System.Drawing.Point(65, 23)
        Me.cbSoHoSo.Name = "cbSoHoSo"
        Me.cbSoHoSo.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbSoHoSo.Size = New System.Drawing.Size(123, 20)
        Me.cbSoHoSo.TabIndex = 27
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(18, 26)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(41, 13)
        Me.LabelControl1.TabIndex = 26
        Me.LabelControl1.Text = "Số hồ sơ"
        '
        'NgayTbp
        '
        Me.NgayTbp.EditValue = Nothing
        Me.NgayTbp.Location = New System.Drawing.Point(553, 23)
        Me.NgayTbp.Name = "NgayTbp"
        Me.NgayTbp.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.NgayTbp.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.NgayTbp.Properties.MaskSettings.Set("mask", "d")
        Me.NgayTbp.Size = New System.Drawing.Size(260, 20)
        Me.NgayTbp.TabIndex = 25
        '
        'LabelControl5
        '
        Me.LabelControl5.Location = New System.Drawing.Point(484, 26)
        Me.LabelControl5.Name = "LabelControl5"
        Me.LabelControl5.Size = New System.Drawing.Size(64, 13)
        Me.LabelControl5.TabIndex = 2
        Me.LabelControl5.Text = "Ngày gửi TBP"
        '
        'btExportTbp1
        '
        Me.btExportTbp1.Location = New System.Drawing.Point(342, 5)
        Me.btExportTbp1.Name = "btExportTbp1"
        Me.btExportTbp1.Size = New System.Drawing.Size(115, 39)
        Me.btExportTbp1.TabIndex = 22
        Me.btExportTbp1.Text = "Xuất thông báo phí"
        Me.btExportTbp1.UseVisualStyleBackColor = True
        '
        'SaveFileDialog
        '
        Me.SaveFileDialog.FileName = "TN"
        Me.SaveFileDialog.Filter = "Microsoft Word (*.docx)|*.docx"
        '
        'GridControl1
        '
        Me.GridControl1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GridControl1.Location = New System.Drawing.Point(12, 330)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(818, 393)
        Me.GridControl1.TabIndex = 26
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'TimerLoad
        '
        Me.TimerLoad.Enabled = True
        Me.TimerLoad.Interval = 500
        '
        'FolderBrowserDialog
        '
        Me.FolderBrowserDialog.RootFolder = System.Environment.SpecialFolder.MyComputer
        '
        'btTinhTbp
        '
        Me.btTinhTbp.Location = New System.Drawing.Point(226, 5)
        Me.btTinhTbp.Name = "btTinhTbp"
        Me.btTinhTbp.Size = New System.Drawing.Size(110, 39)
        Me.btTinhTbp.TabIndex = 29
        Me.btTinhTbp.Text = "Tính thông báo phí"
        Me.btTinhTbp.UseVisualStyleBackColor = True
        '
        'GridControl2
        '
        Me.GridControl2.Location = New System.Drawing.Point(12, 78)
        Me.GridControl2.MainView = Me.GridView2
        Me.GridControl2.Name = "GridControl2"
        Me.GridControl2.Size = New System.Drawing.Size(818, 131)
        Me.GridControl2.TabIndex = 30
        Me.GridControl2.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView2})
        '
        'GridView2
        '
        Me.GridView2.GridControl = Me.GridControl2
        Me.GridView2.Name = "GridView2"
        Me.GridView2.OptionsView.ShowGroupPanel = False
        '
        'btUpdateSTT
        '
        Me.btUpdateSTT.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btUpdateSTT.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btUpdateSTT.ImageOptions.Image = CType(resources.GetObject("btUpdateSTT.ImageOptions.Image"), System.Drawing.Image)
        Me.btUpdateSTT.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btUpdateSTT.Location = New System.Drawing.Point(727, 5)
        Me.btUpdateSTT.Name = "btUpdateSTT"
        Me.btUpdateSTT.Size = New System.Drawing.Size(86, 39)
        Me.btUpdateSTT.TabIndex = 31
        Me.btUpdateSTT.Text = "Cập nhật"
        '
        'GC1
        '
        Me.GC1.Controls.Add(Me.BtThemPhi)
        Me.GC1.Controls.Add(Me.ckcTqcLayMau)
        Me.GC1.Controls.Add(Me.btTinhTbp)
        Me.GC1.Controls.Add(Me.btUpdateSTT)
        Me.GC1.Controls.Add(Me.btExportTbp1)
        Me.GC1.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.GC1.Location = New System.Drawing.Point(12, 215)
        Me.GC1.Name = "GC1"
        Me.GC1.ShowCaption = False
        Me.GC1.Size = New System.Drawing.Size(818, 50)
        Me.GC1.TabIndex = 32
        Me.GC1.Text = "GroupControl1"
        '
        'BtThemPhi
        '
        Me.BtThemPhi.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.BtThemPhi.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.BtThemPhi.ImageOptions.Image = CType(resources.GetObject("BtThemPhi.ImageOptions.Image"), System.Drawing.Image)
        Me.BtThemPhi.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.BtThemPhi.Location = New System.Drawing.Point(635, 4)
        Me.BtThemPhi.Name = "BtThemPhi"
        Me.BtThemPhi.Size = New System.Drawing.Size(86, 39)
        Me.BtThemPhi.TabIndex = 33
        Me.BtThemPhi.Text = "Thêm phí"
        '
        'ckcTqcLayMau
        '
        Me.ckcTqcLayMau.Location = New System.Drawing.Point(18, 15)
        Me.ckcTqcLayMau.Name = "ckcTqcLayMau"
        Me.ckcTqcLayMau.Properties.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.ckcTqcLayMau.Properties.Appearance.Options.UseForeColor = True
        Me.ckcTqcLayMau.Properties.Caption = "TQC lấy mẫu (Tính thêm phí lấy mẫu)"
        Me.ckcTqcLayMau.Size = New System.Drawing.Size(202, 20)
        Me.ckcTqcLayMau.TabIndex = 32
        '
        'txtGhiChu
        '
        Me.txtGhiChu.Location = New System.Drawing.Point(12, 272)
        Me.txtGhiChu.Name = "txtGhiChu"
        Me.txtGhiChu.Size = New System.Drawing.Size(818, 52)
        Me.txtGhiChu.TabIndex = 33
        Me.txtGhiChu.Text = ""
        '
        'BtLuuGhiChu
        '
        Me.BtLuuGhiChu.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.BtLuuGhiChu.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.BtLuuGhiChu.ImageOptions.Image = CType(resources.GetObject("BtLuuGhiChu.ImageOptions.Image"), System.Drawing.Image)
        Me.BtLuuGhiChu.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.BtLuuGhiChu.Location = New System.Drawing.Point(765, 279)
        Me.BtLuuGhiChu.Name = "BtLuuGhiChu"
        Me.BtLuuGhiChu.Size = New System.Drawing.Size(61, 39)
        Me.BtLuuGhiChu.TabIndex = 34
        Me.BtLuuGhiChu.Text = "Lưu"
        '
        'frmBaoPhi
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(842, 735)
        Me.Controls.Add(Me.BtLuuGhiChu)
        Me.Controls.Add(Me.txtGhiChu)
        Me.Controls.Add(Me.GC1)
        Me.Controls.Add(Me.GridControl2)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.GroupControl3)
        Me.MaximizeBox = False
        Me.Name = "frmBaoPhi"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Xuất thông báo phí"
        CType(Me.GroupControl3, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl3.ResumeLayout(False)
        Me.GroupControl3.PerformLayout()
        CType(Me.cbSoTbp.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbSoHoSo.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.NgayTbp.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.NgayTbp.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl2, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView2, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GC1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GC1.ResumeLayout(False)
        CType(Me.ckcTqcLayMau.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents GroupControl3 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents NgayTbp As DevExpress.XtraEditors.DateEdit
    Friend WithEvents btExportTbp1 As Button
    Friend WithEvents LabelControl5 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents SaveFileDialog As SaveFileDialog
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbSoHoSo As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents TimerLoad As Timer
    Friend WithEvents FolderBrowserDialog As FolderBrowserDialog
    Friend WithEvents btTinhTbp As Button
    Friend WithEvents cbSoTbp As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents GridControl2 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView2 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents btUpdateSTT As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents GC1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents ckcTqcLayMau As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents txtGhiChu As RichTextBox
    Friend WithEvents BtLuuGhiChu As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents BtThemPhi As DevExpress.XtraEditors.SimpleButton
End Class
