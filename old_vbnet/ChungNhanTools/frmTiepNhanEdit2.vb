Imports DevExpress.Data
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Views.Base
Imports DevExpress.XtraGrid.Views.Grid
Imports GemBox.Document
Imports GemBox.Document.Tables
Imports MySqlConnector
Imports System.Drawing

Public Class frmTiepNhanEdit2

    Private Sub frmTiepNhanEdit_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        TableLayoutPanel1.Dock = DockStyle.Fill
        FormatBarItem(barID)
        FormatBarItem(barSoHoSo)
        FormatBarItem(barGcn)
        FormatBarItem(barPT)
        btSave.Enabled = False
        If nguoixuly = hoten Then
            btChuyenPheDuyet.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            btChuyenThamDinh.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            btChuyenXuLy.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
        ElseIf nguoithamdinh = hoten Then
            btChuyenPheDuyet.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
            btChuyenXuLy.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            btChuyenThamDinh.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
        Else
            btChuyenPheDuyet.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
            btChuyenXuLy.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
            btChuyenThamDinh.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
        End If
        If quyengv = True Then
            btPheDuyet.Visibility = DevExpress.XtraBars.BarItemVisibility.Always
            btChuyenXuLy.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
        Else
            btPheDuyet.Visibility = DevExpress.XtraBars.BarItemVisibility.Never
        End If
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub
    Private Sub GridView1_CustomRowCellEditForEditing(sender As Object, e As CustomRowCellEditEventArgs) Handles GridView1.CustomRowCellEditForEditing
        ' Kiểm tra cột
        If e.Column.FieldName = "PTCN" Then
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo({"1", "3", "5", "7"})
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "QCVN" Then
            Dim view As GridView = CType(sender, GridView)
            'Dim tensp As String = Convert.ToString(view.GetRowCellValue(e.RowHandle, "Tên sản phẩm - Tiếng Việt"))
            'tensp = $"'{tensp.Replace(", ", ",").Replace(",", "','")}'"
            Dim sql As String = $"SELECT qcvn FROM tblqcvn ORDER BY CAST(SUBSTRING_INDEX(SUBSTRING(qcvn, 6), ':', 1) AS UNSIGNED)"
            Dim repoCombo As RepositoryItemCheckedComboBoxEdit = AddRepoComboChecked(sql, "QCVN", ","c)
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Ghi chú QCVN" Then
            Dim view As GridView = CType(sender, GridView)
            Dim qcvn As String = Convert.ToString(view.GetRowCellValue(e.RowHandle, "QCVN"))
            qcvn = $"'{qcvn.Replace(", ", ",").Replace(",", "','")}'"
            Dim sql As String = $"SELECT TRIM(ghichu) ghichu FROM tblqcvn WHERE qcvn IN ({qcvn}) AND ghichu is not null ORDER BY CAST(SUBSTRING_INDEX(SUBSTRING(qcvn, 6), ':', 1) AS UNSIGNED)"
            Dim repoCombo As RepositoryItemCheckedComboBoxEdit = AddRepoComboChecked(sql, "ghichu", Chr(10))
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Tên ĐVĐK - Tiếng Việt" Then
            Dim sql As String = $"SELECT DISTINCT ten_don_vi_do_kiem_vn FROM tbldvdk ORDER BY ten_don_vi_do_kiem_vn"
            Dim repoCombo As RepositoryItemCheckedComboBoxEdit = AddRepoComboChecked(sql, "ten_don_vi_do_kiem_vn", "#"c)
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Tên ĐVĐK - Tiếng Anh" Then
            Dim view As GridView = CType(sender, GridView)
            Dim dvdk As String = Convert.ToString(view.GetRowCellValue(e.RowHandle, "Tên ĐVĐK - Tiếng Việt"))
            dvdk = $"'{dvdk.Replace("# ", "#").Replace("#", "','")}'"
            Dim sql As String = $"SELECT ten_don_vi_do_kiem_en FROM tbldvdk WHERE ten_don_vi_do_kiem_vn IN ({dvdk}) AND ten_don_vi_do_kiem_en is not null ORDER BY ten_don_vi_do_kiem_vn"
            Dim repoCombo As RepositoryItemCheckedComboBoxEdit = AddRepoComboChecked(sql, "ten_don_vi_do_kiem_en", "#"c)
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Loại chứng chỉ" Then
            Dim sql As String = $"SELECT loai_chung_chi FROM tblloaicc ORDER BY id"
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo(sql, "loai_chung_chi")
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Số Serial phôi GCN" Then
            e.Column.OptionsColumn.AllowEdit = True
            Dim sql As String = $"SELECT so_serial_phoi_gcn FROM tblserialgcn WHERE da_su_dung = 0 ORDER BY so_serial_phoi_gcn"
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo(sql, "so_serial_phoi_gcn")
            e.RepositoryItem = repoCombo
        End If
    End Sub

    Private Sub GridView_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles GridView1.RowCellStyle, GridView2.RowCellStyle, GridView3.RowCellStyle, GridView4.RowCellStyle
        If e.RowHandle < 0 Then Exit Sub
        Dim view As GridView = CType(sender, GridView)
        Dim cellValue As Object = view.GetRowCellValue(e.RowHandle, e.Column)
        If cellValue Is DBNull.Value OrElse cellValue Is Nothing OrElse cellValue.ToString.Trim = "" Then
            e.Appearance.BackColor = System.Drawing.Color.LightGray
        End If
    End Sub

    Private Sub GridView4_RowCellClick(sender As Object, e As RowCellClickEventArgs) Handles GridView4.RowCellClick

    End Sub

    Private Sub btYKien_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btYKien.ItemClick
        If barID.Caption = "0" Then
            Exit Sub
        End If
        id1 = CInt(barID.Caption)
        sohoso = barSoHoSo.Caption
        Dim frm = New frmYKien1
        frm.ShowDialog()
    End Sub

    Private Sub btXuatGcn_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btXuatGcn.ItemClick
        sogcn = barGcn.Caption
        Dim frm = New frmExportGcn
        frm.ShowDialog()
    End Sub

    Private Sub btXuatTbp_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btXuatTbp.ItemClick
        If IsDate(lblNgayTbp.Text) Then
            stringngaycapgcn = $"{Convert.ToDateTime(lblNgayTbp.Text):dd/MM/yyyy}"
        Else
            stringngaycapgcn = $"{Now:dd/MM/yyyy}"
        End If
        GcnThayThe = lblGCNThayThe.Text
        Dim frm = New frmTbp
        frm.ShowDialog()
    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Cursor = Cursors.WaitCursor
        Dim trangthai As String = IIf(nguoixuly = hoten, TrangthaiNXL, TrangthaiNTD).ToString

        Select Case hoten
            Case nguoixuly
            Case nguoithamdinh

            Case Else
                trangthai = "id IS NOT NULL"
        End Select

        MyUpdateData("UPDATE tblcnhq a LEFT JOIN tblcanbo b ON a.nguoi_tiep_nhan=b.hoten SET a.ma_i=b.ma_i WHERE a.ma_i IS NULL AND a.nguoi_tiep_nhan IS NOT NULL")
        Dim sql1 As String = $"SELECT id,
            so_ho_so 'Số hồ sơ',
            ngay_tiep_nhan 'Ngày tiếp nhận',
            nguoi_tiep_nhan 'Người tiếp nhận',
            nguoi_xu_ly 'Người xử lý',
            nguoi_tham_dinh 'Người thẩm định',            
            ten_san_pham_vn 'Tên sản phẩm - Tiếng Việt',
            ten_san_pham_en 'Tên sản phẩm - Tiếng Anh',
            phuong_thuc_chung_nhan 'PTCN',
            ky_hieu 'Ký hiệu',
            thong_tin_bo_sung 'Thông tin bổ sung',
            quy_chuan_ky_thuat 'QCVN',
            ghi_chu_qcvn 'Ghi chú QCVN',
            ma_hs 'Mã hồ sơ',
            hang_san_xuat_vn 'Hãng sản xuất - Tiếng Việt',
            hang_san_xuat_en 'Hãng sản xuất - Tiếng Anh',
            ngay_cap_gcn 'Ngày cấp GCN',
            ngay_het_han_gcn 'Ngày hết hạn GCN',
            so_gcn 'Số GCN',
            trang_thai 'Trạng thái hồ sơ'
            FROM tblcnhq WHERE so_ho_so='{sohoso}' AND {trangthai} ORDER BY id"
        Dim sql2 As String = $"SELECT id,
            so_ho_so 'Số hồ sơ',            
            nha_may_san_xuat 'Nhà máy sản xuất',
            dia_chi_noi_san_xuat 'Địa chỉ nơi sản xuất',            
            so_gcn_iso_pt1 'Số GCN ISO',
            ngay_cap_iso_pt1 'Ngày cấp ISO',
            ngay_het_han_iso_pt1 'Ngày hết hạn ISO',
            to_chuc_cap_iso_pt1 'Tổ chức cấp ISO',
            so_dang_ky_ktcl_pt7 'Số đăng ký KTCL',
            ngay_xac_nhan_dang_ky_ktcl_pt7 'Ngày xác nhận đăng ký KTCL',
            so_to_khai_hai_quan_pt7 'Số tờ khai hải quan',
            ngay_to_khai_hai_quan_pt7 'Ngày tờ khai hải quan',
            so_luong_sp_cua_lo_hang_pt7 'Số lượng lô hàng',
            ghi_chu_thong_tin_lo_hang_pt7 'Ghi chú thông tin lô hàng',
            ngaydg 'Ngày đánh giá',
            ngay_hoan_thanh_dg 'Ngày hoàn thành đánh giá'
            FROM tblcnhq WHERE so_ho_so='{sohoso}' AND {trangthai} ORDER BY id"
        Dim sql3 As String = $"SELECT id,
            so_ho_so 'Số hồ sơ',
            nguon_goc_nhap_khau_sxtn 'Nguồn gốc',
            nguon_goc_sp_mau 'Nguồn gốc SP mẫu',
            so_ket_qua_do_kiem 'Số KQĐK',
            ngay_cap_ket_qua_do 'Ngày KQĐK',
            ten_don_vi_do_kiem_vn 'Tên ĐVĐK - Tiếng Việt',
            ten_don_vi_do_kiem_en 'Tên ĐVĐK - Tiếng Anh',
            serial_mau_san_pham_do_kiem 'Serial mẫu SP',        
            so_thong_bao_nop_tien 'Số thông báo nộp tiền',
            ma_i 'Mã I',
            ma_nhom_san_pham_ppp 'Mã PPP',
            ma_nguon_goc_tl 'Mã TL',        
            ngay_tbp 'Ngày TBP',
            so_serial_phoi_gcn 'Số Serial phôi GCN',
            ngay_an_thong_tin 'Ngày ẩn thông tin',
            ghi_chu_ve_hieu_luc_gcn 'Ghi chú về hiệu lực GCN',
            gcnthaythe 'GCN thay thế'
            FROM tblcnhq WHERE so_ho_so='{sohoso}' AND {trangthai} ORDER BY id"
        Dim sql4 As String = $"SELECT id,
            so_ho_so 'Số hồ sơ',
            loai_chung_chi 'Loại chứng chỉ',
            don_vi_de_nghi_cnhq_vn 'Đơn vị đề nghị CNHQ - Tiếng Việt',
            don_vi_de_nghi_cnhq_en 'Đơn vị đề nghị CNHQ - Tiếng Anh',
            ma_so_dn 'Mã số đơn vị',
            dia_chi_dang_ky_kinh_doanh 'Địa chỉ đăng ký kinh doanh',
            dia_chi_danh_gia 'Địa chỉ đánh giá, lấy mẫu',
            email_nhan_hoa_don 'Email nhận hóa đơn',
            ten_don_vi_bao_phi 'Tên đơn vị báo phí',
            ma_so_dn_bao_phi 'Mã số đơn vị báo phí',
            dia_chi_dkkd_don_vi_bao_phi 'Địa chỉ ĐKKD đơn vị báo phí',
            nguoi_lien_he 'Người liên hệ',
            so_dien_thoai 'Số điện thoại',deadline 'Hạn xử lý'
            FROM tblcnhq WHERE so_ho_so='{sohoso}' AND {trangthai} ORDER BY id"
        Dim sql5 As String = $"SELECT id,
            so_ho_so 'Số hồ sơ',
            ngay_tiep_nhan 'Ngày tiếp nhận',
            nguoi_tiep_nhan 'Người tiếp nhận',
            nguoi_xu_ly 'Người xử lý',
            nguoi_tham_dinh 'Người thẩm định',            
            ten_san_pham_vn 'Tên sản phẩm - Tiếng Việt',
            ten_san_pham_en 'Tên sản phẩm - Tiếng Anh',
            ky_hieu 'Ký hiệu',
            thong_tin_bo_sung 'Thông tin bổ sung',
            quy_chuan_ky_thuat 'QCVN',
            ghi_chu_qcvn 'Ghi chú QCVN',
            ma_hs 'Mã hồ sơ',
            hang_san_xuat_vn 'Hãng sản xuất - Tiếng Việt',
            hang_san_xuat_en 'Hãng sản xuất - Tiếng Anh',
            nha_may_san_xuat 'Nhà máy sản xuất',
            dia_chi_noi_san_xuat 'Địa chỉ nơi sản xuất',
            phuong_thuc_chung_nhan 'PTCN',
            so_gcn_iso_pt1 'Số GCN ISO',
            ngay_cap_iso_pt1 'Ngày cấp ISO',
            ngay_het_han_iso_pt1 'Ngày hết hạn ISO',
            to_chuc_cap_iso_pt1 'Tổ chức cấp ISO',
            so_dang_ky_ktcl_pt7 'Số đăng ký KTCL',
            ngay_xac_nhan_dang_ky_ktcl_pt7 'Ngày xác nhận đăng ký KTCL',
            so_to_khai_hai_quan_pt7 'Số tờ khai hải quan',
            ngay_to_khai_hai_quan_pt7 'Ngày tờ khai hải quan',
            so_luong_sp_cua_lo_hang_pt7 'Số lượng lô hàng',
            ghi_chu_thong_tin_lo_hang_pt7 'Ghi chú thông tin lô hàng',
            ngaydg 'Ngày đánh giá',
            ngay_hoan_thanh_dg 'Ngày hoàn thành đánh giá',
            nguon_goc_nhap_khau_sxtn 'Nguồn gốc',
            nguon_goc_sp_mau 'Nguồn gốc SP mẫu',
            so_ket_qua_do_kiem 'Số KQĐK',
            ngay_cap_ket_qua_do 'Ngày KQĐK',
            ten_don_vi_do_kiem_vn 'Tên ĐVĐK - Tiếng Việt',
            ten_don_vi_do_kiem_en 'Tên ĐVĐK - Tiếng Anh',
            serial_mau_san_pham_do_kiem 'Serial mẫu SP',        
            so_thong_bao_nop_tien 'Số thông báo nộp tiền',
            ma_i 'Mã I',
            ma_nhom_san_pham_ppp 'Mã PPP',
            ma_nguon_goc_tl 'Mã TL',        
            ngay_tbp 'Ngày TBP',
            ngay_cap_gcn 'Ngày cấp GCN',
            ngay_het_han_gcn 'Ngày hết hạn GCN',
            so_gcn 'Số GCN',
            so_serial_phoi_gcn 'Số Serial phôi GCN',
            ngay_an_thong_tin 'Ngày ẩn thông tin',
            ghi_chu_ve_hieu_luc_gcn 'Ghi chú về hiệu lực GCN',
            gcnthaythe 'GCN thay thế',
            loai_chung_chi 'Loại chứng chỉ',
            don_vi_de_nghi_cnhq_vn 'Đơn vị đề nghị CNHQ - Tiếng Việt',
            don_vi_de_nghi_cnhq_en 'Đơn vị đề nghị CNHQ - Tiếng Anh',
            ma_so_dn 'Mã số đơn vị',
            dia_chi_dang_ky_kinh_doanh 'Địa chỉ đăng ký kinh doanh',
            dia_chi_danh_gia 'Địa chỉ đánh giá, lấy mẫu',
            email_nhan_hoa_don 'Email nhận hóa đơn',
            ten_don_vi_bao_phi 'Tên đơn vị báo phí',
            ma_so_dn_bao_phi 'Mã số đơn vị báo phí',
            dia_chi_dkkd_don_vi_bao_phi 'Địa chỉ ĐKKD đơn vị báo phí',
            nguoi_lien_he 'Người liên hệ',
            so_dien_thoai 'Số điện thoại',
            trang_thai 'Trạng thái hồ sơ',deadline 'Hạn xử lý'
            FROM tblcnhq WHERE so_ho_so='{sohoso}' AND {trangthai} ORDER BY id"
        Dim dt1 As DataTable = MyLoadDataTable(sql1)
        Dim dt2 As DataTable = MyLoadDataTable(sql2)
        Dim dt3 As DataTable = MyLoadDataTable(sql3)
        Dim dt4 As DataTable = MyLoadDataTable(sql4)
        GridControl1.DataSource = dt1
        GridControl2.DataSource = dt2
        GridControl3.DataSource = dt3
        GridControl4.DataSource = dt4

        bindControl(barSoHoSo, dt1, "Số hồ sơ")
        bindControl(barGcn, dt1, "Số GCN")
        bindControl(barID, dt1, "id")
        bindControl(barPT, dt1, "PTCN")

        bindControl(lblKyHieu, dt1, "Ký hiệu")

        'bindControl(lblNgayTbp, dt1, "Ngày TBP")
        'bindControl(lblGCNThayThe, dt1, "GCN thay thế")
        bindControl(lblTrangThaiHs, dt1, "Trạng thái hồ sơ")
        FormatGrid(GridView1, False, False)
        FormatGrid(GridView2, False, False)
        FormatGrid(GridView3, False, False)
        FormatGrid(GridView4, False, False)
        Dim col As Integer = 0
        GridView1.Columns(col).Width = 40 : GridView1.Columns(col).OptionsColumn.FixedWidth = True
        GridView2.Columns(col).Width = 40 : GridView2.Columns(col).OptionsColumn.FixedWidth = True
        GridView3.Columns(col).Width = 40 : GridView3.Columns(col).OptionsColumn.FixedWidth = True
        GridView4.Columns(col).Width = 40 : GridView4.Columns(col).OptionsColumn.FixedWidth = True
        GridView1.Columns(1).Visible = False
        GridView2.Columns(1).Visible = False
        GridView3.Columns(1).Visible = False
        GridView4.Columns(1).Visible = False
        If dt2.Rows.Count > 0 Then
            'nguoixuly = dt1.Rows(0).Item("Người xử lý").ToString
            Dim pt As String = dt1.Rows(0).Item("PTCN").ToString
            With GridView2
                If pt = "7" Then
                    .Columns("Số GCN ISO").Visible = False
                    .Columns("Ngày cấp ISO").Visible = False
                    .Columns("Ngày hết hạn ISO").Visible = False
                    .Columns("Tổ chức cấp ISO").Visible = False

                    .Columns("Số đăng ký KTCL").Visible = True
                    .Columns("Ngày xác nhận đăng ký KTCL").Visible = True
                    .Columns("Số tờ khai hải quan").Visible = True
                    .Columns("Ngày tờ khai hải quan").Visible = True
                    .Columns("Số lượng lô hàng").Visible = False
                    .Columns("Ghi chú thông tin lô hàng").Visible = True
                ElseIf pt = "1" Then
                    .Columns("Số GCN ISO").Visible = True
                    .Columns("Ngày cấp ISO").Visible = True
                    .Columns("Ngày hết hạn ISO").Visible = True
                    .Columns("Tổ chức cấp ISO").Visible = True

                    .Columns("Số đăng ký KTCL").Visible = False
                    .Columns("Ngày xác nhận đăng ký KTCL").Visible = False
                    .Columns("Số tờ khai hải quan").Visible = False
                    .Columns("Ngày tờ khai hải quan").Visible = False
                    .Columns("Số lượng lô hàng").Visible = False
                    .Columns("Ghi chú thông tin lô hàng").Visible = False
                Else
                    .Columns("Số GCN ISO").Visible = False
                    .Columns("Ngày cấp ISO").Visible = False
                    .Columns("Ngày hết hạn ISO").Visible = False
                    .Columns("Tổ chức cấp ISO").Visible = False
                    .Columns("Số đăng ký KTCL").Visible = False
                    .Columns("Ngày xác nhận đăng ký KTCL").Visible = False
                    .Columns("Số tờ khai hải quan").Visible = False
                    .Columns("Ngày tờ khai hải quan").Visible = False
                    .Columns("Số lượng lô hàng").Visible = False
                    .Columns("Ghi chú thông tin lô hàng").Visible = False
                End If
            End With
        End If
        Try

        Catch ex As Exception
            MsgBox("Lỗi khi truy cập xử lý hồ sơ: " + ex.Message)
            ActiveForm.Close()
        End Try

        Cursor = Cursors.Arrow
    End Sub

    Private Sub btClose_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btClose.ItemClick
        'Dim sql As String = $"INSERT INTO tblcnhq(`so_ho_so`, `ngay_tiep_nhan`, `nguoi_tiep_nhan`, `don_vi_de_nghi_cnhq_vn`, `don_vi_de_nghi_cnhq_en`, `ma_so_dn`, `dia_chi_dang_ky_kinh_doanh`, `email_nhan_hoa_don`, `ten_don_vi_bao_phi`, `ma_so_dn_bao_phi`, `dia_chi_dkkd_don_vi_bao_phi`, `nguoi_lien_he`, `so_dien_thoai`, `phuong_thuc_chung_nhan`, `dia_chi_danh_gia`, `nguon_goc_nhap_khau_sxtn`, `loai_chung_chi`, `loaihinh_cnhq`, `hinhthuc`, `combo_hd`, `combo_dg`, `Chọn`) SELECT `so_ho_so`, `ngay_tiep_nhan`, `nguoi_tiep_nhan`, `don_vi_de_nghi_cnhq_vn`, `don_vi_de_nghi_cnhq_en`, `ma_so_dn`, `dia_chi_dang_ky_kinh_doanh`, `email_nhan_hoa_don`, `ten_don_vi_bao_phi`, `ma_so_dn_bao_phi`, `dia_chi_dkkd_don_vi_bao_phi`, `nguoi_lien_he`, `so_dien_thoai`, `phuong_thuc_chung_nhan`, `dia_chi_danh_gia`, `nguon_goc_nhap_khau_sxtn`, `loai_chung_chi`, `loaihinh_cnhq`, `hinhthuc`, `combo_hd`, `combo_dg`, `Chọn` FROM `tblcnhq` WHERE id={barID.Caption}"

        Me.Close()
    End Sub

    Private Sub btPdg_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btPdg.ItemClick
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdtbp")
        Dim TbpFolder As String
        FolderBrowserDialog.SelectedPath = GetFromReg("tbpfolder")
        If FolderBrowserDialog.ShowDialog = DialogResult.OK Then
            TbpFolder = FolderBrowserDialog.SelectedPath
            SaveToReg("tbpfolder", FolderBrowserDialog.SelectedPath)
        Else
            Exit Sub
        End If

        CreateFolder(TbpFolder)

        Dim sql As String = $"SELECT * FROM {BangCnhq} WHERE id = '{barID.Caption}'"
        Dim dt As DataTable = MyLoadDataTable(sql)

        Dim so_ho_so As String = dt.Rows(0).Item("so_ho_so").ToString
        Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString
        Dim ngaydg As String = dt.Rows(0).Item("ngaydg").ToString
        If IsDate(ngaydg) Then
            Dim datedg As Date = Convert.ToDateTime(ngaydg)
            ngaydg = $"ngày {datedg:dd} tháng {datedg:MM} năm {datedg:yyyy}"
        End If
        Dim email_nhan_hoa_don As String = dt.Rows(0).Item("email_nhan_hoa_don").ToString
        Dim don_vi_de_nghi_cnhq_vn As String = dt.Rows(0).Item("don_vi_de_nghi_cnhq_vn").ToString
        Dim dia_chi_dang_ky_kinh_doanh As String = dt.Rows(0).Item("dia_chi_dang_ky_kinh_doanh").ToString
        Dim dia_chi_danh_gia As String = dt.Rows(0).Item("dia_chi_danh_gia").ToString
        Dim nguoi_lien_he As String = dt.Rows(0).Item("nguoi_lien_he").ToString
        Dim so_dien_thoai As String = dt.Rows(0).Item("so_dien_thoai").ToString
        Dim ten_san_pham_vn As String = dt.Rows(0).Item("ten_san_pham_vn").ToString
        Dim hang_san_xuat_vn As String = dt.Rows(0).Item("hang_san_xuat_vn").ToString

        Dim quy_chuan_ky_thuat As String = dt.Rows(0).Item("quy_chuan_ky_thuat").ToString
        Dim so_thong_bao_nop_tien As String = dt.Rows(0).Item("so_thong_bao_nop_tien").ToString

        Dim ky_hieu As String = dt.Rows(0).Item("ky_hieu").ToString

        Dim phuong_thuc_chung_nhan As String = dt.Rows(0).Item("phuong_thuc_chung_nhan").ToString

        Dim so_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("so_dang_ky_ktcl_pt7").ToString
        Dim ngay_xac_nhan_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("ngay_xac_nhan_dang_ky_ktcl_pt7").ToString

        Dim so_ket_qua_do_kiem As String = dt.Rows(0).Item("so_ket_qua_do_kiem").ToString
        Dim ngay_cap_ket_qua_do As String = dt.Rows(0).Item("ngay_cap_ket_qua_do").ToString
        Dim ten_don_vi_do_kiem_vn As String = dt.Rows(0).Item("ten_don_vi_do_kiem_vn").ToString
        Dim loai_chung_chi As String = dt.Rows(0).Item("loai_chung_chi").ToString

        Dim nguoi_tham_dinh As String = dt.Rows(0).Item("nguoi_tham_dinh").ToString
        Dim nguoi_xu_ly As String = dt.Rows(0).Item("nguoi_xu_ly").ToString
        Dim ma_nhom_san_pham_ppp As String = dt.Rows(0).Item("ma_nhom_san_pham_ppp").ToString
        Dim nguon_goc_nhap_khau_sxtn As String = dt.Rows(0).Item("nguon_goc_nhap_khau_sxtn").ToString
        Dim so_gcn As String = dt.Rows(0).Item("so_gcn").ToString

        Dim ngaydx As String = $"ngày {Now.Day:00} tháng {Now.Month:00} năm {Now.Year}"
        Dim tbpFilePath As String = $"{TbpFolder}\HS-{ToSafeFileName(so_ho_so)}-PĐG-PT{phuong_thuc_chung_nhan}-KH-{ToSafeFileName(ky_hieu)}.docx"

        sql = $"SELECT y_kien,DATE_FORMAT(created, '%d/%m/%Y') created,nguoi_y_kien,ghi_chu FROM tblykienxl WHERE so_ho_so='{sohoso}' AND idtn={barID.Caption} ORDER BY id"
        dt = MyLoadDataTable(sql)

        '==================================Phiếu đánh giá==================================
        document = DocumentModel.Load($"{RootFolder}\temps\pdghs.docx")
        Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(1), Table)

        For i As Integer = 0 To dt.Rows.Count - 1
            Dim row As New TableRow(document)
            table.Rows.Add(row)
            AddOneCell(row, $"{dt.Rows(i).Item(0)}",,,,,, 12.5)
            AddOneCell(row, $"{dt.Rows(i).Item(1)}",,,,,, 12.5)
            AddOneCell(row, $"{dt.Rows(i).Item(2)}",,,,,, 12.5)
            AddOneCell(row, $"{dt.Rows(i).Item(3)}",,,,,, 12.5)
        Next

        If IsDate(ngay_xac_nhan_dang_ky_ktcl_pt7) Then
            ngay_xac_nhan_dang_ky_ktcl_pt7 = $"{Convert.ToDateTime(ngay_xac_nhan_dang_ky_ktcl_pt7):dd/MM/yyyy}"
        End If

        document.Content.Replace("#nam", Now.Year.ToString)
        document.Content.Replace("#ngaydx", ngaydx)
        document.Content.Replace("#tendn", don_vi_de_nghi_cnhq_vn)
        document.Content.Replace("#diachidn", dia_chi_dang_ky_kinh_doanh)
        document.Content.Replace("#diachidg", dia_chi_danh_gia)
        document.Content.Replace("#ngaytn", $"{Convert.ToDateTime(ngay_tiep_nhan):dd/MM/yyyy}")
        document.Content.Replace("#ngaydg", ngaydg)
        document.Content.Replace("#sohoso", so_ho_so)
        document.Content.Replace("#kyhieu", ky_hieu)

        document.Content.Replace("#kqdk", GhepChuoi(so_ket_qua_do_kiem, ngay_cap_ket_qua_do, ten_don_vi_do_kiem_vn))

        document.Content.Replace("#nguoi_lien_he", nguoi_lien_he)
        document.Content.Replace("#so_dien_thoai", so_dien_thoai)
        document.Content.Replace("#ten_san_pham_vn", ten_san_pham_vn)
        document.Content.Replace("#hang_san_xuat_vn", hang_san_xuat_vn)

        document.Content.Replace("#quy_chuan_ky_thuat", quy_chuan_ky_thuat)
        document.Content.Replace("#tbp", so_thong_bao_nop_tien)
        document.Content.Replace("#sotien", "0")
        document.Content.Replace("#kqdl", so_dang_ky_ktcl_pt7)
        document.Content.Replace("#ngaydkcl", ngay_xac_nhan_dang_ky_ktcl_pt7)

        document.Content.Replace("#nguoixl", nguoi_xu_ly)
        document.Content.Replace("#nguoitd", nguoi_tham_dinh)
        document.Content.Replace("#so_gcn", so_gcn)
        document.Content.Replace("#ppp", ma_nhom_san_pham_ppp)
        document.Content.Replace("#nguongoc", nguon_goc_nhap_khau_sxtn)
        Dim noicap As String = so_gcn.Substring(0, 1).ToUpper
        Dim noicapvn As String
        Select Case noicap
            Case "A"
                noicapvn = "Hà Nội"
            Case "B"
                noicapvn = "Tp. Hồ Chí Minh"
            Case "C"
                noicapvn = "Đà Nẵng"
            Case Else
                noicapvn = "Chưa xác định"
        End Select
        document.Content.Replace("#mien", noicapvn)
        If FileExists(tbpFilePath) = True Then
            Try
                Kill(tbpFilePath)
            Catch ex As Exception
                MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
            End Try
        End If

        document.Save(tbpFilePath)
        Me.Close()
        OpenFolder(TbpFolder)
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

    Private Sub btCapGcn_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btPheDuyet.ItemClick
        If IsDate(lblGCNThayThe.Text) = False Then
            'MsgBox("Sản phẩm này chưa có đề nghị cấp Giấy chứng nhận!", vbInformation)
            'Exit Sub
        End If
        If barGcn.Caption.Substring(0, 1) <> "T" Then
            MsgBox("Sản phẩm này đã cấp Giấy chứng nhận!", vbInformation)
            Exit Sub
        End If
        CapGcn = True
        sohoso = barSoHoSo.Caption
        phuongthuc = barPT.Caption
        Dim frm = New frmPheDuyet
        frm.ShowDialog()
        TimerLoad.Enabled = True
    End Sub

    Private Sub btDeNghiCapGcn_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btChuyenPheDuyet.ItemClick
        If barGcn.Caption.Substring(0, 1) <> "T" Then
            MsgBox("Sản phẩm này đã cấp Giấy chứng nhận!", vbInformation)
            Exit Sub
        End If
        CapGcn = False
        sohoso = barSoHoSo.Caption
        phuongthuc = barPT.Caption
        Dim frm = New frmPheDuyet
        frm.ShowDialog()
        TimerLoad.Enabled = True
    End Sub

    Private Sub btExport55Field_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btExport55Field.ItemClick

        Dim sql As String = $"SELECT so_ho_so AS 'Số hồ sơ',ngay_tiep_nhan AS 'Ngày tiếp nhận',nguoi_tiep_nhan AS 'Người tiếp nhận',don_vi_de_nghi_cnhq_vn AS 'Đơn vị đề nghị CNHQ (Tiếng Việt)',don_vi_de_nghi_cnhq_en AS 'Đơn vị đề nghị CNHQ (Tiếng Anh)',ma_so_dn AS 'Mã số DN',dia_chi_dang_ky_kinh_doanh AS 'Địa chỉ đăng ký kinh doanh ',email_nhan_hoa_don AS 'Email nhận hóa đơn',ten_don_vi_bao_phi AS 'Tên đơn vị báo phí',ma_so_dn_bao_phi AS 'Mã số DN báo phí',dia_chi_dkkd_don_vi_bao_phi AS 'Địa chỉ ĐKKD đơn vị báo phí',nguoi_lien_he AS 'Người liên hệ
        ',so_dien_thoai AS 'Số điện thoại
        ',nguoi_xu_ly AS 'Người xử lý
        ',nguoi_tham_dinh AS 'Người thẩm định
        ',ten_san_pham_vn AS 'Tên sản phẩm (Tiếng Việt)
        ',ten_san_pham_en AS 'Tên sản phẩm (Tiếng Anh)
        ',ky_hieu AS 'Ký hiệu ',thong_tin_bo_sung AS 'Thông tin bổ sung 
        ',ma_hs AS 'Mã HS
        ',hang_san_xuat_vn AS 'Hãng sản xuất (Tiếng Việt)
        ',hang_san_xuat_en AS 'Hãng sản xuất (Tiếng Anh)
        ',nha_may_san_xuat AS 'Nhà máy sản xuất ',dia_chi_noi_san_xuat AS 'Địa chỉ nơi sản xuất ',phuong_thuc_chung_nhan AS 'Phương thức chứng nhận ',so_gcn_iso_pt1 AS 'Số GCN ISO (PT1)
        ',ngay_cap_iso_pt1 AS 'Ngày cấp ISO (PT1)
        ',ngay_het_han_iso_pt1 AS 'Ngày hết hạn ISO (PT1)
        ',to_chuc_cap_iso_pt1 AS 'Tổ chức cấp ISO (PT1)',so_dang_ky_ktcl_pt7 AS 'Số Đăng ký KTCL (PT7) 
        ',ngay_xac_nhan_dang_ky_ktcl_pt7 AS 'Ngày xác nhận đăng ký KTCL (PT7)
        ',so_to_khai_hai_quan_pt7 AS 'Số tờ khai hải quan (PT7) ',ngay_to_khai_hai_quan_pt7 AS 'Ngày tờ khai hải quan (PT7)
        ',so_luong_sp_cua_lo_hang_pt7 AS 'Số lượng SP của lô hàng (PT7) 
        ',ghi_chu_thong_tin_lo_hang_pt7 AS 'Ghi chú thông tin lô hàng (PT7)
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
        Dim fld As String = RootFolder + $"\Dữ liệu 55 trường"
        CreateFolder(fld)

        MyDatatableToExcelMultiSheet($"{fld}\Dữ liệu 55 trường HS-{sohoso.Replace("/", "-")}.xlsx", {sql}, {$"Dữ liệu 55 trường"})
        OpenFolder(fld)
        Debug.Print(sql)
    End Sub

    Private Sub btChuyenThamDinh_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btChuyenThamDinh.ItemClick
        sohoso = barSoHoSo.Caption
        phuongthuc = barPT.Caption
        hanh_dong_chuyen = "Chuyển thẩm định"
        Dim frm = New frmChuyen
        frm.ShowDialog()
        TimerLoad.Enabled = True
    End Sub

    Private Sub btChuyenXuLy_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btChuyenXuLy.ItemClick
        sohoso = barSoHoSo.Caption
        phuongthuc = barPT.Caption
        hanh_dong_chuyen = "Đã thẩm định"
        Dim frm = New frmChuyen
        frm.ShowDialog()
        TimerLoad.Enabled = True
    End Sub

    Private Sub btChoNopPhi_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btChoNopPhi.ItemClick
        MyUpdateData($"UPDATE tblcnhq SET trang_thai='Chờ nộp phí' WHERE id={barID.Caption}")
        TimerLoad.Enabled = True
    End Sub

    Private Sub lblTrangThaiHs_Click(sender As Object, e As EventArgs) Handles lblTrangThaiHs.Click

    End Sub

    Private Sub lblTrangThaiHs_TextChanged(sender As Object, e As EventArgs) Handles lblTrangThaiHs.TextChanged
        Select Case lblTrangThaiHs.Text
            Case "Chờ nộp phí", "Hoàn thành"
                btChoNopPhi.Enabled = False
                btPheDuyet.Enabled = False
                btYKien.Enabled = False
            Case Else
                btPheDuyet.Enabled = True
                btChoNopPhi.Enabled = True
                btYKien.Enabled = True
        End Select
    End Sub

    Private Sub RibbonControl1_Click(sender As Object, e As EventArgs) Handles RibbonControl1.Click

    End Sub

    Private Sub BtNmsx_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles BtNmsx.ItemClick
        sohoso = barSoHoSo.Caption
        sogcn = barID.Caption
        kyhieu = lblKyHieu.Text
        Dim frm = New frmAddChungChi
        frm.ShowDialog()
        TimerLoad.Enabled = True
    End Sub

    Private Sub btKqdk_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btKqdk.ItemClick
        sohoso = barSoHoSo.Caption
        sogcn = barID.Caption
        Dim frm = New frmAddKqdk
        frm.ShowDialog()
        TimerLoad.Enabled = True
    End Sub

    Private Sub btBoSung_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btBoSung.ItemClick
        sohoso = barSoHoSo.Caption
        sogcn = barID.Caption
        kyhieu = lblKyHieu.Text
        Dim frm = New frmTTBS
        frm.ShowDialog()
        TimerLoad.Enabled = True
    End Sub

End Class