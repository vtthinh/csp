Public Class frmExportToPcn
    Private Sub frmExportToPcn_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        DateEdit1.DateTime = Now

    End Sub

    Private Sub btExport_Click(sender As Object, e As EventArgs) Handles btExport.Click
        Dim fld As String = RootFolder + $"\Phiếu nhận"
        CreateFolder(fld)
        Dim sql As String = $"SELECT ROW_NUMBER() OVER (ORDER BY id) AS STT, so_ho_so 'SỐ HỒ SƠ',ngay_tiep_nhan 'NGÀY NHẬN',don_vi_de_nghi_cnhq_vn 'TÊN CÔNG TY',ma_so_dn_bao_phi 'MÃ SỐ THUẾ', ten_san_pham_vn 'TÊN SẢN PHẨM',
        ky_hieu 'KÝ HIỆU',CONCAT(nguon_goc_nhap_khau_sxtn,' (PT',phuong_thuc_chung_nhan,')') 'PHƯƠNG THỨC',nguoi_tiep_nhan 'NGƯỜI TIẾP NHẬN',
        nguoi_xu_ly 'NGƯỜI XỬ LÝ',nguoi_tham_dinh 'NGƯỜI THẨM ĐỊNH',DATE_ADD(ngay_tiep_nhan, INTERVAL 7 DAY) 'NGÀY DỰ KIẾN TRẢ KẾT QUẢ',null 'Ý kiến người xử lý' 
        FROM tblcnhq WHERE ngay_tiep_nhan='{DateEdit1.DateTime:yyyy-MM-dd}'"
        MyDatatableToExcelMultiSheet($"{fld}\TN {DateEdit1.DateTime:yyyy-MM-dd}.xlsx", {sql}, {$"Tiếp nhận CNHQ {Now.Year}"})
        OpenFolder(fld)
        Debug.Print(sql)
    End Sub
End Class