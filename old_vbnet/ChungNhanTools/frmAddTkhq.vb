Public Class frmAddTkhq
    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        If txtSoDkcl.Text = "" Then
            txtSoDkcl.Focus()
            Exit Sub
        End If
        'Dim dk As String = IIf(RadioButton1.Checked = True, $"so_ho_so = '{sohoso}'", $"id = '{sogcn}'").ToString
        Dim NgayDk As String = IIf(NgayDKKTCL.Text <> "", $"'{NgayDKKTCL.DateTime:yyyy-MM-dd}'", "NULL").ToString
        Dim NgayTk1 As String = IIf(NgayTKHQ1.Text <> "", $"{NgayTKHQ1.DateTime:yyyy-MM-dd}", "").ToString
        Dim NgayTk2 As String = IIf(NgayTKHQ2.Text <> "", $"{NgayTKHQ2.DateTime:yyyy-MM-dd}", "").ToString
        If NgayTk2 <> "" Then
            NgayTk1 += $"#*{NgayTk2}"
        End If
        Dim NgayHd As String = IIf(NgayHoaDon.Text <> "", $"'{NgayHoaDon.DateTime:yyyy-MM-dd}'", "NULL").ToString
        Dim sql As String = $"UPDATE tblcnhq SET
            so_dang_ky_ktcl_pt7='{txtSoDkcl.Text}',
            so_to_khai_hai_quan_pt7='{txtSoTkhq.Text}',
            dia_chi_danh_gia='{txtDcDg.Text}',
            ngay_xac_nhan_dang_ky_ktcl_pt7={NgayDk},
            ngay_to_khai_hai_quan_pt7='{NgayTk1}',so_hoa_don_pt7='{TxtSoHoaDon.Text}',ngay_hoa_don_pt7={NgayHd},
            so_luong_sp_cua_lo_hang_pt7='{txtLoHang.Text}',ghi_chu_thong_tin_lo_hang_pt7='{txtTTLH.Text}',last_edit='{hoten}' WHERE id = '{sogcn}'"
        MyUpdateData(sql)
        NeedReload = True
        Me.Close()
    End Sub

    Private Sub frmAddTkhq_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim dt As DataTable = MyLoadDataTable($"Select so_dang_ky_ktcl_pt7,ngay_xac_nhan_dang_ky_ktcl_pt7,so_to_khai_hai_quan_pt7,
        ngay_to_khai_hai_quan_pt7,so_luong_sp_cua_lo_hang_pt7,ghi_chu_thong_tin_lo_hang_pt7,dia_chi_danh_gia FROM tblcnhq WHERE id = '{sogcn}'")
        txtSoDkcl.Text = dt.Rows(0).Item(0).ToString
        NgayDKKTCL.DateTime = Convert.ToDateTime(dt.Rows(0).Item(1))
        txtSoTkhq.Text = dt.Rows(0).Item(2).ToString
        Dim ngaytk As String() = Split(dt.Rows(0).Item(3).ToString, "#*")
        If ngaytk.Length > 0 Then
            NgayTKHQ1.DateTime = Convert.ToDateTime(ngaytk(0))
        End If
        If ngaytk.Length > 1 Then
            NgayTKHQ2.DateTime = Convert.ToDateTime(ngaytk(1))
        End If
        txtLoHang.Text = dt.Rows(0).Item(4).ToString
        txtTTLH.Text = dt.Rows(0).Item(5).ToString
        txtDcDg.Text = dt.Rows(0).Item(6).ToString
    End Sub
End Class