Imports DevExpress.Data
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Controls
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Views.Base
Imports DevExpress.XtraGrid.Views.Grid
Imports GemBox.Document

Imports GemBox.Spreadsheet
Imports MySqlConnector
Imports System.Drawing

Public Class frmTiepNhanEdit1
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable
    Dim UnSave As Boolean = False

    Dim NeedUpdateGcn As Boolean = False

    'Private repoHSX As RepositoryItemSearchLookUpEdit
    'Private repoTenSpVn As RepositoryItemSearchLookUpEdit

    Private Sub frmTiepNhanEdit_KeyDown(sender As Object, e As KeyEventArgs) Handles Me.KeyDown

        If e.Control AndAlso e.KeyCode = Keys.S Then
            e.SuppressKeyPress = True
            Luu()
        End If
    End Sub

    Private Sub RepoTenSpVn_EditValueChanged(sender As Object, e As EventArgs)
        Dim view = GridView1
        If view.FocusedColumn.FieldName <> "Tên sản phẩm - Tiếng Việt" Then Exit Sub
        Dim editor = TryCast(view.ActiveEditor, SearchLookUpEdit)
        If editor Is Nothing Then Exit Sub
        Dim row = editor.Properties.View.GetFocusedDataRow()
        If row Is Nothing Then Exit Sub
        view.SetRowCellValue(view.FocusedRowHandle, "Tên sản phẩm - Tiếng Anh", row("ten_san_pham_en").ToString())
    End Sub

    Private Sub RepoHSX_EditValueChanged(sender As Object, e As EventArgs)
        Dim view = GridView1
        If view.FocusedColumn.FieldName <> "Hãng sản xuất - Tiếng Việt" Then Exit Sub
        Dim editor = TryCast(view.ActiveEditor, SearchLookUpEdit)
        If editor Is Nothing Then Exit Sub
        Dim row = editor.Properties.View.GetFocusedDataRow()
        If row Is Nothing Then Exit Sub
        view.SetRowCellValue(view.FocusedRowHandle, "Hãng sản xuất - Tiếng Anh", row("hang_san_xuat_en").ToString())
    End Sub

    Private Sub frmTiepNhanEdit_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        btDn.Enabled = quyenxl
        rbgXuLy2.Visible = quyenxl
        If quyenpd = True Then
            btChuyenTDTT.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            BtThuHoiTDTT.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
        Else
            btChuyenTDTT.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
            BtThuHoiTDTT.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
        End If

        RbCapGcn.Visible = quyentdtt
        RibbonChuyenTrangThai.Visible = Not quyentdtt
        If trang_thai_hs = "Đang thẩm định tập trung" Then
            BtCapGcn.Enabled = True
        Else
            BtCapGcn.Enabled = False
        End If

        Me.Left = frmMain.Left
        Me.Width = frmMain.Width
        Me.Height = frmMain.Height
        Me.Top = frmMain.Top
        SplitContainerControl1.Dock = DockStyle.Fill
        rbgXuLy2.Enabled = False
        btSave.Enabled = False

        btChuyenTDTT.Enabled = False
        btChuyenPheDuyetNB.Enabled = False
        btChuyenXuLy.Enabled = False
        btChuyenThamDinh.Enabled = False
        btYKien.Enabled = True
        btDn.Enabled = True
        btChoNopPhi.Enabled = False
        BtThuHoiTDTT.Enabled = False

        If nguoixuly = hoten Then
            BtCopy.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            btDel.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            btSync.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            btChoNopPhi.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            btChuyenThamDinh.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            btChuyenPheDuyetNB.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
        Else
            BtCopy.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
            btDel.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
            btSync.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
            btChoNopPhi.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
            btChuyenThamDinh.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
            btChuyenPheDuyetNB.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
        End If
        If nguoithamdinh = hoten Then
            btChuyenXuLy.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
        Else
            btChuyenXuLy.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
        End If
        BtThuHoiGuiPDNB.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
        Select Case trang_thai_hs.ToLower
            Case "đăng ký mới"

            Case "đang thẩm định"
                btChuyenXuLy.Enabled = True
            Case "đang xử lý", "thẩm định nhất trí", "thẩm định chưa nhất trí", "không phê duyệt"
                If nguoixuly = hoten Then
                    btChuyenThamDinh.Enabled = True
                    btChuyenPheDuyetNB.Enabled = True
                    rbgXuLy2.Enabled = quyenxl
                End If
            Case "chờ phê duyệt", "đang phê duyệt", "chờ phê duyệt nội bộ", "đang phê duyệt nội bộ"
                If quyenpd = True Then
                    btChuyenTDTT.Enabled = True
                End If
                If nguoixuly = hoten Then
                    BtThuHoiGuiPDNB.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
                End If
            Case "Thẩm định tập trung"

            Case "hoàn thành"
                btYKien.Enabled = False
                btDn.Enabled = False
            Case "không cấp gcn, cấp tbp", "cấp gcn, cấp tbp", "không cấp gcn, không cấp tbp", "cấp gcn, không cấp tbp"
                If nguoixuly = hoten Then
                    btChoNopPhi.Enabled = True
                End If
            Case "chờ thẩm định tập trung"

                BtThuHoiTDTT.Enabled = quyenpd
            Case Else
        End Select
    End Sub

    Private Sub GridView1_CellValueChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs) Handles GridView1.CellValueChanged
        btSave.Enabled = True
        UnSave = True
        If e.Column.FieldName <> "last_edit" Then
            If hoten = nguoixuly Then
                GridView1.SetRowCellValue(GridView1.FocusedRowHandle, "last_edit", hoten)
            End If
        End If
        Select Case e.Column.FieldName
            Case "Mã S", "Mã PPP", "Mã TL"
                Update1Row(GridView1.FocusedRowHandle)
            Case Else

        End Select
    End Sub

    Public Sub UpdateSoGcn()
        If NeedUpdateGcn = True Then
            For i As Integer = 0 To GridView1.RowCount - 1
                Update1Row(i)
            Next
            NeedUpdateGcn = False
        End If
    End Sub

    Private Sub Update1Row(ByVal Row As Integer)
        Dim mas As String = GridView1.GetRowCellDisplayText(Row, "Mã S")
        Dim mappp As String = GridView1.GetRowCellDisplayText(Row, "Mã PPP")
        Dim matl As String = GridView1.GetRowCellDisplayText(Row, "Mã TL")
        Dim sogcn As String = GridView1.GetRowCellDisplayText(Row, "Số GCN")
        Select Case sogcn.Substring(0, 1).ToUpper
            Case "A", "B", "C"
                If sogcn.Length = 17 Then
                    GridView1.SetRowCellValue(Row, "Số GCN", $"{sogcn.Substring(0, 11)}{mas}{mappp}{matl}")
                End If
            Case "T"
                Dim leftGCN As String = LayMa(sogcn)
                If leftGCN <> sogcn Then
                    GridView1.SetRowCellValue(Row, "Số GCN", $"{leftGCN}{mas}{mappp}{matl}")
                End If
            Case Else
        End Select
    End Sub

    Private Function LayMa(s As String) As String
        Dim key As String = "DDMMYY"
        Dim pos As Integer = s.IndexOf(key)

        If pos >= 0 Then
            Return s.Substring(0, pos + key.Length)
        End If

        Return s
    End Function

    Private Sub Luu()
        Try
            GridView1.PostEditor()
            GridView1.UpdateCurrentRow()
            If dt1.GetChanges() IsNot Nothing Then
                adapter1.Update(dt1)
                dt1.AcceptChanges()
                dt1.Clear()
                adapter1.Fill(dt1)
                btSave.Enabled = False
                UnSave = False
                TimerLoad.Enabled = True
                NeedReload = True
            End If
        Catch ex As Exception
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try
    End Sub

    Private Sub GridView1_RowDeleted(sender As Object, e As RowDeletedEventArgs) Handles GridView1.RowDeleted
        btSave.Enabled = True
    End Sub

    Private Sub frmTiepNhanEdit_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        If UnSave = True Then
            If MsgBox("Các thay đổi chưa được lưu, bạn có muốn lưu không?", vbYesNo) = MsgBoxResult.Yes Then
                Luu()
            End If
        End If
        frmMain.tmLoad.Enabled = NeedReload
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub

    Private Sub GridView1_RowCellClick(sender As Object, e As RowCellClickEventArgs) Handles GridView1.RowCellClick
        NeedReload = False
        Dim cellValue As Object = GridView1.GetRowCellValue(e.RowHandle, e.Column)
        sogcn = lblID.Text
        Select Case e.Column.FieldName
            Case "Thông tin bổ sung"

            Case "Hãng sản xuất - Tiếng Việt", "Hãng sản xuất - Tiếng Anh"
                'BtHangSanXuat_ItemClick(Nothing, Nothing)
            Case "Đơn vị đề nghị CNHQ - Tiếng Việt", "Đơn vị đề nghị CNHQ - Tiếng Anh"
                'BtDoanhNghiep_ItemClick(Nothing, Nothing)
            Case "Tên ĐVĐK - Tiếng Việt", "Tên ĐVĐK - Tiếng Anh"
                'btKqdk_ItemClick(Nothing, Nothing)
        End Select

    End Sub

    Private Sub GridView1_CustomRowCellEditForEditing(sender As Object, e As CustomRowCellEditEventArgs) Handles GridView1.CustomRowCellEditForEditing
        ' Kiểm tra cột
        If e.Column.FieldName = "PTCN" Then
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo({"1", "3", "5", "7"})
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Trả kết quả tại" Then
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo({"Trả KQ tại MB", "Trả KQ tại MN", "Trả KQ tại MT"})
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Hình thức trả" Then
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo({"Trả Trực tiếp", "Trả Chuyển phát nhanh"})
            e.RepositoryItem = repoCombo
        End If
        If e.Column.FieldName = "Nguồn gốc" Then
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo({"Nhập khẩu", "SXTN"})
            e.RepositoryItem = repoCombo
        End If
        If e.Column.FieldName = "Loại chứng chỉ" Then
            Dim sql As String = $"SELECT loai_chung_chi FROM tblloaicc ORDER BY id"
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo(sql, "loai_chung_chi")
            e.RepositoryItem = repoCombo
        End If
    End Sub

    Private Sub GridView1_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles GridView1.RowCellStyle

        If e.RowHandle < 0 Then Exit Sub

        Dim view As GridView = CType(sender, GridView)

        Dim cellValue As Object = view.GetRowCellValue(e.RowHandle, e.Column)

        If cellValue Is DBNull.Value OrElse cellValue Is Nothing OrElse cellValue.ToString.Trim = "" Then
            'e.Appearance.BackColor = System.Drawing.Color.LightCyan
        End If
        If e.Column.OptionsColumn.AllowEdit = True Then
            e.Appearance.BackColor = System.Drawing.Color.White
        Else
            e.Appearance.BackColor = System.Drawing.Color.Gainsboro
        End If
        Dim TTHS As Object = view.GetRowCellValue(e.RowHandle, "Trạng thái hồ sơ")
        If TTHS Is DBNull.Value OrElse TTHS Is Nothing Then
        Else
            If e.Column.FieldName = "Trạng thái hồ sơ" Then
                Select Case TTHS.ToString
                    Case "Chờ phân công"
                        e.Appearance.BackColor = System.Drawing.Color.GreenYellow
                    Case "Đang xử lý"
                        e.Appearance.BackColor = System.Drawing.Color.LightBlue
                    Case "Đang thẩm định"
                        e.Appearance.BackColor = System.Drawing.Color.LightGreen
                    Case "Đã thẩm định", "Thẩm định nhất trí"
                        e.Appearance.BackColor = System.Drawing.Color.LightGoldenrodYellow
                    Case "Thẩm định chưa nhất trí"
                        e.Appearance.BackColor = System.Drawing.Color.OrangeRed
                    Case "Chờ ký duyệt"
                        e.Appearance.BackColor = System.Drawing.Color.Azure
                    Case "Đang phê duyệt", "Đã phê duyệt, cấp GCN", "Đã phê duyệt, không cấp GCN"
                        e.Appearance.BackColor = System.Drawing.Color.LightCyan
                    Case "Không phê duyệt"
                        e.Appearance.BackColor = System.Drawing.Color.LightPink
                    Case "Chờ luân chuyển", "Đang luân chuyển"
                        e.Appearance.BackColor = System.Drawing.Color.Chocolate
                    Case "Chờ nộp phí"
                        e.Appearance.BackColor = System.Drawing.Color.YellowGreen
                    Case "Hoàn thành"
                        e.Appearance.BackColor = System.Drawing.Color.LightGreen
                End Select
            End If
        End If
    End Sub

    Private Sub btSave_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btSave.ItemClick
        Luu()
    End Sub

    Private Sub btYKien_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btYKien.ItemClick
        If lblID.Text = "0" Then
            Exit Sub
        End If
        stt = lblSTT.Text
        kyhieu = lblKyhieu.Text
        id1 = CInt(lblID.Text)
        sohoso = lblSoHS.Text
        NeedReload = False
        Dim frm = New frmYKien1
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerYKien.Enabled = NeedReload
    End Sub

    Private Sub btXuatGcn_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btXuatGcn.ItemClick
        sohoso = lblSoHS.Text
        sogcn = lblGCN.Text
        Dim frm = New frmExportGcn("")
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
    End Sub

    Private Sub btXuatTbp_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btXuatTbp.ItemClick
        If IsDate(lblNgayTbp.Text) Then
            stringngaycapgcn = $"{Convert.ToDateTime(lblNgayTbp.Text):dd/MM/yyyy}"
        Else
            stringngaycapgcn = $"{Now:dd/MM/yyyy}"
        End If
        GcnThayThe = lblGCNThayThe.Text
        stt = lblSTT.Text
        kyhieu = lblKyhieu.Text
        id1 = CInt(lblID.Text)
        sohoso = lblSoHS.Text
        idpheduyet = lblIdPheDuyet.Text
        trang_thai_hs = lblTrangThaiHs.Text
        Dim frm = New frmBaoPhi
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Cursor = Cursors.WaitCursor
        Dim dkloc As String
        Dim trangthai As String = IIf(nguoixuly = hoten, TrangthaiNXL, TrangthaiNTD).ToString
        If lblIdPheDuyet.Text.Length > 0 And lblIdPheDuyet.Text <> "idpheduyet" Then
            idpheduyet = lblIdPheDuyet.Text
            dkloc = $"so_ho_so='{sohoso}' AND idpheduyet = '{idpheduyet}'"
        Else
            idpheduyet = ""
            dkloc = $"so_ho_so='{sohoso}' AND trang_thai = '{trang_thai_hs}'"
        End If
        MyUpdateData("UPDATE tblcnhq a LEFT JOIN tblcanbo b ON a.nguoi_tiep_nhan=b.hoten SET a.ma_i=b.ma_i WHERE a.ma_i IS NULL AND a.nguoi_tiep_nhan IS NOT NULL")
        Dim sql1 As String = $"SELECT id,trang_thai 'Trạng thái hồ sơ',
            so_ho_so 'Số hồ sơ',            
            ngay_tiep_nhan 'Ngày tiếp nhận',
            nguoi_tiep_nhan 'Người tiếp nhận',
            nguoi_xu_ly 'Người xử lý',
            nguoi_tham_dinh 'Người thẩm định',            
            don_vi_de_nghi_cnhq_vn 'Đơn vị đề nghị CNHQ - Tiếng Việt',
            don_vi_de_nghi_cnhq_en 'Đơn vị đề nghị CNHQ - Tiếng Anh',
            ma_so_dn 'Mã số đơn vị',
            dia_chi_dang_ky_kinh_doanh 'Địa chỉ đăng ký kinh doanh - Tiếng Việt',
            dia_chi_en 'Địa chỉ đăng ký kinh doanh - Tiếng Anh',
            email_nhan_hoa_don 'Email nhận hóa đơn',
            ten_don_vi_bao_phi 'Tên đơn vị báo phí',
            ma_so_dn_bao_phi 'Mã số đơn vị báo phí',
            dia_chi_dkkd_don_vi_bao_phi 'Địa chỉ ĐKKD đơn vị báo phí',
            nguoi_lien_he 'Người liên hệ',
            so_dien_thoai 'Số điện thoại',
            ten_san_pham_vn 'Tên sản phẩm - Tiếng Việt',
            ten_san_pham_en 'Tên sản phẩm - Tiếng Anh',
            nhanhieu 'Nhãn hiệu',
            ky_hieu 'Ký hiệu',
            thong_tin_bo_sung 'Thông tin bổ sung',
            quy_chuan_ky_thuat 'QCVN',
            ghi_chu_qcvn 'Ghi chú QCVN',
            ma_hs 'Mã HS',
            hang_san_xuat_vn 'Hãng sản xuất - Tiếng Việt',
            hang_san_xuat_en 'Hãng sản xuất - Tiếng Anh',
            nha_may_san_xuat 'Nhà máy sản xuất',
            dia_chi_noi_san_xuat 'Địa chỉ nơi sản xuất',
            phuong_thuc_chung_nhan 'PTCN', 
            so_gcn_iso_pt1 'Số GCN ISO',
            ngay_cap_iso_pt1 'Ngày cấp ISO',
            ngay_het_han_iso_pt1 'Ngày hết hạn ISO',
            to_chuc_cap_iso_pt1 'Tổ chức cấp ISO',
            loai_chung_chi 'Loại chứng chỉ',
            so_dang_ky_ktcl_pt7 'Số đăng ký KTCL',
            ngay_xac_nhan_dang_ky_ktcl_pt7 'Ngày xác nhận đăng ký KTCL',
            so_to_khai_hai_quan_pt7 'Số tờ khai hải quan',
            ngay_to_khai_hai_quan_pt7 'Ngày tờ khai hải quan',
            so_luong_sp_cua_lo_hang_pt7 'Số lượng lô hàng',
            ghi_chu_thong_tin_lo_hang_pt7 'Ghi chú thông tin lô hàng',
            so_hoa_don_pt7 'Số hóa đơn của lô hàng',
            ngay_hoa_don_pt7 'Ngày hóa đơn của lô hàng',
            dia_chi_danh_gia 'Địa chỉ đánh giá, lấy mẫu',
            ngaydg 'Ngày đánh giá',
            ngay_hoan_thanh_dg 'Ngày hoàn thành đánh giá',
            nguon_goc_nhap_khau_sxtn 'Nguồn gốc',
            nguon_goc_sp_mau 'Nguồn gốc SP mẫu',
            so_ket_qua_do_kiem 'Số KQĐK',
            ngay_cap_ket_qua_do 'Ngày KQĐK',
            ten_don_vi_do_kiem_vn 'Tên ĐVĐK - Tiếng Việt',
            ten_don_vi_do_kiem_en 'Tên ĐVĐK - Tiếng Anh',
            serial_mau_san_pham_do_kiem 'Serial mẫu SP',
            ma_i 'Mã I',
            loaihinh_cnhq 'Mã S',
            ma_nhom_san_pham_ppp 'Mã PPP',
            ma_nguon_goc_tl 'Mã TL',        
            ngay_tbp 'Ngày thông báo nộp tiền',
            so_thong_bao_nop_tien 'Số thông báo nộp tiền',so_gcn AS 'Số GCN',
            ngay_cap_gcn 'Ngày cấp GCN',
            ngay_het_han_gcn 'Ngày hết hạn GCN',            
            deadline 'Hạn xử lý',
            so_serial_phoi_gcn 'Số Serial phôi GCN',
            ngay_an_thong_tin 'Ngày ẩn thông tin',
            ghi_chu_ve_hieu_luc_gcn 'Ghi chú về hiệu lực GCN',
            gcnthaythe 'GCN thay thế',
            idpheduyet 'ID Phê duyệt',last_edit,stt 'STT',so_lan_thu_hoi_pd 'Số lần thu hồi phê duyệt',hinhthuc 'Hình thức Combo',tra_kq_tai 'Trả kết quả tại',hinh_thuc_tra 'Hình thức trả',nhac_nho
            FROM tblcnhq WHERE {dkloc}"

        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1) With {
        .ConflictOption = ConflictOption.OverwriteChanges
        }
        dt1 = New DataTable()
        adapter1.Fill(dt1)
        If dt1.Rows.Count = 0 Then
            Me.Close()
            Exit Sub
        End If
        GridControl1.DataSource = dt1
        'MsgBox(dt1.Rows.Count)
        bindControl(lblSTT, dt1, "STT")
        bindControl(lblSoHS, dt1, "Số hồ sơ")
        bindControl(lblGCN, dt1, "Số GCN")
        bindControl(lblID, dt1, "id")
        bindControl(lblPT, dt1, "PTCN")
        bindControl(lblNgayTbp, dt1, "Ngày thông báo nộp tiền")
        bindControl(lblGCNThayThe, dt1, "GCN thay thế")
        bindControl(lblTrangThaiHs, dt1, "Trạng thái hồ sơ")
        bindControl(lblKyhieu, dt1, "Ký hiệu")
        bindControl(lblIdPheDuyet, dt1, "ID Phê duyệt")
        bindControl(lblNguonGoc, dt1, "Nguồn gốc")
        bindControl(lblSoTbp, dt1, "Số thông báo nộp tiền")
        bindControl(lbltensp, dt1, "Tên sản phẩm - Tiếng Việt")
        bindControl(lbliso, dt1, "Số GCN ISO")
        bindControl(lblLastEdit, dt1, "last_edit")
        bindControl(lblDN1, dt1, "Đơn vị đề nghị CNHQ - Tiếng Việt")

        GridView1.Columns(0).Visible = False

        Dim listDisableMemo As String() = {"Mã hồ sơ", "Mã I", "Mã S", "Mã PPP", "Mã TL", "Số lượng lô hàng", "Số lần thu hồi phê duyệt",
            "Nguồn gốc", "Hình thức Combo", "Số GCN"}

        For i As Integer = 1 To dt1.Columns.Count - 1
            If trang_thai_hs <> "HS cũ" Then
                If nguoixuly <> "" AndAlso nguoixuly <> hoten AndAlso hoten <> "Vũ Trọng Thinh" Then
                    GridView1.Columns(i).OptionsColumn.AllowEdit = False
                End If
            End If

            If dt1.Columns(i).DataType.ToString <> "System.DateTime" Then
                If Not listDisableMemo.Contains(dt1.Columns(i).ColumnName) Then
                    AddRepoMemo(GridControl1, GridView1, i)
                End If
            Else
                AddRepoDate(GridControl1, GridView1, i)
            End If

        Next
        If hoten <> "Vũ Trọng Thinh" Then
            FormatGrid(GridView1, False, False)
        End If
        Select Case trang_thai_hs
            Case "Đăng ký mới", "HS cũ"
                FormatGrid(GridView1, True, False)
            Case "Đang xử lý", "Không phê duyệt", "Không nhất trí", "Thẩm định chưa nhất trí", "Thẩm định nhất trí"
                FormatGrid(GridView1, True, False)
            Case Else
        End Select


        GridView1.Columns("Mã I").OptionsColumn.AllowEdit = False
        'GridView1.Columns("STT").OptionsColumn.AllowEdit = False
        GridView1.Columns("STT").AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
        GridView1.Columns("STT").AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
        Dim ListEnableEdit As String() = {"1", "2", "3", "4", "5", "6", "Số thông báo nộp tiền", "Ngày thông báo nộp tiền",
            "Ngày cấp GCN", "Hạn xử lý", "Số lần thu hồi phê duyệt", "Hình thức Combo", "Số GCN"
        }
        For i As Integer = 0 To ListEnableEdit.Length - 1
            If trang_thai_hs <> "HS cũ" AndAlso hoten <> "Vũ Trọng Thinh" Then
                If IsNumeric(ListEnableEdit(i)) = True Then
                    GridView1.Columns(CInt(ListEnableEdit(i))).OptionsColumn.AllowEdit = False
                Else
                    GridView1.Columns(ListEnableEdit(i)).OptionsColumn.AllowEdit = False
                End If

            End If
        Next

        GridView1.Columns("STT").Fixed = DevExpress.XtraGrid.Columns.FixedStyle.Left
        GridView1.Columns("Ký hiệu").Fixed = DevExpress.XtraGrid.Columns.FixedStyle.Left
        GridView1.Columns("Thông tin bổ sung").Fixed = DevExpress.XtraGrid.Columns.FixedStyle.Left
        GridView1.Columns("ID Phê duyệt").Fixed = DevExpress.XtraGrid.Columns.FixedStyle.Left
        If dt1.Rows.Count > 0 Then
            nguoixuly = dt1.Rows(0).Item("Người xử lý").ToString
            Dim pt As String = dt1.Rows(0).Item("PTCN").ToString
            Select Case pt
                Case "1", "3"
                    GridView1.Columns("Số GCN ISO").Visible = True
                    GridView1.Columns("Ngày cấp ISO").Visible = True
                    GridView1.Columns("Ngày hết hạn ISO").Visible = True
                    GridView1.Columns("Tổ chức cấp ISO").Visible = True

                    GridView1.Columns("Số đăng ký KTCL").Visible = False
                    GridView1.Columns("Ngày xác nhận đăng ký KTCL").Visible = False
                    GridView1.Columns("Số tờ khai hải quan").Visible = False
                    GridView1.Columns("Ngày tờ khai hải quan").Visible = False
                    GridView1.Columns("Số lượng lô hàng").Visible = False
                    GridView1.Columns("Ghi chú thông tin lô hàng").Visible = False
                    GridView1.Columns("Ngày hóa đơn của lô hàng").Visible = False
                    GridView1.Columns("Số hóa đơn của lô hàng").Visible = False
                    BtChungChi.Enabled = True : btTKHQ.Enabled = False
                Case "5"
                    GridView1.Columns("Số GCN ISO").Visible = False
                    GridView1.Columns("Ngày cấp ISO").Visible = False
                    GridView1.Columns("Ngày hết hạn ISO").Visible = False
                    GridView1.Columns("Tổ chức cấp ISO").Visible = False
                    GridView1.Columns("Số đăng ký KTCL").Visible = False
                    GridView1.Columns("Ngày xác nhận đăng ký KTCL").Visible = False
                    GridView1.Columns("Số tờ khai hải quan").Visible = False
                    GridView1.Columns("Ngày tờ khai hải quan").Visible = False
                    GridView1.Columns("Số lượng lô hàng").Visible = False
                    GridView1.Columns("Ghi chú thông tin lô hàng").Visible = False
                    GridView1.Columns("Ngày hóa đơn của lô hàng").Visible = False
                    GridView1.Columns("Số hóa đơn của lô hàng").Visible = False
                    BtChungChi.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
                    BtChungChi.Enabled = False : btTKHQ.Enabled = False
                Case "7"
                    GridView1.Columns("Số GCN ISO").Visible = False
                    GridView1.Columns("Ngày cấp ISO").Visible = False
                    GridView1.Columns("Ngày hết hạn ISO").Visible = False
                    GridView1.Columns("Tổ chức cấp ISO").Visible = False
                    'Thông tin hóa đơn của lô hàng
                    GridView1.Columns("Số đăng ký KTCL").Visible = True
                    GridView1.Columns("Ngày xác nhận đăng ký KTCL").Visible = True
                    GridView1.Columns("Số tờ khai hải quan").Visible = True
                    GridView1.Columns("Ngày tờ khai hải quan").Visible = True
                    GridView1.Columns("Số lượng lô hàng").Visible = True
                    GridView1.Columns("Ghi chú thông tin lô hàng").Visible = True
                    GridView1.Columns("Số hóa đơn của lô hàng").Visible = True
                    GridView1.Columns("Ngày hóa đơn của lô hàng").Visible = True
                    BtChungChi.Enabled = False : btTKHQ.Enabled = True
            End Select
            GridView1.Columns("nhac_nho").Visible = False
            GridView1.Columns("last_edit").Visible = False
            GridView1.Columns("Số lần thu hồi phê duyệt").AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
            GridView1.BeginUpdate()

            GridView1.OptionsView.ColumnAutoWidth = False
            GridView1.OptionsView.BestFitMaxRowCount = 100

            Dim maxWWidth As Integer = 268
            For Each col As DevExpress.XtraGrid.Columns.GridColumn In GridView1.Columns
                col.MaxWidth = maxWWidth
            Next
            GridView1.BestFitColumns() 'Phải đặt sau MaxWWidth
            GridView1.EndUpdate()
        End If


        FormatGrid(GridView2, False, False)
        FormatGrid(GridView3, False, False)
        Try

        Catch ex As Exception
            MsgBox("Lỗi khi truy cập xử lý hồ sơ: " + ex.Message)
            ActiveForm.Close()
        End Try
        UpdateSoGcn()
        Cursor = Cursors.Arrow
    End Sub

    Private Sub btClose_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btClose.ItemClick
        Me.Close()
    End Sub

    Private Sub btPdg_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btPdg.ItemClick
        stt = lblSTT.Text
        kyhieu = lblKyhieu.Text
        id1 = CInt(lblID.Text)
        sohoso = lblSoHS.Text
        Dim frm = New frmPdg
        frm.ShowDialog()
    End Sub

    Public Function GhepChuoi(soStr As String, ngayStr As String, ctyStr As String) As String
        Dim resultLines As New List(Of String)()

        Dim soArr = If(soStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ngayArr = If(ngayStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ctyArr = If(ctyStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)

        Dim n As Integer = Math.Max(Math.Max(soArr.Length, ngayArr.Length), ctyArr.Length)

        Dim dict As New Dictionary(Of String, List(Of Tuple(Of String, String)))()

        For i As Integer = 0 To n - 1
            Dim s As String = If(i < soArr.Length, soArr(i), soArr.LastOrDefault()).Trim()
            Dim nd As String = If(i < ngayArr.Length, ngayArr(i), ngayArr.LastOrDefault()).Trim()
            Dim c As String = If(i < ctyArr.Length, ctyArr(i), ctyArr.LastOrDefault()).Trim()

            If String.IsNullOrEmpty(c) Then Continue For
            If String.IsNullOrEmpty(nd) Then nd = DateTime.Today.ToString("yyyy-MM-dd")

            If Not dict.ContainsKey(c) Then
                dict(c) = New List(Of Tuple(Of String, String))()
            End If

            dict(c).Add(Tuple.Create(s, nd))
        Next

        For Each kvp In dict
            Dim compVN As String = kvp.Key

            kvp.Value.Sort(Function(a, b)
                               Dim da, db As DateTime
                               If DateTime.TryParse(a.Item2, da) AndAlso DateTime.TryParse(b.Item2, db) Then
                                   Return da.CompareTo(db)
                               Else
                                   Return String.Compare(a.Item2, b.Item2)
                               End If
                           End Function)

            Dim groupByDate As New Dictionary(Of String, List(Of String))()

            For Each item In kvp.Value
                Dim s = item.Item1
                Dim nd = item.Item2

                If Not groupByDate.ContainsKey(nd) Then
                    groupByDate(nd) = New List(Of String)()
                End If
                groupByDate(nd).Add(s)
            Next

            Dim soNgayVi As New List(Of String)()

            For Each d In groupByDate
                Dim nd As String = d.Key
                Dim listSo = d.Value

                Dim ngayvn As String = nd

                If IsDate(nd) Then
                    Dim dt As DateTime = Convert.ToDateTime(nd)
                    ngayvn = dt.ToString("dd/MM/yyyy")
                End If

                Dim soGhepVi As String

                If listSo.Count = 1 Then
                    soGhepVi = listSo(0)
                ElseIf listSo.Count = 2 Then
                    soGhepVi = listSo(0) & " và " & listSo(1)
                Else
                    soGhepVi = String.Join(", ", listSo.Take(listSo.Count - 1)) & " và " & listSo.Last()
                End If

                soNgayVi.Add($"{soGhepVi} ngày {ngayvn}")
            Next

            Dim textVi As String = String.Join("; ", soNgayVi) & " của " & compVN

            resultLines.Add("- " & textVi)
        Next

        Dim kq As String
        If resultLines.Count > 1 Then
            kq = "Số:" & vbCrLf &
                 String.Join("; ", resultLines)
        ElseIf resultLines.Count = 1 Then
            kq = "Số: " &
                 resultLines(0).Replace("- ", "")
        Else
            kq = ""
        End If

        Return kq
    End Function

    Private Function CheckDaDuyet() As Boolean
        Dim isOK As Boolean = True
        Dim msg As String = ""

        'Check sản phẩm
        Dim duyet0 As String = MyGetOneValue($"SELECT duyet FROM tbldn1 WHERE don_vi_de_nghi_cnhq_vn='{lblDN1.Text}'").ToString
        If duyet0 <> "Đã duyệt" Then
            msg &= $"- Doanh nghiệp ({lblDN1.Text}) chưa được duyệt!" & vbCrLf
            isOK = False
        End If

        'Check sản phẩm
        Dim duyet1 As String = MyGetOneValue($"SELECT duyet FROM tbltensp WHERE ten_san_pham_vn='{lbltensp.Text}'").ToString
        If duyet1 <> "Đã duyệt" Then
            msg &= $"- Sản phẩm ({lbltensp.Text}) chưa được duyệt!" & vbCrLf
            isOK = False
        End If

        'Check chứng chỉ
        If lblPT.Text = "1" Then
            Dim sogcns As String() = Split(lbliso.Text, "#*")

            For i As Integer = 0 To sogcns.Length - 1
                Dim so As String = sogcns(i).Trim

                If so.Length > 1 Then
                    Dim duyet2 As String = MyGetOneValue($"SELECT duyet FROM tblchungchi WHERE TRIM(so_gcn_iso_pt1)='{so}'").ToString

                    If duyet2 <> "Đã duyệt" Then
                        msg &= $"- Chứng chỉ ({so}) chưa được duyệt!" & vbCrLf
                        isOK = False
                    End If
                End If
            Next
        End If

        'Hiển thị tất cả lỗi 1 lần
        If Not isOK Then
            MsgBox("Các mục chưa được duyệt:" & vbCrLf & msg, vbInformation)
        End If

        Return isOK
    End Function

    Private Sub btChuyenPheDuyetNB_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btChuyenPheDuyetNB.ItemClick
        If UnSave = True Then Luu()
        Dim solanthuhoi As Integer = CInt(GridView1.GetRowCellValue(GridView1.FocusedRowHandle, "Số lần thu hồi phê duyệt"))
        hinhthucCombo = GridView1.GetRowCellValue(GridView1.FocusedRowHandle, "Hình thức Combo").ToString
        If solanthuhoi = 0 Then
            If lblGCN.Text.Substring(0, 1) <> "T" Then
                MsgBox($"Sản phẩm này đã cấp Giấy chứng nhận, nếu là số tạm thì sửa A thành T", vbInformation)
                Exit Sub
            End If
        End If
        If CheckDaDuyet() = False Then Exit Sub
        If nguoithamdinh <> lblLastEdit.Text Then
            MsgBox("Chưa có ý kiến của người thẩm định sau khi bạn sửa, chuyển cho người thẩm định trước!", vbInformation)
            Exit Sub
        End If
        CapGcn = False
        sohoso = lblSoHS.Text
        phuongthuc = lblPT.Text
        idpheduyet = lblIdPheDuyet.Text
        Dim frm = New frmChuyenPDNB
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = True
    End Sub

    Private Sub btExport55Field_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btExport55Field.ItemClick

        Dim sql As String = $"SELECT so_ho_so AS 'Số hồ sơ',ngay_tiep_nhan AS 'Ngày tiếp nhận',nguoi_tiep_nhan AS 'Người tiếp nhận'
        ,don_vi_de_nghi_cnhq_vn AS 'Đơn vị đề nghị CNHQ (Tiếng Việt)',don_vi_de_nghi_cnhq_en AS 'Đơn vị đề nghị CNHQ (Tiếng Anh)'
        ,ma_so_dn AS 'Mã số DN',dia_chi_dang_ky_kinh_doanh AS 'Địa chỉ đăng ký kinh doanh - VN',dia_chi_en 'Địa chỉ đăng ký kinh doanh - EN'
        ,email_nhan_hoa_don AS 'Email nhận hóa đơn',ten_don_vi_bao_phi AS 'Tên đơn vị báo phí',ma_so_dn_bao_phi AS 'Mã số DN báo phí'
        ,dia_chi_dkkd_don_vi_bao_phi AS 'Địa chỉ ĐKKD đơn vị báo phí',nguoi_lien_he AS 'Người liên hệ
        ',so_dien_thoai AS 'Số điện thoại
        ',nguoi_xu_ly AS 'Người xử lý
        ',nguoi_tham_dinh AS 'Người thẩm định
        ',ten_san_pham_vn AS 'Tên sản phẩm (Tiếng Việt)
        ',ten_san_pham_en AS 'Tên sản phẩm (Tiếng Anh)
        ',ky_hieu AS 'Ký hiệu', nhanhieu 'Nhãn hiệu',thong_tin_bo_sung AS 'Thông tin bổ sung
        ',ma_hs AS 'Mã HS
        ',hang_san_xuat_vn AS 'Hãng sản xuất (Tiếng Việt)
        ',hang_san_xuat_en AS 'Hãng sản xuất (Tiếng Anh)
        ',nha_may_san_xuat AS 'Nhà máy sản xuất ',dia_chi_noi_san_xuat AS 'Địa chỉ nơi sản xuất'
        ,phuong_thuc_chung_nhan AS 'Phương thức chứng nhận ', so_gcn_iso_pt1 AS 'Số GCN ISO (PT1)',ngay_cap_iso_pt1 AS 'Ngày cấp ISO (PT1)
        ',ngay_het_han_iso_pt1 AS 'Ngày hết hạn ISO (PT1)
        ',to_chuc_cap_iso_pt1 AS 'Tổ chức cấp ISO (PT1)',so_dang_ky_ktcl_pt7 AS 'Số Đăng ký KTCL (PT7)
        ',ngay_xac_nhan_dang_ky_ktcl_pt7 AS 'Ngày xác nhận đăng ký KTCL (PT7)
        ',so_to_khai_hai_quan_pt7 AS 'Số tờ khai hải quan (PT7) ',ngay_to_khai_hai_quan_pt7 AS 'Ngày tờ khai hải quan (PT7)
        ',so_hoa_don_pt7 AS 'Số hóa đơn',ngay_hoa_don_pt7 AS 'Ngày hóa đơn
        ',so_luong_sp_cua_lo_hang_pt7 AS 'Số lượng SP của lô hàng (PT7)
        ',ghi_chu_thong_tin_lo_hang_pt7 AS 'Ghi chú thông tin lô hàng (PT7)
         ',loaihinh_cnhq AS 'Mã S
         ',ma_nhom_san_pham_ppp AS 'Mã nhóm sản phẩm (PPP)
         ',ma_nguon_goc_tl AS 'Mã nguồn gốc (TL)
        ',nguon_goc_nhap_khau_sxtn AS 'Nguồn gốc (Nhập khẩu/SXTN)
        ',nguon_goc_sp_mau AS 'Nguồn gốc SP mẫu
        ',so_ket_qua_do_kiem AS 'Số kết quả đo kiểm
        ',ngay_cap_ket_qua_do AS 'Ngày cấp kết quả đo
        ',ten_don_vi_do_kiem_vn AS 'Tên đơn vị đo kiểm (Tiếng Việt)
        ',ten_don_vi_do_kiem_en AS 'Tên đơn vị đo kiểm (Tiếng Anh)
        ',serial_mau_san_pham_do_kiem AS 'Serial mẫu sản phẩm đo kiểm
        ',so_gcn AS 'Số GCN
        ',so_thong_bao_nop_tien AS 'Số Thông báo nộp tiền
        ',ngay_cap_gcn AS 'Ngày cấp GCN',ngay_het_han_gcn AS 'Ngày hết hạn GCN',quy_chuan_ky_thuat AS 'Quy chuẩn kỹ thuật',ghi_chu_qcvn AS 'Ghi chú QCVN',so_serial_phoi_gcn AS 'Số Serial phôi GCN',ngay_an_thong_tin AS 'Ngày ẩn thông tin',ghi_chu_ve_hieu_luc_gcn AS 'Ghi chú về hiệu lực GCN ',gcnthaythe AS 'Số GCN bị thay thế',loai_chung_chi AS 'Loại chứng chỉ'
         FROM tblcnhq WHERE so_ho_so='{sohoso}'"

        FolderBrowserDialog.SelectedPath = GetFromReg("gcnfolder")
        If FolderBrowserDialog.ShowDialog = DialogResult.OK Then
            GCNFolder = FolderBrowserDialog.SelectedPath
            SaveToReg("gcnfolder", FolderBrowserDialog.SelectedPath)

            MyDatatableToExcelMultiSheet($"{GCNFolder}\Dữ liệu 55 trường HS-{sohoso.Replace("/", "-")}.xlsx", {sql}, {$"Dữ liệu 55 trường"})
        End If
        OpenFolder(GCNFolder)
    End Sub

    Private Sub btChuyenThamDinh_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btChuyenThamDinh.ItemClick
        If UnSave = True Then Luu()
        Dim loi As String = "Chưa chuyển được, có lỗi:"
        hinhthucCombo = GridView1.GetRowCellValue(GridView1.FocusedRowHandle, "Hình thức Combo").ToString

        Dim bOk As Boolean = True
        For i As Integer = 0 To GridView1.RowCount - 1
            Dim stt As String = Convert.ToString(GridView1.GetRowCellValue(i, "STT"))
            Dim ma_ppp As String = Convert.ToString(GridView1.GetRowCellValue(i, "Mã PPP"))
            Dim ky_hieu As String = Convert.ToString(GridView1.GetRowCellValue(i, "Ký hiệu"))
            If ky_hieu.Trim.Length > 0 Then
                If ma_ppp.Length <> 3 Then
                    bOk = False
                    loi += vbCrLf + ($"{stt}. Mã PPP ({ma_ppp}) phải có 3 ký tự.")
                End If
                Dim ma_tl As String = Convert.ToString(GridView1.GetRowCellValue(i, "Mã TL"))
                If ma_tl.Length <> 2 Then
                    bOk = False
                    loi += vbCrLf + ($"{stt}. Mã TL ({ma_tl}) phải có 2 ký tự.")
                End If
                Dim ma_hs As String = Convert.ToString(GridView1.GetRowCellValue(i, "Mã HS"))
                Dim mahss As String() = Split(ma_hs, ".")
                If IsNumeric(ma_hs) = False OrElse mahss.Length <> 3 OrElse mahss(0).Length <> 4 OrElse mahss(1).Length <> 2 OrElse mahss(2).Length <> 2 Then
                    bOk = False
                    loi += vbCrLf + ($"{stt}. Lêu lêu, mã HS ({ma_hs}) chưa đúng định dạng nnnn.nn.nn")
                End If
            End If
        Next

        If bOk = False Then
            Dim solannhacnho As Integer = CInt(GridView1.GetRowCellValue(GridView1.FocusedRowHandle, "nhac_nho")) + 1
            GridView1.SetRowCellValue(GridView1.FocusedRowHandle, "nhac_nho", solannhacnho)
            Luu()

            Select Case solannhacnho
                Case 1
                    loi = $"Chuyển đi làm gì khi mà chắc chắc bị trả về?{vbCrLf}{loi}"
                Case 2
                    loi = $"Vui tính quá, đã bảo có lỗi mà, chuyển đi làm gì?{vbCrLf}{loi}"
                Case Else
                    loi = $"Ôi mệt quá, bạn nhây quá!{vbCrLf}{loi}"
            End Select
            MsgBox(loi, vbExclamation)
            Exit Sub
        End If

        If CheckDaDuyet() = False Then Exit Sub
        sohoso = lblSoHS.Text
        phuongthuc = lblPT.Text
        hanh_dong_chuyen = "Chuyển thẩm định"
        Dim frm = New frmChuyenTDNB
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub btChuyenXuLy_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btChuyenXuLy.ItemClick
        sohoso = lblSoHS.Text
        phuongthuc = lblPT.Text
        hanh_dong_chuyen = "Đã thẩm định"
        Dim frm = New frmChuyen
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = True
    End Sub

    Private Sub btChoNopPhi_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btChoNopPhi.ItemClick
        id1 = CInt(lblID.Text)
        Dim emailhoadon As String = MyGetOneValue($"SELECT email_nhan_hoa_don FROM tblcnhq WHERE id={id1}").ToString
        If MsgBox($"Xác nhận đã xử lý xong và chờ khách hàng nộp phí cho TBP số: ({lblSoTbp.Text})?", vbYesNo) = vbYes Then
            MyUpdateData($"UPDATE tblcnhq SET trang_thai = 'Chờ nộp phí' WHERE so_thong_bao_nop_tien='{lblSoTbp.Text}'")
            TimerLoad.Enabled = True
        End If
    End Sub

    Private Sub GoToCol(ByVal TenCot As String)
        Dim col = GridView1.Columns(TenCot)
        GridView1.FocusedColumn = col
        Dim vi = CType(GridView1.GetViewInfo(), DevExpress.XtraGrid.Views.Grid.ViewInfo.GridViewInfo)
        If vi IsNot Nothing Then
            Dim colInfo = vi.ColumnsInfo(col)
            If colInfo IsNot Nothing Then
                Dim center As Integer = CInt(vi.Bounds.Width / 3)
                Dim offset As Integer = colInfo.Bounds.Left - center

                GridView1.LeftCoord += offset
            End If
        End If
    End Sub
    Private Sub BtChungChi_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtChungChi.ItemClick
        Luu()
        GoToCol("Số GCN ISO")
        sohoso = lblSoHS.Text
        sogcn = lblID.Text
        kyhieu = lblKyhieu.Text
        phuongthuc = lblPT.Text
        nguongoc = lblNguonGoc.Text
        Dim frm = New frmAddChungChi
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub btKqdk_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btKqdk.ItemClick
        Luu()
        GoToCol("Số KQĐK")
        sohoso = lblSoHS.Text
        sogcn = lblID.Text
        kyhieu = lblKyhieu.Text
        Dim frm = New frmAddKqdk
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub BtTenSp_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtTenSp.ItemClick
        Luu()
        GoToCol("Tên sản phẩm - Tiếng Việt")
        sohoso = lblSoHS.Text
        sogcn = lblID.Text
        kyhieu = lblKyhieu.Text
        ngay_tiep_nhan = CDate(GridView1.GetFocusedRowCellValue("Ngày tiếp nhận"))
        Dim frm = New frmAddTenSanPham
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        NeedUpdateGcn = True
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub BtHangSanXuat_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtHangSanXuat.ItemClick
        Luu()
        GoToCol("Hãng sản xuất - Tiếng Việt")
        UpdateHsx = True
        sohoso = lblSoHS.Text
        sogcn = lblID.Text
        kyhieu = lblKyhieu.Text
        Dim frm = New frmHangSanXuat
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub BtDoanhNghiep_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtDoanhNghiep.ItemClick
        Luu()
        GoToCol("Đơn vị đề nghị CNHQ - Tiếng Việt")
        sohoso = lblSoHS.Text
        sogcn = lblID.Text
        kyhieu = lblKyhieu.Text
        Dim frm = New frmAddDoanhNghiep
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub lblIdPheDuyet_TextChanged(sender As Object, e As EventArgs) Handles lblIdPheDuyet.TextChanged
        If lblIdPheDuyet.Text.Length > 0 And lblIdPheDuyet.Text <> "idpheduyet" Then
            idpheduyet = lblIdPheDuyet.Text
        Else
            idpheduyet = ""
        End If
    End Sub

    Private Sub btDn_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btDn.ItemClick
        If lblID.Text = "0" Then
            Exit Sub
        End If
        stt = lblSTT.Text
        kyhieu = lblKyhieu.Text
        id1 = CInt(lblID.Text)
        sohoso = lblSoHS.Text
        NeedReload = False
        Dim frm = New frmYKien2
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerYKien.Enabled = NeedReload
    End Sub

    Private Sub BtTL_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtTL.ItemClick
        MyUpdateData($"UPDATE tblcnhq SET nha_may_san_xuat=null WHERE hang_san_xuat_vn=nha_may_san_xuat AND so_ho_so='{sohoso}'")
        Dim SqlUpdateTL As String = $"UPDATE tblcnhq SET last_edit='{hoten}',ma_nguon_goc_tl= (SELECT 
            CASE 
             WHEN phuong_thuc_chung_nhan = '3' THEN 
             CASE 
             WHEN nguon_goc_nhap_khau_sxtn = 'Nhập khẩu' THEN 
             CASE 
             WHEN don_vi_de_nghi_cnhq_vn = hang_san_xuat_vn THEN
             CASE WHEN nha_may_san_xuat IS NULL THEN 'A1' ELSE 'A2' END
             ELSE
             CASE WHEN nha_may_san_xuat IS NULL THEN 'A3' ELSE 'A4' END
             END
             ELSE
             CASE WHEN nha_may_san_xuat IS NULL THEN 'A5' ELSE 'A6' END
             END

             WHEN phuong_thuc_chung_nhan = '5' THEN
             CASE 
             WHEN nguon_goc_nhap_khau_sxtn = 'Nhập khẩu' THEN 
             CASE WHEN nha_may_san_xuat IS NULL THEN 'E1' ELSE 'E2' END
             ELSE
             CASE WHEN nha_may_san_xuat IS NULL THEN 'E5' ELSE 'E4' END
             END

             WHEN phuong_thuc_chung_nhan = '7' THEN
             CASE WHEN nha_may_san_xuat IS NULL THEN 'H1' ELSE 'H2' END

            END) WHERE so_ho_so='{sohoso}'"
        sohoso = lblSoHS.Text
        sogcn = lblID.Text
        kyhieu = lblKyhieu.Text
        MyUpdateData($"{SqlUpdateTL}")
        NeedUpdateGcn = True
        TimerLoad.Enabled = True
    End Sub

    Private Sub btTKHQ_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btTKHQ.ItemClick
        GoToCol("Số đăng ký KTCL")
        sohoso = lblSoHS.Text
        sogcn = lblID.Text
        kyhieu = lblKyhieu.Text
        NeedReload = False
        Dim frm = New frmAddTkhq
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub lblID_Click(sender As Object, e As EventArgs) Handles lblID.Click

    End Sub

    Private Sub lblID_TextChanged(sender As Object, e As EventArgs) Handles lblID.TextChanged
        If lblID.Text <> "" Then
            TimerYKien.Enabled = True
        End If
    End Sub

    Private Sub TimerYKien_Tick(sender As Object, e As EventArgs) Handles TimerYKien.Tick
        TimerYKien.Enabled = False
        Dim dt2 As DataTable = MyLoadDataTable($"SELECT nguoi_y_kien 'Người ý kiến', y_kien 'Nội dung ý kiến', ghi_chu 'Ghi chú', DATE_FORMAT(created, '%d/%m/%Y %H:%i:%s') 'Thời gian ý kiến' FROM tblykienxl WHERE so_ho_so='{sohoso}' AND idtn={lblID.Text} AND trang_thai_xl = 0 ORDER BY id")
        Dim dt3 As DataTable = MyLoadDataTable($"SELECT nguoi_y_kien 'Người ý kiến', y_kien 'Nội dung ý kiến', ghi_chu 'Email nhận ý kiến', DATE_FORMAT(created, '%d/%m/%Y %H:%i:%s') 'Thời gian ý kiến' FROM tblykienxl WHERE so_ho_so='{sohoso}' AND idtn={lblID.Text} AND trang_thai_xl = 1 ORDER BY id")
        GridControl2.DataSource = dt2
        GridControl3.DataSource = dt3
        AddRepoMemo(GridControl2, GridView2, "Nội dung ý kiến")
        AddRepoMemo(GridControl3, GridView3, "Nội dung ý kiến")
        GridView2.BestFitColumns()
        GridView3.BestFitColumns()
    End Sub

    Private Sub BtTTBS_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtTTBS.ItemClick
        GoToCol("Thông tin bổ sung")
        sohoso = lblSoHS.Text
        sogcn = lblID.Text
        kyhieu = lblKyhieu.Text
        NeedReload = False
        Dim cellValue As Object = GridView1.GetRowCellValue(GridView1.FocusedRowHandle, GridView1.FocusedColumn)
        If cellValue Is DBNull.Value OrElse cellValue Is Nothing OrElse cellValue.ToString.Trim = "" Then
            ThongTinBoSung = ""
        Else
            ThongTinBoSung = GridView1.GetRowCellValue(GridView1.FocusedRowHandle, GridView1.FocusedColumn).ToString
        End If
        Dim frm = New frmTTBS
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub BtThuHoi_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtThuHoiGuiPDNB.ItemClick
        MyUpdateData($"Update tblcnhq Set trang_thai='Đang xử lý' WHERE idpheduyet='{lblIdPheDuyet.Text}'")
        TimerLoad.Enabled = True
        NeedReload = True
    End Sub

    Private Sub BtCopy_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtCopy.ItemClick
        NeedReload = False
        id1 = CInt(lblID.Text)
        kyhieu = lblKyhieu.Text
        Dim frm = New frmCopySp With {
            .StartPosition = FormStartPosition.CenterParent
        }
        frm.ShowDialog(Me)
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub btDel_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btDel.ItemClick
        NeedReload = False
        id1 = CInt(lblID.Text)
        kyhieu = lblKyhieu.Text
        sohoso = lblSoHS.Text
        Dim sosp As Integer = CInt(MyGetOneValue($"SELECT Count(*) so_ho_so FROM tblcnhq WHERE so_ho_so='{sohoso}'",, True))
        If sosp = 1 Then
            MsgBox("Bạn không thể xóa sản phẩm cuối cùng", vbExclamation)
            Exit Sub
        End If
        If MsgBox($"Xác nhận xóa sản phẩm có ký hiệu ({kyhieu})?", vbYesNo) = vbYes Then
            TimerLoad.Enabled = MyUpdateData($"DELETE FROM tblcnhq WHERE id={id1}")
            savelog($"Xóa SP có ký hiệu ({kyhieu}), hồ sơ {sohoso}", "Bảng CNHQ")
        End If
    End Sub

    Private Sub btSync_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btSync.ItemClick
        opfile.Filter = "Excel file (*.xlsx)|*.xlsx"
        If opfile.ShowDialog = DialogResult.OK Then
            Dim workbook = New ExcelFile
            Dim CheckCot As String() = {"don_vi_de_nghi_cnhq_vn", "ten_don_vi_bao_phi", "ten_san_pham_vn", "ten_san_pham_en", "hang_san_xuat_vn",
                "nha_may_san_xuat", "so_gcn_iso_pt1", "ten_don_vi_do_kiem_vn"}
            Dim wb = ExcelFile.Load(opfile.FileName)
            Dim ws = wb.Worksheets(0)

            Dim checkdvcnhq As String = ValidateData(ws, "tbldn1", "don_vi_de_nghi_cnhq_vn")
            Dim checkdvbp As String = ValidateData(ws, "tbldn2", "ten_don_vi_bao_phi")
            Dim checkspvn As String = ValidateData(ws, "tbltensp", "ten_san_pham_vn")
            Dim checkspen As String = ValidateData(ws, "tbltensp", "ten_san_pham_en")
            Dim checkhsx As String = ValidateData(ws, "tblhsx", "hang_san_xuat_vn")
            Dim checknmsx As String = ValidateData(ws, "tblchungchi", "nha_may_san_xuat")
            Dim checkcc As String = ValidateData(ws, "tblchungchi", "so_gcn_iso_pt1")
            Dim checkdvdk As String = ValidateData(ws, "tbldvdk", "ten_don_vi_do_kiem_vn")
            Dim listloi As String() = {checkdvcnhq, checkdvbp, checkspvn, checkspen, checkhsx, checknmsx, checkcc, checkdvdk}
            Dim khongtrung As String = String.Join(vbCrLf, listloi.Where(Function(x) Not String.IsNullOrWhiteSpace(x)))
            If khongtrung <> "" Then
                Dim frm = New frmThongBao(khongtrung)
                frm.ShowDialog()
                Exit Sub
            End If
            Dim CacCot As String = "so_ho_so,ngay_tiep_nhan,nguoi_tiep_nhan,trang_thai,ma_i"

            Dim sql As String = "UPDATE tblcnhq SET "

            Dim giatris As String = ""
            For hang As Integer = 1 To ws.Rows.Count - 1
                Dim values As String = $""
                For cot As Integer = 0 To ws.CalculateMaxUsedColumns - 1
                    Dim cotI As String = $"{ws.Cells(0, cot).Value}".Trim
                    CacCot += "," + cotI
                    Dim giatri As String = $"{ws.Cells(hang, cot).Value}".Trim
                    If IsDate(giatri) = True Then
                        Dim dgiatri As Date = Convert.ToDateTime(giatri)
                        giatri = $"{dgiatri:yyyy-MM-dd}"
                    End If
                    If giatri = "" Then
                        values += $",NULL"
                    Else
                        values += $",'{giatri.Replace("'", "''")}'"
                    End If
                Next
                If giatris = "" Then
                    giatris = "(" + values + ")"
                Else
                    giatris += ",(" + values + ")"
                End If
            Next
            MyUpdateData(sql)

            TimerLoad.Enabled = True
        End If
    End Sub

    Private Sub BtThuHoiTDTT_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtThuHoiTDTT.ItemClick
        MyUpdateData($"Update tblcnhq Set trang_thai='Chờ phê duyệt nội bộ' WHERE idpheduyet='{lblIdPheDuyet.Text}'")
        TimerLoad.Enabled = True
        NeedReload = True
    End Sub

    Private Sub GridView1_RowUpdated(sender As Object, e As RowObjectEventArgs) Handles GridView1.RowUpdated

    End Sub

    Private Sub RibbonControl1_Click(sender As Object, e As EventArgs) Handles RibbonControl1.Click

    End Sub

    Private Sub BtCapGcn_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtCapGcn.ItemClick
        Dim solanthuhoi As Integer = CInt(GridView1.GetRowCellValue(GridView1.FocusedRowHandle, "Số lần thu hồi phê duyệt"))
        If solanthuhoi = 0 Then
            If lblGCN.Text.Substring(0, 1) <> "T" Then
                MsgBox("Sản phẩm này đã cấp Giấy chứng nhận!", vbInformation)
                Exit Sub
            End If
        End If
        CapGcn = True
        sohoso = lblSoHS.Text
        phuongthuc = lblPT.Text
        idpheduyet = lblIdPheDuyet.Text
        Dim frm = New frmPheDuyet
        frm.StartPosition = FormStartPosition.CenterParent
        frm.ShowDialog(Me)
        TimerLoad.Enabled = True
    End Sub

    Private Sub btPheDuyet_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btChuyenTDTT.ItemClick
        hinhthucCombo = GridView1.GetRowCellValue(GridView1.FocusedRowHandle, "Hình thức Combo").ToString
        Dim frm = New frmChuyenTDTT
        frm.ShowDialog()
        TimerLoad.Enabled = NeedReload
    End Sub

    Private Sub lblTrangThaiHs_Click(sender As Object, e As EventArgs) Handles lblTrangThaiHs.Click

    End Sub

    Private Sub lblIdPheDuyet_Click(sender As Object, e As EventArgs) Handles lblIdPheDuyet.Click

    End Sub

    Private Sub lblTrangThaiHs_TextChanged(sender As Object, e As EventArgs) Handles lblTrangThaiHs.TextChanged
        If lblTrangThaiHs.Text <> "" And lblTrangThaiHs.Text <> "Trạng thái hồ sơ" Then
            trang_thai_hs = lblTrangThaiHs.Text
        End If
    End Sub

    Private Sub GridView1_ValidatingEditor(sender As Object, e As BaseContainerValidateEditorEventArgs) Handles GridView1.ValidatingEditor
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = CType(sender, DevExpress.XtraGrid.Views.Grid.GridView)

        If view.FocusedColumn.FieldName = "Ngày hóa đơn của lô hàng" Then
            Dim giaTriNhap As String = If(e.Value, String.Empty).ToString()
            Dim errorMsg As String = ""

            If Not KiemTraChuoiNgayMySQL(giaTriNhap, errorMsg) Then
                e.Valid = False
                e.ErrorText = errorMsg
            End If
            If errorMsg <> "" Then
                ' MsgBox(errorMsg)
            End If
        End If
    End Sub

    Private Sub gridView1_InvalidValueException(sender As Object, e As DevExpress.XtraEditors.Controls.InvalidValueExceptionEventArgs) Handles GridView1.InvalidValueException
        ' Hiển thị hộp thoại lỗi cảnh báo trực tiếp
        e.ExceptionMode = DevExpress.XtraEditors.Controls.ExceptionMode.DisplayError
    End Sub

End Class