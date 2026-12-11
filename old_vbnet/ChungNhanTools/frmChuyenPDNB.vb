Imports MySqlConnector

Public Class frmChuyenPDNB
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable
    Dim TongSp As Integer = 0
    Dim last_nnnn As Integer = 0
    Dim last_tbp As Integer = 0

    Private Sub frmChuyenPheDuyet_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblCombo.Text = hinhthucCombo
        Dim sql1 As String = $"SELECT id,`Chọn`, so_ho_so 'Số hồ sơ',ten_san_pham_vn 'Tên sản phẩm',
        ky_hieu 'Ký hiệu',cap_gcn 'Cấp GCN',cap_tbp 'Cấp TBP',
        ma_i 'Mã I',
        loaihinh_cnhq 'Mã S',
        ma_nhom_san_pham_ppp 'Mã PPP', 
        ma_nguon_goc_tl 'Mã TL',
        so_gcn 'Số GCN',ngay_het_han_gcn 'Ngày hết hạn'
        FROM tblcnhq WHERE so_ho_so='{sohoso}' AND trang_thai='{trang_thai_hs}'"

        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1)
        dt1 = New DataTable()
        adapter1.Fill(dt1)
        If dt1.Rows.Count > 0 Then
            GridControl1.DataSource = dt1
            FormatGrid(GridView1, False, False)
            With GridView1
                .Columns("id").Visible = False
                .Columns("Số hồ sơ").Visible = False
                .Columns("Tên sản phẩm").Width = 500
            End With
            AddRepoMemo(GridControl1, GridView1, "Tên sản phẩm")
        End If
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub

    Private Sub GridView1_RowCellStyle(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellStyleEventArgs) Handles GridView1.RowCellStyle
        If e.RowHandle < 0 Then Exit Sub

        If e.Column.OptionsColumn.AllowEdit = True Then
            e.Appearance.BackColor = Color.White
        Else
            e.Appearance.BackColor = Color.Silver
        End If
    End Sub

    Private Sub Luu()
        Try
            GridView1.PostEditor()
            GridView1.UpdateCurrentRow()

            If dt1.GetChanges() IsNot Nothing Then
                adapter1.Update(dt1)
                dt1.AcceptChanges()
                dt1.Clear()
                adapter1.Fill(dt1)
            End If

        Catch ex As Exception
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try
    End Sub

    Private Sub btChuyenPheDuyet_Click(sender As Object, e As EventArgs) Handles btChuyenPDNB.Click
        TongSp = GridView1.RowCount
        Dim bOk As Boolean
        Dim sql As String = $"UPDATE tblcnhq SET trang_thai='Chờ phê duyệt nội bộ',dadoc = 0 WHERE so_ho_so='{sohoso}' AND trang_thai='{trang_thai_hs}';
                            Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) SELECT id,so_ho_so,'Chuyển phê duyệt nội bộ','{hoten}' 
                            FROM tblcnhq WHERE so_ho_so='{sohoso}' AND trang_thai='{trang_thai_hs}'"

        bOk = MyUpdateData(sql)

        If TongSp = 0 Then
            MsgBox("Bạn chưa chọn sản phẩm nào!", vbInformation)
        Else
            If bOk = True Then
                MsgBox($"Đã chuyển phê duyệt nội bộ {TongSp} sản phẩm thành công!", vbInformation)
                Me.Close()
            End If
        End If
        NeedReload = True
    End Sub

End Class