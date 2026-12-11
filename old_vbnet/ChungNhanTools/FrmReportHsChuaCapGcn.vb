Imports DevExpress.XtraEditors.Controls

Public Class FrmReportHsChuaCapGcn
    Dim sql As String = "SELECT a.id,a.so_ho_so,a.ky_hieu,a.nguoi_xu_ly,b.y_kien FROM tblcnhq a LEFT JOIN tblykienxl b ON a.id=b.idtn WHERE a.trang_thai='Hoàn thành' AND b.trang_thai_xl=1"

    Private Sub FrmReportHsChuaCapGcn_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim arr1 As String() = Split("so_ho_so,ngay_tiep_nhan,ngay_tiep_nhan_2,nguoi_tiep_nhan,don_vi_de_nghi_cnhq_vn,ten_don_vi_bao_phi,nguoi_xu_ly,nguoi_tham_dinh,nguoi_tham_dinh_2,ten_san_pham_vn,ky_hieu,thong_tin_bo_sung,hang_san_xuat_vn,nha_may_san_xuat,phuong_thuc_chung_nhan,so_gcn,so_thong_bao_nop_tien,ngay_luan_chuyen", ",")
        Dim arr2 As String() = Split("Số hồ sơ,Ngày đăng ký,Ngày tiếp nhận,Người tiếp nhận,Đơn vị đề nghị CNHQ,Tên đơn vị báo phí,Người xử lý,Người thẩm định 1,Người thẩm định 2,Tên sản phẩm,Ký hiệu,Thông tin bổ sung,Hãng sản xuất,Nhà máy sản xuất,PTCN,Số giấy chứng nhận,Số thông báo phí,Ngày luân chuyển", ",")

        CheckedListBoxControl1.Items.AddRange(arr1)
        CheckedListBoxControl2.Items.AddRange(arr2)

        For i As Integer = 0 To CheckedListBoxControl1.Items.Count - 1
            Select Case CheckedListBoxControl1.Items(i).ToString
                Case "so_ho_so", "ngay_tiep_nhan", "ngay_tiep_nhan_2", "nguoi_xu_ly", "phuong_thuc_chung_nhan", "so_gcn"
                    CheckedListBoxControl2.Items(i).CheckState = CheckState.Checked
            End Select
        Next
    End Sub

    Private Sub CheckedComboBoxEdit1_EditValueChanged(sender As Object, e As EventArgs)

    End Sub

    Private Sub CheckedComboBoxEdit1_Closed(sender As Object, e As ClosedEventArgs)

    End Sub

    Private Sub BtExport_Click(sender As Object, e As EventArgs) Handles BtExport.Click
        BtExport.Enabled = False
        Cursor = Cursors.WaitCursor
        sql = "SELECT"
        For i As Integer = 0 To CheckedListBoxControl2.Items.Count - 1
            If CheckedListBoxControl2.Items(i).CheckState = CheckState.Checked Then
                If sql = "SELECT" Then
                    sql += $" a.{CheckedListBoxControl1.Items(i)} AS '{CheckedListBoxControl2.Items(i)}'"
                Else
                    sql += $", a.{CheckedListBoxControl1.Items(i)} AS '{CheckedListBoxControl2.Items(i)}'"
                End If

            End If
        Next
        sql += ", b.y_kien 'Nội dung trao đổi với doanh nghiệp',a.trang_thai 'Trạng thái hồ sơ',b.created 'Thời gian gửi ý kiến cho doanh nghiệp' FROM tblcnhq a LEFT JOIN tblykienxl b ON a.id=b.idtn AND b.trang_thai_xl=1 WHERE a.ma_i = 'MAI' ORDER BY a.so_ho_so"
        Dim sql1 As String = sql.Replace("a.ma_i = 'MAI'", "a.ma_i = 'A'")
        Dim sql2 As String = sql.Replace("a.ma_i = 'MAI'", "a.ma_i = 'B'")
        Dim sql3 As String = sql.Replace("a.ma_i = 'MAI'", "a.ma_i = 'C'")
        Debug.Print(sql1)
        MyDatatableToExcelMultiSheet({sql1, sql2, sql3}, {"MB", "MN", "MT"})
        BtExport.Enabled = True
        Cursor = Cursors.Arrow
    End Sub
End Class