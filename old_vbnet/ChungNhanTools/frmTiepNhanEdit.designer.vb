<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmTiepNhanEdit
    Inherits DevExpress.XtraBars.Ribbon.RibbonForm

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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmTiepNhanEdit))
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.RibbonControl1 = New DevExpress.XtraBars.Ribbon.RibbonControl()
        Me.btYKien = New DevExpress.XtraBars.BarButtonItem()
        Me.btSave = New DevExpress.XtraBars.BarButtonItem()
        Me.btXuatGcn = New DevExpress.XtraBars.BarButtonItem()
        Me.btXuatTbp = New DevExpress.XtraBars.BarButtonItem()
        Me.btClose = New DevExpress.XtraBars.BarButtonItem()
        Me.btPdg = New DevExpress.XtraBars.BarButtonItem()
        Me.btChuyenPheDuyet = New DevExpress.XtraBars.BarButtonItem()
        Me.btPheDuyet = New DevExpress.XtraBars.BarButtonItem()
        Me.btExport55Field = New DevExpress.XtraBars.BarButtonItem()
        Me.btChuyenThamDinh = New DevExpress.XtraBars.BarButtonItem()
        Me.btChuyenXuLy = New DevExpress.XtraBars.BarButtonItem()
        Me.btChoNopPhi = New DevExpress.XtraBars.BarButtonItem()
        Me.BtChungChi = New DevExpress.XtraBars.BarButtonItem()
        Me.btKqdk = New DevExpress.XtraBars.BarButtonItem()
        Me.BtTenSp = New DevExpress.XtraBars.BarButtonItem()
        Me.BtHangSanXuat = New DevExpress.XtraBars.BarButtonItem()
        Me.BtDoanhNghiep = New DevExpress.XtraBars.BarButtonItem()
        Me.btDn = New DevExpress.XtraBars.BarButtonItem()
        Me.BtTL = New DevExpress.XtraBars.BarButtonItem()
        Me.btTKHQ = New DevExpress.XtraBars.BarButtonItem()
        Me.RibbonPage1 = New DevExpress.XtraBars.Ribbon.RibbonPage()
        Me.RibbonPageGroup5 = New DevExpress.XtraBars.Ribbon.RibbonPageGroup()
        Me.RibbonPageGroup8 = New DevExpress.XtraBars.Ribbon.RibbonPageGroup()
        Me.RibbonPageGroup1 = New DevExpress.XtraBars.Ribbon.RibbonPageGroup()
        Me.rbgXuLy = New DevExpress.XtraBars.Ribbon.RibbonPageGroup()
        Me.RibbonPageGroup2 = New DevExpress.XtraBars.Ribbon.RibbonPageGroup()
        Me.RibbonStatusBar1 = New DevExpress.XtraBars.Ribbon.RibbonStatusBar()
        Me.RibbonPage2 = New DevExpress.XtraBars.Ribbon.RibbonPage()
        Me.TimerLoad = New System.Windows.Forms.Timer(Me.components)
        Me.SaveFileDialog = New System.Windows.Forms.SaveFileDialog()
        Me.FolderBrowserDialog = New System.Windows.Forms.FolderBrowserDialog()
        Me.lblGCNThayThe = New DevExpress.XtraEditors.LabelControl()
        Me.lblNgayTbp = New DevExpress.XtraEditors.LabelControl()
        Me.btGuiThamDinh = New DevExpress.XtraBars.BarButtonItem()
        Me.lblTrangThaiHs = New DevExpress.XtraEditors.LabelControl()
        Me.lblKyhieu = New DevExpress.XtraEditors.LabelControl()
        Me.lblIdPheDuyet = New DevExpress.XtraEditors.LabelControl()
        Me.lblNguonGoc = New DevExpress.XtraEditors.LabelControl()
        Me.lblSoTbp = New DevExpress.XtraEditors.LabelControl()
        Me.lblID = New DevExpress.XtraEditors.LabelControl()
        Me.lblSoHS = New DevExpress.XtraEditors.LabelControl()
        Me.lblPT = New DevExpress.XtraEditors.LabelControl()
        Me.lblGCN = New DevExpress.XtraEditors.LabelControl()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.RibbonControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GridControl1
        '
        Me.GridControl1.Location = New System.Drawing.Point(142, 164)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(1162, 543)
        Me.GridControl1.TabIndex = 0
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'RibbonControl1
        '
        Me.RibbonControl1.ExpandCollapseItem.Id = 0
        Me.RibbonControl1.Items.AddRange(New DevExpress.XtraBars.BarItem() {Me.RibbonControl1.ExpandCollapseItem, Me.RibbonControl1.SearchEditItem, Me.btYKien, Me.btSave, Me.btXuatGcn, Me.btXuatTbp, Me.btClose, Me.btPdg, Me.btChuyenPheDuyet, Me.btPheDuyet, Me.btExport55Field, Me.btChuyenThamDinh, Me.btChuyenXuLy, Me.btChoNopPhi, Me.BtChungChi, Me.btKqdk, Me.BtTenSp, Me.BtHangSanXuat, Me.BtDoanhNghiep, Me.btDn, Me.BtTL, Me.btTKHQ})
        Me.RibbonControl1.Location = New System.Drawing.Point(0, 0)
        Me.RibbonControl1.MaxItemId = 33
        Me.RibbonControl1.Name = "RibbonControl1"
        Me.RibbonControl1.Pages.AddRange(New DevExpress.XtraBars.Ribbon.RibbonPage() {Me.RibbonPage1})
        Me.RibbonControl1.Size = New System.Drawing.Size(1304, 158)
        Me.RibbonControl1.StatusBar = Me.RibbonStatusBar1
        '
        'btYKien
        '
        Me.btYKien.Caption = "Ý kiến xử lý"
        Me.btYKien.Id = 1
        Me.btYKien.ImageOptions.Image = CType(resources.GetObject("btYKien.ImageOptions.Image"), System.Drawing.Image)
        Me.btYKien.ImageOptions.LargeImage = CType(resources.GetObject("btYKien.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btYKien.LargeWidth = 60
        Me.btYKien.Name = "btYKien"
        '
        'btSave
        '
        Me.btSave.Caption = "Lưu"
        Me.btSave.Id = 2
        Me.btSave.ImageOptions.Image = CType(resources.GetObject("btSave.ImageOptions.Image"), System.Drawing.Image)
        Me.btSave.ImageOptions.LargeImage = CType(resources.GetObject("btSave.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btSave.LargeWidth = 80
        Me.btSave.Name = "btSave"
        '
        'btXuatGcn
        '
        Me.btXuatGcn.Caption = "Xuất Giấy chứng nhận"
        Me.btXuatGcn.Id = 6
        Me.btXuatGcn.ImageOptions.Image = CType(resources.GetObject("btXuatGcn.ImageOptions.Image"), System.Drawing.Image)
        Me.btXuatGcn.ImageOptions.LargeImage = CType(resources.GetObject("btXuatGcn.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btXuatGcn.LargeWidth = 80
        Me.btXuatGcn.Name = "btXuatGcn"
        '
        'btXuatTbp
        '
        Me.btXuatTbp.Caption = "Xuất thông báo phí"
        Me.btXuatTbp.Id = 7
        Me.btXuatTbp.ImageOptions.Image = CType(resources.GetObject("btXuatTbp.ImageOptions.Image"), System.Drawing.Image)
        Me.btXuatTbp.ImageOptions.LargeImage = CType(resources.GetObject("btXuatTbp.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btXuatTbp.LargeWidth = 80
        Me.btXuatTbp.Name = "btXuatTbp"
        '
        'btClose
        '
        Me.btClose.Caption = "Thoát"
        Me.btClose.Id = 12
        Me.btClose.ImageOptions.Image = CType(resources.GetObject("btClose.ImageOptions.Image"), System.Drawing.Image)
        Me.btClose.ImageOptions.LargeImage = CType(resources.GetObject("btClose.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btClose.LargeWidth = 80
        Me.btClose.Name = "btClose"
        '
        'btPdg
        '
        Me.btPdg.Caption = "Phiếu đánh giá"
        Me.btPdg.Id = 13
        Me.btPdg.ImageOptions.Image = CType(resources.GetObject("btPdg.ImageOptions.Image"), System.Drawing.Image)
        Me.btPdg.ImageOptions.LargeImage = CType(resources.GetObject("btPdg.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btPdg.LargeWidth = 60
        Me.btPdg.Name = "btPdg"
        '
        'btChuyenPheDuyet
        '
        Me.btChuyenPheDuyet.Caption = "Chuyển phê duyệt"
        Me.btChuyenPheDuyet.Id = 14
        Me.btChuyenPheDuyet.ImageOptions.Image = CType(resources.GetObject("btChuyenPheDuyet.ImageOptions.Image"), System.Drawing.Image)
        Me.btChuyenPheDuyet.ImageOptions.LargeImage = CType(resources.GetObject("btChuyenPheDuyet.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btChuyenPheDuyet.LargeWidth = 60
        Me.btChuyenPheDuyet.Name = "btChuyenPheDuyet"
        '
        'btPheDuyet
        '
        Me.btPheDuyet.Caption = "Phê duyệt"
        Me.btPheDuyet.Id = 15
        Me.btPheDuyet.ImageOptions.Image = CType(resources.GetObject("btPheDuyet.ImageOptions.Image"), System.Drawing.Image)
        Me.btPheDuyet.ImageOptions.LargeImage = CType(resources.GetObject("btPheDuyet.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btPheDuyet.LargeWidth = 60
        Me.btPheDuyet.Name = "btPheDuyet"
        '
        'btExport55Field
        '
        Me.btExport55Field.Caption = "Xuất DL 55 trường"
        Me.btExport55Field.Id = 19
        Me.btExport55Field.ImageOptions.Image = CType(resources.GetObject("btExport55Field.ImageOptions.Image"), System.Drawing.Image)
        Me.btExport55Field.ImageOptions.LargeImage = CType(resources.GetObject("btExport55Field.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btExport55Field.Name = "btExport55Field"
        '
        'btChuyenThamDinh
        '
        Me.btChuyenThamDinh.Caption = "Chuyển thẩm định"
        Me.btChuyenThamDinh.Id = 21
        Me.btChuyenThamDinh.ImageOptions.Image = CType(resources.GetObject("btChuyenThamDinh.ImageOptions.Image"), System.Drawing.Image)
        Me.btChuyenThamDinh.ImageOptions.LargeImage = CType(resources.GetObject("btChuyenThamDinh.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btChuyenThamDinh.LargeWidth = 60
        Me.btChuyenThamDinh.Name = "btChuyenThamDinh"
        '
        'btChuyenXuLy
        '
        Me.btChuyenXuLy.Caption = "Chuyển xử lý"
        Me.btChuyenXuLy.Id = 22
        Me.btChuyenXuLy.ImageOptions.Image = CType(resources.GetObject("btChuyenXuLy.ImageOptions.Image"), System.Drawing.Image)
        Me.btChuyenXuLy.ImageOptions.LargeImage = CType(resources.GetObject("btChuyenXuLy.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btChuyenXuLy.LargeWidth = 60
        Me.btChuyenXuLy.Name = "btChuyenXuLy"
        '
        'btChoNopPhi
        '
        Me.btChoNopPhi.Caption = "Đã xử lý xong, chờ nộp phí"
        Me.btChoNopPhi.Id = 23
        Me.btChoNopPhi.ImageOptions.Image = CType(resources.GetObject("btChoNopPhi.ImageOptions.Image"), System.Drawing.Image)
        Me.btChoNopPhi.ImageOptions.LargeImage = CType(resources.GetObject("btChoNopPhi.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btChoNopPhi.Name = "btChoNopPhi"
        '
        'BtChungChi
        '
        Me.BtChungChi.Caption = "CHỨNG CHỈ ISO"
        Me.BtChungChi.Id = 25
        Me.BtChungChi.ImageOptions.Image = CType(resources.GetObject("BtChungChi.ImageOptions.Image"), System.Drawing.Image)
        Me.BtChungChi.ImageOptions.LargeImage = CType(resources.GetObject("BtChungChi.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.BtChungChi.LargeWidth = 60
        Me.BtChungChi.Name = "BtChungChi"
        '
        'btKqdk
        '
        Me.btKqdk.Caption = "ĐVĐK VÀ KQĐK"
        Me.btKqdk.Id = 26
        Me.btKqdk.ImageOptions.Image = CType(resources.GetObject("btKqdk.ImageOptions.Image"), System.Drawing.Image)
        Me.btKqdk.ImageOptions.LargeImage = CType(resources.GetObject("btKqdk.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btKqdk.LargeWidth = 60
        Me.btKqdk.Name = "btKqdk"
        '
        'BtTenSp
        '
        Me.BtTenSp.Caption = "TÊN SẢN PHẨM VÀ QCVN"
        Me.BtTenSp.Id = 27
        Me.BtTenSp.ImageOptions.Image = CType(resources.GetObject("BtTenSp.ImageOptions.Image"), System.Drawing.Image)
        Me.BtTenSp.ImageOptions.LargeImage = CType(resources.GetObject("BtTenSp.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.BtTenSp.Name = "BtTenSp"
        '
        'BtHangSanXuat
        '
        Me.BtHangSanXuat.Caption = "HÃNG SẢN XUẤT"
        Me.BtHangSanXuat.Id = 28
        Me.BtHangSanXuat.ImageOptions.Image = CType(resources.GetObject("BtHangSanXuat.ImageOptions.Image"), System.Drawing.Image)
        Me.BtHangSanXuat.ImageOptions.LargeImage = CType(resources.GetObject("BtHangSanXuat.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.BtHangSanXuat.Name = "BtHangSanXuat"
        '
        'BtDoanhNghiep
        '
        Me.BtDoanhNghiep.Caption = "DOANH NGHIỆP"
        Me.BtDoanhNghiep.Id = 29
        Me.BtDoanhNghiep.ImageOptions.Image = CType(resources.GetObject("BtDoanhNghiep.ImageOptions.Image"), System.Drawing.Image)
        Me.BtDoanhNghiep.ImageOptions.LargeImage = CType(resources.GetObject("BtDoanhNghiep.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.BtDoanhNghiep.Name = "BtDoanhNghiep"
        '
        'btDn
        '
        Me.btDn.Caption = "Trao đổi với doanh nghiệp"
        Me.btDn.Id = 30
        Me.btDn.ImageOptions.Image = CType(resources.GetObject("btDn.ImageOptions.Image"), System.Drawing.Image)
        Me.btDn.ImageOptions.LargeImage = CType(resources.GetObject("btDn.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btDn.Name = "btDn"
        '
        'BtTL
        '
        Me.BtTL.Caption = "TÍNH MÃ NGUỒN GỐC TL"
        Me.BtTL.Id = 31
        Me.BtTL.ImageOptions.Image = CType(resources.GetObject("BtTL.ImageOptions.Image"), System.Drawing.Image)
        Me.BtTL.ImageOptions.LargeImage = CType(resources.GetObject("BtTL.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.BtTL.Name = "BtTL"
        '
        'btTKHQ
        '
        Me.btTKHQ.Caption = "TỜ KHAI HẢI QUAN"
        Me.btTKHQ.Id = 32
        Me.btTKHQ.ImageOptions.Image = CType(resources.GetObject("btTKHQ.ImageOptions.Image"), System.Drawing.Image)
        Me.btTKHQ.ImageOptions.LargeImage = CType(resources.GetObject("btTKHQ.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btTKHQ.Name = "btTKHQ"
        '
        'RibbonPage1
        '
        Me.RibbonPage1.Groups.AddRange(New DevExpress.XtraBars.Ribbon.RibbonPageGroup() {Me.RibbonPageGroup5, Me.RibbonPageGroup8, Me.RibbonPageGroup1, Me.rbgXuLy, Me.RibbonPageGroup2})
        Me.RibbonPage1.Name = "RibbonPage1"
        Me.RibbonPage1.Text = "Xử lý hồ sơ"
        '
        'RibbonPageGroup5
        '
        Me.RibbonPageGroup5.Alignment = DevExpress.XtraBars.Ribbon.RibbonPageGroupAlignment.Far
        Me.RibbonPageGroup5.Name = "RibbonPageGroup5"
        '
        'RibbonPageGroup8
        '
        Me.RibbonPageGroup8.ItemLinks.Add(Me.btChuyenPheDuyet)
        Me.RibbonPageGroup8.ItemLinks.Add(Me.btPheDuyet)
        Me.RibbonPageGroup8.ItemLinks.Add(Me.btChuyenThamDinh)
        Me.RibbonPageGroup8.ItemLinks.Add(Me.btChuyenXuLy)
        Me.RibbonPageGroup8.ItemLinks.Add(Me.btChoNopPhi)
        Me.RibbonPageGroup8.Name = "RibbonPageGroup8"
        Me.RibbonPageGroup8.Text = "Chuyển trạng thái hồ sơ"
        '
        'RibbonPageGroup1
        '
        Me.RibbonPageGroup1.ItemLinks.Add(Me.btYKien)
        Me.RibbonPageGroup1.ItemLinks.Add(Me.btDn)
        Me.RibbonPageGroup1.ItemLinks.Add(Me.btPdg)
        Me.RibbonPageGroup1.ItemLinks.Add(Me.btXuatGcn)
        Me.RibbonPageGroup1.ItemLinks.Add(Me.btXuatTbp)
        Me.RibbonPageGroup1.Name = "RibbonPageGroup1"
        Me.RibbonPageGroup1.Text = "Hồ sơ"
        '
        'rbgXuLy
        '
        Me.rbgXuLy.ItemLinks.Add(Me.BtDoanhNghiep)
        Me.rbgXuLy.ItemLinks.Add(Me.BtHangSanXuat)
        Me.rbgXuLy.ItemLinks.Add(Me.BtChungChi)
        Me.rbgXuLy.ItemLinks.Add(Me.btTKHQ)
        Me.rbgXuLy.ItemLinks.Add(Me.btKqdk)
        Me.rbgXuLy.ItemLinks.Add(Me.BtTenSp)
        Me.rbgXuLy.ItemLinks.Add(Me.BtTL)
        Me.rbgXuLy.Name = "rbgXuLy"
        Me.rbgXuLy.Text = "Cập nhật"
        '
        'RibbonPageGroup2
        '
        Me.RibbonPageGroup2.ItemLinks.Add(Me.btSave)
        Me.RibbonPageGroup2.ItemLinks.Add(Me.btExport55Field)
        Me.RibbonPageGroup2.ItemLinks.Add(Me.btClose)
        Me.RibbonPageGroup2.Name = "RibbonPageGroup2"
        Me.RibbonPageGroup2.Text = "Chức năng"
        '
        'RibbonStatusBar1
        '
        Me.RibbonStatusBar1.Location = New System.Drawing.Point(0, 713)
        Me.RibbonStatusBar1.Name = "RibbonStatusBar1"
        Me.RibbonStatusBar1.Ribbon = Me.RibbonControl1
        Me.RibbonStatusBar1.Size = New System.Drawing.Size(1304, 24)
        '
        'RibbonPage2
        '
        Me.RibbonPage2.Name = "RibbonPage2"
        Me.RibbonPage2.Text = "RibbonPage2"
        '
        'TimerLoad
        '
        Me.TimerLoad.Enabled = True
        '
        'SaveFileDialog
        '
        Me.SaveFileDialog.FileName = "TN"
        Me.SaveFileDialog.Filter = "Microsoft Word (*.docx)|*.docx"
        '
        'FolderBrowserDialog
        '
        Me.FolderBrowserDialog.RootFolder = System.Environment.SpecialFolder.MyComputer
        '
        'lblGCNThayThe
        '
        Me.lblGCNThayThe.Location = New System.Drawing.Point(45, 246)
        Me.lblGCNThayThe.Name = "lblGCNThayThe"
        Me.lblGCNThayThe.Size = New System.Drawing.Size(4, 13)
        Me.lblGCNThayThe.TabIndex = 3
        Me.lblGCNThayThe.Text = "-"
        '
        'lblNgayTbp
        '
        Me.lblNgayTbp.Location = New System.Drawing.Point(45, 408)
        Me.lblNgayTbp.Name = "lblNgayTbp"
        Me.lblNgayTbp.Size = New System.Drawing.Size(44, 13)
        Me.lblNgayTbp.TabIndex = 6
        Me.lblNgayTbp.Text = "Ngày tbp"
        '
        'btGuiThamDinh
        '
        Me.btGuiThamDinh.Caption = "Gửi thẩm định hồ sơ"
        Me.btGuiThamDinh.Id = 18
        Me.btGuiThamDinh.ImageOptions.Image = CType(resources.GetObject("btGuiThamDinh.ImageOptions.Image"), System.Drawing.Image)
        Me.btGuiThamDinh.ImageOptions.LargeImage = CType(resources.GetObject("btGuiThamDinh.ImageOptions.LargeImage"), System.Drawing.Image)
        Me.btGuiThamDinh.LargeWidth = 80
        Me.btGuiThamDinh.Name = "btGuiThamDinh"
        '
        'lblTrangThaiHs
        '
        Me.lblTrangThaiHs.Location = New System.Drawing.Point(45, 294)
        Me.lblTrangThaiHs.Name = "lblTrangThaiHs"
        Me.lblTrangThaiHs.Size = New System.Drawing.Size(78, 13)
        Me.lblTrangThaiHs.TabIndex = 8
        Me.lblTrangThaiHs.Text = "Trạng thái hồ sơ"
        '
        'lblKyhieu
        '
        Me.lblKyhieu.Location = New System.Drawing.Point(45, 313)
        Me.lblKyhieu.Name = "lblKyhieu"
        Me.lblKyhieu.Size = New System.Drawing.Size(35, 13)
        Me.lblKyhieu.TabIndex = 10
        Me.lblKyhieu.Text = "Ký hiệu"
        '
        'lblIdPheDuyet
        '
        Me.lblIdPheDuyet.Location = New System.Drawing.Point(45, 332)
        Me.lblIdPheDuyet.Name = "lblIdPheDuyet"
        Me.lblIdPheDuyet.Size = New System.Drawing.Size(54, 13)
        Me.lblIdPheDuyet.TabIndex = 12
        Me.lblIdPheDuyet.Text = "idpheduyet"
        '
        'lblNguonGoc
        '
        Me.lblNguonGoc.Location = New System.Drawing.Point(45, 366)
        Me.lblNguonGoc.Name = "lblNguonGoc"
        Me.lblNguonGoc.Size = New System.Drawing.Size(51, 13)
        Me.lblNguonGoc.TabIndex = 14
        Me.lblNguonGoc.Text = "Nguồn gốc"
        '
        'lblSoTbp
        '
        Me.lblSoTbp.Location = New System.Drawing.Point(45, 389)
        Me.lblSoTbp.Name = "lblSoTbp"
        Me.lblSoTbp.Size = New System.Drawing.Size(31, 13)
        Me.lblSoTbp.TabIndex = 16
        Me.lblSoTbp.Text = "Số tbp"
        '
        'lblID
        '
        Me.lblID.Location = New System.Drawing.Point(45, 463)
        Me.lblID.Name = "lblID"
        Me.lblID.Size = New System.Drawing.Size(11, 13)
        Me.lblID.TabIndex = 18
        Me.lblID.Text = "ID"
        '
        'lblSoHS
        '
        Me.lblSoHS.Location = New System.Drawing.Point(45, 482)
        Me.lblSoHS.Name = "lblSoHS"
        Me.lblSoHS.Size = New System.Drawing.Size(28, 13)
        Me.lblSoHS.TabIndex = 19
        Me.lblSoHS.Text = "Số HS"
        '
        'lblPT
        '
        Me.lblPT.Location = New System.Drawing.Point(45, 501)
        Me.lblPT.Name = "lblPT"
        Me.lblPT.Size = New System.Drawing.Size(12, 13)
        Me.lblPT.TabIndex = 20
        Me.lblPT.Text = "PT"
        '
        'lblGCN
        '
        Me.lblGCN.Location = New System.Drawing.Point(45, 520)
        Me.lblGCN.Name = "lblGCN"
        Me.lblGCN.Size = New System.Drawing.Size(21, 13)
        Me.lblGCN.TabIndex = 21
        Me.lblGCN.Text = "GCN"
        '
        'frmTiepNhanEdit
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1304, 737)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.RibbonStatusBar1)
        Me.Controls.Add(Me.lblNgayTbp)
        Me.Controls.Add(Me.lblGCNThayThe)
        Me.Controls.Add(Me.lblTrangThaiHs)
        Me.Controls.Add(Me.lblKyhieu)
        Me.Controls.Add(Me.lblIdPheDuyet)
        Me.Controls.Add(Me.lblNguonGoc)
        Me.Controls.Add(Me.lblSoTbp)
        Me.Controls.Add(Me.lblGCN)
        Me.Controls.Add(Me.lblPT)
        Me.Controls.Add(Me.lblSoHS)
        Me.Controls.Add(Me.lblID)
        Me.Controls.Add(Me.RibbonControl1)
        Me.KeyPreview = True
        Me.Name = "frmTiepNhanEdit"
        Me.Ribbon = Me.RibbonControl1
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.StatusBar = Me.RibbonStatusBar1
        Me.Text = "Cập nhật hồ sơ"
        Me.WindowState = System.Windows.Forms.FormWindowState.Maximized
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.RibbonControl1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents RibbonControl1 As DevExpress.XtraBars.Ribbon.RibbonControl
    Friend WithEvents RibbonPage1 As DevExpress.XtraBars.Ribbon.RibbonPage
    Friend WithEvents RibbonPageGroup1 As DevExpress.XtraBars.Ribbon.RibbonPageGroup
    Friend WithEvents RibbonPageGroup2 As DevExpress.XtraBars.Ribbon.RibbonPageGroup
    Friend WithEvents RibbonStatusBar1 As DevExpress.XtraBars.Ribbon.RibbonStatusBar
    Friend WithEvents RibbonPage2 As DevExpress.XtraBars.Ribbon.RibbonPage
    Friend WithEvents btYKien As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btSave As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btXuatGcn As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btXuatTbp As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents RibbonPageGroup5 As DevExpress.XtraBars.Ribbon.RibbonPageGroup
    Friend WithEvents TimerLoad As Timer
    Friend WithEvents btClose As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btPdg As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents SaveFileDialog As SaveFileDialog
    Friend WithEvents FolderBrowserDialog As FolderBrowserDialog
    Friend WithEvents btChuyenPheDuyet As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btPheDuyet As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents lblGCNThayThe As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblNgayTbp As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btExport55Field As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btGuiThamDinh As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btChuyenThamDinh As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btChuyenXuLy As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btChoNopPhi As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents rbgXuLy As DevExpress.XtraBars.Ribbon.RibbonPageGroup
    Friend WithEvents lblTrangThaiHs As DevExpress.XtraEditors.LabelControl
    Friend WithEvents BtChungChi As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents btKqdk As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents BtTenSp As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents lblKyhieu As DevExpress.XtraEditors.LabelControl
    Friend WithEvents BtHangSanXuat As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents RibbonPageGroup8 As DevExpress.XtraBars.Ribbon.RibbonPageGroup
    Friend WithEvents BtDoanhNghiep As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents lblIdPheDuyet As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btDn As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents lblNguonGoc As DevExpress.XtraEditors.LabelControl
    Friend WithEvents BtTL As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents lblSoTbp As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btTKHQ As DevExpress.XtraBars.BarButtonItem
    Friend WithEvents lblID As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblSoHS As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblPT As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblGCN As DevExpress.XtraEditors.LabelControl
End Class
