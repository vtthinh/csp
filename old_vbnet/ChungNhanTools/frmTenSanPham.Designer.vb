<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmTenSanPham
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmTenSanPham))
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.GridColumn1 = New DevExpress.XtraGrid.Columns.GridColumn()
        Me.GridColumn2 = New DevExpress.XtraGrid.Columns.GridColumn()
        Me.GridColumn3 = New DevExpress.XtraGrid.Columns.GridColumn()
        Me.GridColumn4 = New DevExpress.XtraGrid.Columns.GridColumn()
        Me.GridColumn5 = New DevExpress.XtraGrid.Columns.GridColumn()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.cmdLuu = New DevExpress.XtraEditors.SimpleButton()
        Me.cmdThem = New DevExpress.XtraEditors.SimpleButton()
        Me.cmdSua = New DevExpress.XtraEditors.SimpleButton()
        Me.cmdXoa = New DevExpress.XtraEditors.SimpleButton()
        Me.GC2 = New DevExpress.XtraEditors.GroupControl()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.TextEdit2 = New DevExpress.XtraEditors.TextEdit()
        Me.GroupControl1 = New DevExpress.XtraEditors.GroupControl()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.cbMaS = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.cbDuyet = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.lblDuyet = New DevExpress.XtraEditors.LabelControl()
        Me.ckbQcvn1 = New DevExpress.XtraEditors.CheckedComboBoxEdit()
        Me.LabelControl6 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl5 = New DevExpress.XtraEditors.LabelControl()
        Me.TextEdit1 = New DevExpress.XtraEditors.TextEdit()
        Me.TextEdit3 = New DevExpress.XtraEditors.TextEdit()
        Me.btExportExcel = New DevExpress.XtraEditors.SimpleButton()
        Me.GridColumn6 = New DevExpress.XtraGrid.Columns.GridColumn()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GC2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GC2.SuspendLayout()
        CType(Me.TextEdit2.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GroupControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl1.SuspendLayout()
        CType(Me.cbMaS.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbDuyet.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.ckbQcvn1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.TextEdit1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.TextEdit3.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GridView1
        '
        Me.GridView1.Columns.AddRange(New DevExpress.XtraGrid.Columns.GridColumn() {Me.GridColumn1, Me.GridColumn2, Me.GridColumn3, Me.GridColumn4, Me.GridColumn6, Me.GridColumn5})
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsFind.AlwaysVisible = True
        Me.GridView1.OptionsFind.FindDelay = 500
        Me.GridView1.OptionsFind.FindMode = DevExpress.XtraEditors.FindMode.Always
        Me.GridView1.OptionsFind.ShowCloseButton = False
        Me.GridView1.OptionsFind.ShowFindButton = False
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'GridColumn1
        '
        Me.GridColumn1.Caption = "ID"
        Me.GridColumn1.FieldName = "id"
        Me.GridColumn1.Name = "GridColumn1"
        Me.GridColumn1.OptionsColumn.FixedWidth = True
        Me.GridColumn1.Visible = True
        Me.GridColumn1.VisibleIndex = 0
        Me.GridColumn1.Width = 40
        '
        'GridColumn2
        '
        Me.GridColumn2.Caption = "Tên sản phẩm Tiếng Việt"
        Me.GridColumn2.FieldName = "ten_san_pham_vn"
        Me.GridColumn2.Name = "GridColumn2"
        Me.GridColumn2.Visible = True
        Me.GridColumn2.VisibleIndex = 1
        Me.GridColumn2.Width = 499
        '
        'GridColumn3
        '
        Me.GridColumn3.Caption = "Tên sản phẩm Tiếng Anh"
        Me.GridColumn3.FieldName = "ten_san_pham_en"
        Me.GridColumn3.Name = "GridColumn3"
        Me.GridColumn3.Visible = True
        Me.GridColumn3.VisibleIndex = 2
        Me.GridColumn3.Width = 327
        '
        'GridColumn4
        '
        Me.GridColumn4.Caption = "Quy chuẩn Việt Nam"
        Me.GridColumn4.FieldName = "qcvn"
        Me.GridColumn4.Name = "GridColumn4"
        Me.GridColumn4.Visible = True
        Me.GridColumn4.VisibleIndex = 3
        Me.GridColumn4.Width = 141
        '
        'GridColumn5
        '
        Me.GridColumn5.Caption = "Duyệt"
        Me.GridColumn5.FieldName = "duyet"
        Me.GridColumn5.Name = "GridColumn5"
        Me.GridColumn5.OptionsColumn.FixedWidth = True
        Me.GridColumn5.Visible = True
        Me.GridColumn5.VisibleIndex = 5
        Me.GridColumn5.Width = 80
        '
        'GridControl1
        '
        Me.GridControl1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GridControl1.Location = New System.Drawing.Point(12, 236)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(1082, 467)
        Me.GridControl1.TabIndex = 76
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'cmdLuu
        '
        Me.cmdLuu.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.cmdLuu.Enabled = False
        Me.cmdLuu.ImageOptions.Image = CType(resources.GetObject("cmdLuu.ImageOptions.Image"), System.Drawing.Image)
        Me.cmdLuu.Location = New System.Drawing.Point(270, 14)
        Me.cmdLuu.Name = "cmdLuu"
        Me.cmdLuu.Size = New System.Drawing.Size(80, 29)
        Me.cmdLuu.TabIndex = 12
        Me.cmdLuu.Text = "&Lưu"
        '
        'cmdThem
        '
        Me.cmdThem.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.cmdThem.ImageOptions.Image = CType(resources.GetObject("cmdThem.ImageOptions.Image"), System.Drawing.Image)
        Me.cmdThem.Location = New System.Drawing.Point(12, 14)
        Me.cmdThem.Name = "cmdThem"
        Me.cmdThem.Size = New System.Drawing.Size(80, 29)
        Me.cmdThem.TabIndex = 9
        Me.cmdThem.Text = "&Thêm"
        '
        'cmdSua
        '
        Me.cmdSua.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.cmdSua.Enabled = False
        Me.cmdSua.ImageOptions.Image = CType(resources.GetObject("cmdSua.ImageOptions.Image"), System.Drawing.Image)
        Me.cmdSua.Location = New System.Drawing.Point(98, 14)
        Me.cmdSua.Name = "cmdSua"
        Me.cmdSua.Size = New System.Drawing.Size(80, 29)
        Me.cmdSua.TabIndex = 10
        Me.cmdSua.Text = "&Sửa"
        '
        'cmdXoa
        '
        Me.cmdXoa.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.cmdXoa.Enabled = False
        Me.cmdXoa.ImageOptions.Image = CType(resources.GetObject("cmdXoa.ImageOptions.Image"), System.Drawing.Image)
        Me.cmdXoa.Location = New System.Drawing.Point(184, 14)
        Me.cmdXoa.Name = "cmdXoa"
        Me.cmdXoa.Size = New System.Drawing.Size(80, 29)
        Me.cmdXoa.TabIndex = 11
        Me.cmdXoa.Text = "&Xóa"
        '
        'GC2
        '
        Me.GC2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GC2.Controls.Add(Me.cmdLuu)
        Me.GC2.Controls.Add(Me.cmdThem)
        Me.GC2.Controls.Add(Me.cmdSua)
        Me.GC2.Controls.Add(Me.cmdXoa)
        Me.GC2.Location = New System.Drawing.Point(12, 173)
        Me.GC2.Name = "GC2"
        Me.GC2.ShowCaption = False
        Me.GC2.Size = New System.Drawing.Size(1015, 57)
        Me.GC2.TabIndex = 75
        Me.GC2.Text = "GroupControl2"
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(11, 39)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(117, 13)
        Me.LabelControl1.TabIndex = 4
        Me.LabelControl1.Text = "Tên sản phẩm Tiếng Việt"
        '
        'TextEdit2
        '
        Me.TextEdit2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.TextEdit2.EnterMoveNextControl = True
        Me.TextEdit2.Location = New System.Drawing.Point(152, 36)
        Me.TextEdit2.Name = "TextEdit2"
        Me.TextEdit2.Size = New System.Drawing.Size(916, 20)
        Me.TextEdit2.TabIndex = 2
        '
        'GroupControl1
        '
        Me.GroupControl1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupControl1.Controls.Add(Me.LabelControl2)
        Me.GroupControl1.Controls.Add(Me.cbMaS)
        Me.GroupControl1.Controls.Add(Me.cbDuyet)
        Me.GroupControl1.Controls.Add(Me.lblDuyet)
        Me.GroupControl1.Controls.Add(Me.ckbQcvn1)
        Me.GroupControl1.Controls.Add(Me.LabelControl6)
        Me.GroupControl1.Controls.Add(Me.LabelControl5)
        Me.GroupControl1.Controls.Add(Me.LabelControl1)
        Me.GroupControl1.Controls.Add(Me.TextEdit1)
        Me.GroupControl1.Controls.Add(Me.TextEdit2)
        Me.GroupControl1.Controls.Add(Me.TextEdit3)
        Me.GroupControl1.Location = New System.Drawing.Point(12, 12)
        Me.GroupControl1.Name = "GroupControl1"
        Me.GroupControl1.Size = New System.Drawing.Size(1081, 155)
        Me.GroupControl1.TabIndex = 74
        Me.GroupControl1.Text = "Thông tin doanh nghiệp"
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(257, 117)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(23, 13)
        Me.LabelControl2.TabIndex = 33
        Me.LabelControl2.Text = "Mã S"
        '
        'cbMaS
        '
        Me.cbMaS.EditValue = "A"
        Me.cbMaS.Location = New System.Drawing.Point(286, 114)
        Me.cbMaS.Name = "cbMaS"
        Me.cbMaS.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbMaS.Properties.Items.AddRange(New Object() {"A", "B", "C", "D", "E"})
        Me.cbMaS.Size = New System.Drawing.Size(64, 20)
        Me.cbMaS.TabIndex = 32
        '
        'cbDuyet
        '
        Me.cbDuyet.EditValue = "Chưa duyệt"
        Me.cbDuyet.Location = New System.Drawing.Point(151, 114)
        Me.cbDuyet.Name = "cbDuyet"
        Me.cbDuyet.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbDuyet.Properties.Items.AddRange(New Object() {"Đã duyệt", "Chưa duyệt"})
        Me.cbDuyet.Size = New System.Drawing.Size(100, 20)
        Me.cbDuyet.TabIndex = 31
        '
        'lblDuyet
        '
        Me.lblDuyet.Location = New System.Drawing.Point(12, 117)
        Me.lblDuyet.Name = "lblDuyet"
        Me.lblDuyet.Size = New System.Drawing.Size(101, 13)
        Me.lblDuyet.TabIndex = 14
        Me.lblDuyet.Text = "Trạng thái phê duyệt"
        '
        'ckbQcvn1
        '
        Me.ckbQcvn1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.ckbQcvn1.Location = New System.Drawing.Point(152, 88)
        Me.ckbQcvn1.Name = "ckbQcvn1"
        Me.ckbQcvn1.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.ckbQcvn1.Size = New System.Drawing.Size(916, 20)
        Me.ckbQcvn1.TabIndex = 30
        '
        'LabelControl6
        '
        Me.LabelControl6.Location = New System.Drawing.Point(12, 91)
        Me.LabelControl6.Name = "LabelControl6"
        Me.LabelControl6.Size = New System.Drawing.Size(75, 13)
        Me.LabelControl6.TabIndex = 29
        Me.LabelControl6.Text = "Chọn các QCVN"
        '
        'LabelControl5
        '
        Me.LabelControl5.Location = New System.Drawing.Point(12, 65)
        Me.LabelControl5.Name = "LabelControl5"
        Me.LabelControl5.Size = New System.Drawing.Size(118, 13)
        Me.LabelControl5.TabIndex = 8
        Me.LabelControl5.Text = "Tên sản phẩm Tiếng Anh"
        '
        'TextEdit1
        '
        Me.TextEdit1.Enabled = False
        Me.TextEdit1.EnterMoveNextControl = True
        Me.TextEdit1.Location = New System.Drawing.Point(151, 0)
        Me.TextEdit1.Name = "TextEdit1"
        Me.TextEdit1.Size = New System.Drawing.Size(43, 20)
        Me.TextEdit1.TabIndex = 0
        '
        'TextEdit3
        '
        Me.TextEdit3.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.TextEdit3.EnterMoveNextControl = True
        Me.TextEdit3.Location = New System.Drawing.Point(152, 62)
        Me.TextEdit3.Name = "TextEdit3"
        Me.TextEdit3.Size = New System.Drawing.Size(916, 20)
        Me.TextEdit3.TabIndex = 3
        '
        'btExportExcel
        '
        Me.btExportExcel.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btExportExcel.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btExportExcel.ImageOptions.Image = CType(resources.GetObject("btExportExcel.ImageOptions.Image"), System.Drawing.Image)
        Me.btExportExcel.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.BottomCenter
        Me.btExportExcel.Location = New System.Drawing.Point(1032, 173)
        Me.btExportExcel.Name = "btExportExcel"
        Me.btExportExcel.Size = New System.Drawing.Size(61, 57)
        Me.btExportExcel.TabIndex = 13
        '
        'GridColumn6
        '
        Me.GridColumn6.Caption = "Mã S"
        Me.GridColumn6.FieldName = "ma_s"
        Me.GridColumn6.Name = "GridColumn6"
        Me.GridColumn6.Visible = True
        Me.GridColumn6.VisibleIndex = 4
        '
        'frmTenSanPham
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1105, 715)
        Me.Controls.Add(Me.btExportExcel)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.GC2)
        Me.Controls.Add(Me.GroupControl1)
        Me.Name = "frmTenSanPham"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Quản lý tên sản phẩm"
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GC2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GC2.ResumeLayout(False)
        CType(Me.TextEdit2.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GroupControl1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl1.ResumeLayout(False)
        Me.GroupControl1.PerformLayout()
        CType(Me.cbMaS.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbDuyet.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.ckbQcvn1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.TextEdit1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.TextEdit3.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents cmdLuu As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents cmdThem As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents cmdSua As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents cmdXoa As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents GC2 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents TextEdit2 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents GroupControl1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents TextEdit1 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents TextEdit3 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents GridColumn1 As DevExpress.XtraGrid.Columns.GridColumn
    Friend WithEvents GridColumn2 As DevExpress.XtraGrid.Columns.GridColumn
    Friend WithEvents GridColumn3 As DevExpress.XtraGrid.Columns.GridColumn
    Friend WithEvents LabelControl5 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btExportExcel As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents ckbQcvn1 As DevExpress.XtraEditors.CheckedComboBoxEdit
    Friend WithEvents LabelControl6 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents GridColumn4 As DevExpress.XtraGrid.Columns.GridColumn
    Friend WithEvents GridColumn5 As DevExpress.XtraGrid.Columns.GridColumn
    Friend WithEvents cbDuyet As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents lblDuyet As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbMaS As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents GridColumn6 As DevExpress.XtraGrid.Columns.GridColumn
End Class
