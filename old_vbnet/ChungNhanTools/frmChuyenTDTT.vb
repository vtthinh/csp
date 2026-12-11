Imports MySqlConnector

Public Class frmChuyenTDTT
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable
    Dim TongSp As Integer = 0
    Dim last_nnnn As Integer = 0
    Dim last_tbp As Integer = 0

    Private Sub frmChuyenPheDuyet_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim sql1 As String = $"SELECT id,`Chọn`, so_ho_so 'Số hồ sơ',ten_san_pham_vn 'Tên sản phẩm',
        ky_hieu 'Ký hiệu',cap_gcn 'Cấp GCN',cap_tbp 'Cấp TBP',
        ma_i 'Mã I',
        loaihinh_cnhq 'Mã S',
        ma_nhom_san_pham_ppp 'Mã PPP', 
        ma_nguon_goc_tl 'Mã TL',
        so_gcn 'Số GCN',ngay_het_han_gcn 'Ngày hết hạn',idpheduyet 'ID Phê duyệt'
        FROM tblcnhq WHERE so_ho_so='{sohoso}' AND trang_thai='{trang_thai_hs}'"

        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1)
        dt1 = New DataTable()
        adapter1.Fill(dt1)
        If dt1.Rows.Count > 0 Then
            Dim ma_i As String = dt1.Rows(0).Item("Mã I").ToString

            Dim ngay_het_han_gcn As String = dt1.Rows(0).Item("Ngày hết hạn").ToString

            GridControl1.DataSource = dt1
            FormatGrid(GridView1, False, False)
            With GridView1
                .Columns(0).Visible = False
                .Columns(2).Visible = False
                .Columns(3).Visible = False
                .BestFitColumns()
                lblCombo.Text = hinhthucCombo
                If hinhthucCombo = "Combo toàn phần" Then
                    lblCombo.Text = "Combo toàn phần, không thu thêm phí"
                End If
            End With
        End If
    End Sub

    Private Sub btChuyenTDTT_Click(sender As Object, e As EventArgs) Handles btChuyenTDTT.Click
        NeedReload = MyUpdateData($"UPDATE tblcnhq SET time_gui_tdtt=NOW(),trang_thai='Chờ thẩm định tập trung',dadoc = 0 WHERE so_ho_so='{sohoso}' AND idpheduyet='{idpheduyet}';
                            Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) SELECT id,so_ho_so,'Chuyển thẩm định tập trung','{hoten}' 
                            FROM tblcnhq WHERE so_ho_so='{sohoso}' AND idpheduyet='{idpheduyet}'")
        Me.Close()
    End Sub

    Private Sub btReject_Click(sender As Object, e As EventArgs) Handles btReject.Click
        If txtLyDo.Text = "" Then
            MsgBox("Bạn phải nhập lý do không phê duyệt!", vbInformation)
            Exit Sub
        End If
        Dim sql As String = $"UPDATE tblcnhq SET trang_thai='Không phê duyệt',dadoc = 0,last_edit='{hoten}' WHERE so_ho_so ='{sohoso}' AND idpheduyet='{idpheduyet}';
           Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) Select id,so_ho_so,'Không phê duyệt, lý do: {txtLyDo.Text.Replace("'", "")}','{hoten}' 
           From tblcnhq Where so_ho_so ='{sohoso}' AND idpheduyet='{idpheduyet}'"
        NeedReload = MyUpdateData(sql)
        Me.Close()
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub
End Class