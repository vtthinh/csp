Public Class frmLuanChuyenHs
    Private Sub frmLuanChuyenHs_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim dt As DataTable = MyLoadDataTable($"SELECT * FROM tblluanchuyen WHERE so_ho_so='{sohoso}' ORDER BY id DESC")
        If dt.Rows.Count > 0 Then
            bindControl(txtSoHs, dt, "so_ho_so")
            bindControl(cbDv, dt, "chuyen_den")
            bindControl(txtLyDo, dt, "ly_do_luan_chuyen")
        Else
            txtSoHs.Text = sohoso
            txtLyDo.Text = "LĐTT luân chuyển trực tiếp"
            btReject.Enabled = False
            btChuyen.Text = "Luân chuyển"
        End If
        cbDv.Properties.Items.Add("P. Chứng nhận")
        cbDv.Properties.Items.Add("Chi nhánh Miền Nam")
        cbDv.Properties.Items.Add("Chi nhánh Miền Trung")
        Dim dt2 As DataTable = MyLoadDataTable("SELECT b.phongban, COUNT(DISTINCT a.so_ho_so) AS 'Số hồ sơ', COUNT(*) AS 'Số sản phẩm' FROM tblcanbo b LEFT JOIN `tblcnhq` a ON a.nguoi_xu_ly=b.hoten WHERE a.ngay_cap_gcn IS NULL AND a.cap_gcn=1 GROUP BY b.phongban")
        GridControl1.DataSource = dt2
        FormatGrid(GridView1,, False)
    End Sub

    Private Sub ComboBoxEdit2_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbDv.SelectedIndexChanged
        If cbDv.Text <> "" Then
            SaveToReg("dv", cbDv.EditValue.ToString)
            txtYKien.Text = $"K/c {cbDv.Text} xử lý"
        End If
    End Sub

    Private Sub btChuyen_Click(sender As Object, e As EventArgs) Handles btChuyen.Click
        Dim mai As String = ""
        Select Case cbDv.Text
            Case "P. Chứng nhận"
                mai = "A"
            Case "Chi nhánh Miền Nam"
                mai = "B"
            Case "Chi nhánh Miền Trung"
                mai = "C"
        End Select
        Dim sql As String = $"UPDATE tblluanchuyen SET y_kien_chi_dao='{txtYKien.Text}' WHERE so_ho_so='{sohoso}';
        UPDATE tblcnhq SET trang_thai='Chờ phân công',ma_i='{mai}',ngay_luan_chuyen = DATE(NOW()) WHERE so_ho_so='{sohoso}'"
        If btChuyen.Text = "Luân chuyển" Then
            sql = $"INSERT INTO tblluanchuyen(so_ho_so,ly_do_luan_chuyen,y_kien_chi_dao,chuyen_tu,chuyen_den,lddv) VALUES('{sohoso}','{txtLyDo.Text}','{txtYKien.Text.Replace("'", "")}','Trung tâm','{cbDv.Text}','{hoten}');
            UPDATE tblcnhq SET trang_thai='Chờ phân công',ma_i='{mai}',ngay_luan_chuyen = DATE(NOW()) WHERE so_ho_so='{sohoso}'"
        End If
        NeedReload = MyUpdateData(sql)
        Me.Close()
    End Sub

    Private Sub btReject_Click(sender As Object, e As EventArgs) Handles btReject.Click
        Dim sql As String = $"UPDATE tblluanchuyen SET y_kien_chi_dao='{txtYKien.Text}' WHERE so_ho_so='{sohoso}';UPDATE tblcnhq SET trang_thai='Chờ phân công' WHERE so_ho_so='{sohoso}'"
        NeedReload = MyUpdateData(sql)
        Me.Close()
    End Sub
End Class