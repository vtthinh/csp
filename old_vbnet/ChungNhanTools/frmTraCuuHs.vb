Imports GemBox.Spreadsheet

Public Class frmTraCuuHs
    Dim dt1 As DataTable
    Dim dt2 As DataTable
    Dim dk As String = ""

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False

        dt1 = MyLoadDataTable($"SELECT id,stt,so_ho_so 'Số hồ sơ',    
            don_vi_de_nghi_cnhq_vn 'Đơn vị nộp hồ sơ',  
            ten_san_pham_vn 'Tên sản phẩm',
            ky_hieu 'Ký hiệu sản phẩm',
            ngay_tiep_nhan 'Ngày tiếp nhận',
            nguoi_tiep_nhan 'Người tiếp nhận',
            nguoi_xu_ly 'Người xử lý',
            nguoi_tham_dinh 'Người thẩm định',
            trang_thai 'Trạng thái hồ sơ' FROM tblcnhq WHERE {dk} ORDER BY id")
        Dim sql2 As String = $"SELECT id,stt,so_ho_so 'Số hồ sơ', nguoi_xu_ly 'Người xử lý',   
            don_vi_de_nghi_cnhq_vn 'Đơn vị nộp hồ sơ',  
            ten_san_pham_vn 'Tên sản phẩm',
            ky_hieu 'Ký hiệu sản phẩm',
            ngay_cap_gcn 'Ngày cấp',
            so_thong_bao_nop_tien 'Số thông báo nộp tiền',
            hang_san_xuat_vn 'Hãng sản xuất',
            phuong_thuc_chung_nhan 'PTCN',
            ma_nhom_san_pham_ppp 'Mã nhóm SP',ten_don_vi_do_kiem_vn 'Tên đơn vị đo kiểm',so_gcn 'Số giấy chứng nhận',ngay_cap_gcn 'Ngày cấp GCN',CONCAT('HS Code: ',ma_hs) 'Mã HS',quy_chuan_ky_thuat 'QCVN' FROM tblcnhq WHERE {dk} AND ngay_cap_gcn IS NOT NULL ORDER BY id"
        'Debug.Print(sql2)
        dt2 = MyLoadDataTable(sql2)
        GridControl1.DataSource = dt1
        FormatGrid(GridView1)
        GridControl2.DataSource = dt2
        FormatGrid(GridView2)
        With GridView1
            .Columns("id").Visible = False
            .Columns("stt").Visible = False
            .OptionsView.ShowFooter = True
            .Columns("Ký hiệu sản phẩm").SummaryItem.SummaryType = DevExpress.Data.SummaryItemType.Count
            .Columns("Ký hiệu sản phẩm").SummaryItem.DisplayFormat = "Tổng SP: {0}"
        End With
        If dt2 IsNot Nothing Then
            With GridView2
                .Columns("id").Visible = False
                .Columns("stt").Visible = False
                .OptionsView.ShowFooter = True
                .Columns("Số giấy chứng nhận").SummaryItem.SummaryType = DevExpress.Data.SummaryItemType.Count
                .Columns("Số giấy chứng nhận").SummaryItem.DisplayFormat = "Tổng GCN: {0}"
            End With
        End If
    End Sub

    Private Sub btExportExcel1_Click(sender As Object, e As EventArgs) Handles btExportExcel1.Click

        Dim TenFile As String
        Dim TenSheet As String
        Dim GC As DevExpress.XtraGrid.GridControl
        Dim GV As DevExpress.XtraGrid.Views.Grid.GridView
        If TabPanel.SelectedPage Is Tab1 Then
            TenFile = $"Thông tin hồ sơ {Now:yyyy-MM-dd}.xlsx"
            GC = GridControl1
            GV = GridView1
            TenSheet = "Thông tin hồ sơ"
        Else
            TenFile = $"Thông tin giấy chứng nhận {Now:yyyy-MM-dd}.xlsx"
            GC = GridControl2
            GV = GridView2
            TenSheet = "Thông tin giấy chứng nhận"
        End If

        Dim filesave As SaveFileDialog = New SaveFileDialog
        filesave.Filter = "Excel (*.xlsx)|*.xlsx"
        filesave.FileName = TenFile
        If filesave.ShowDialog = DialogResult.OK Then
            Dim FilePath As String = filesave.FileName
            If FilePath <> "" Then
                Dim workbook = New ExcelFile
                Dim dt As DataTable = CType(GC.DataSource, DataTable)
                Dim dv As New DataView(dt)

                dv.RowFilter = GV.ActiveFilterString

                Dim dtFiltered As DataTable = dv.ToTable()
                ExportToSheet(workbook, TenSheet, dtFiltered)
                workbook.Save(FilePath)
                OpenFile(FilePath)
            End If
        End If
    End Sub

    Private Sub frmTraCuuHs_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        DateEdit1.DateTime = Convert.ToDateTime($"01/01/{Now.Year}")
        DateEdit2.DateTime = Now
        dk = $"ngay_tiep_nhan BETWEEN '{DateEdit1.DateTime:yyyy-MM-dd}' AND '{DateEdit2.DateTime:yyyy-MM-dd}' AND ma_i = '{ma_i}'"
        TabPanel.AppearanceButton.Normal.Font = New Font("Tahoma", 11)
        TabPanel.AppearanceButton.Hovered.Font = New Font("Tahoma", 11, FontStyle.Bold)
        TabPanel.AppearanceButton.Pressed.Font = New Font("Tahoma", 11, FontStyle.Bold)
        MyDataTableToCheckedCombobox(ckbHsCode, "SELECT DISTINCT ma_hs FROM tblcnhq WHERE LENGTH(ma_hs)>3 ORDER BY ma_hs")
        MyDataTableToCheckedCombobox(ckbQcvn, "SELECT qcvn FROM tblqcvn ORDER BY CAST(SUBSTRING_INDEX(SUBSTRING(qcvn, 6), ':', 1) AS UNSIGNED)")
    End Sub

    Private Sub btLoc_Click(sender As Object, e As EventArgs) Handles btLoc.Click
        btLoc.Enabled = False

        If RadioButton1.Checked = True Then
            dk = $"(ngay_tiep_nhan BETWEEN '{DateEdit1.DateTime:yyyy-MM-dd}' AND '{DateEdit2.DateTime:yyyy-MM-dd}')"
        Else
            dk = $"(ngay_cap_gcn BETWEEN '{DateEdit1.DateTime:yyyy-MM-dd}' AND '{DateEdit2.DateTime:yyyy-MM-dd}')"
        End If

        If ComboBoxEdit1.Text = "Theo miền" Then
            dk += $" AND ma_i = '{ma_i}'"
        End If
        Dim hscode As String = ckbHsCode.Text.Replace(", ", "','")
        If hscode.Length > 5 Then
            hscode = $"'{hscode}'"
            dk += $" AND ma_hs IN({hscode})"
        End If
        Dim qcvn As String = ckbQcvn.Text.Replace(", ", ",")
        If qcvn.Length > 10 Then
            Dim arr = qcvn.Split(","c)
            dk += $" AND ({String.Join(" OR ", arr.Select(Function(x) $"FIND_IN_SET('{x.Trim()}', quy_chuan_ky_thuat) > 0"))})"
        End If
        Debug.Print(dk)
        TimerLoad.Enabled = True
        btLoc.Enabled = True
    End Sub

    Private Sub btExportExcel2_Click(sender As Object, e As EventArgs) Handles btExportExcel2.Click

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
        ',nha_may_san_xuat AS 'Nhà máy sản xuất ',dia_chi_noi_san_xuat AS 'Địa chỉ nơi sản xuất ',phuong_thuc_chung_nhan AS 'Phương thức chứng nhận ',
        so_gcn_iso_pt1 AS 'Số GCN ISO (PT1)',ngay_cap_iso_pt1 AS 'Ngày cấp ISO (PT1)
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
         FROM tblcnhq WHERE {dk}"
        Dim fld As String = RootFolder + $"\Dữ liệu 55 trường"
        CreateFolder(fld)

        MyDatatableToExcelMultiSheet($"{fld}\Dữ liệu 55 trường từ {DateEdit1.DateTime:dd-MM-yyyy} đến {DateEdit2.DateTime:dd-MM-yyyy}.xlsx", {sql}, {$"Dữ liệu 55 trường"})
        OpenFolder(fld)
    End Sub

    Private Sub BtExportWord_Click(sender As Object, e As EventArgs) Handles BtExportWord.Click
        Dim GV As DevExpress.XtraGrid.Views.Grid.GridView
        If TabPanel.SelectedPage Is Tab1 Then
            GV = GridView1
        Else
            GV = GridView2
        End If
        id1 = CInt(GV.GetRowCellValue(GV.FocusedRowHandle, "id"))
        stt = GV.GetRowCellValue(GV.FocusedRowHandle, "stt").ToString
        sohoso = GV.GetRowCellValue(GV.FocusedRowHandle, "Số hồ sơ").ToString
        kyhieu = GV.GetRowCellValue(GV.FocusedRowHandle, "Ký hiệu sản phẩm").ToString
        Dim frm = New frmPdg
        frm.ShowDialog()
    End Sub
End Class