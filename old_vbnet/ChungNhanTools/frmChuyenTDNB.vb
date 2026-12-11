Imports MySqlConnector

Public Class frmChuyenTDNB
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable
    Dim TongSp As Integer = 0
    Dim last_nnnn As Integer = 0
    Dim last_tbp As Integer = 0
    Dim so_lan_chuyen_tdnb As String = "0"

    Private Sub frmChuyenTDNB_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        MyDataTableToCombobox(cbNguoixuly, "SELECT hoten from tblcanbo ORDER BY hoten")
        MyDataTableToCombobox(cbemailnxl, "SELECT email from tblcanbo ORDER BY hoten")
        MyDataTableToCombobox(cbNguoithamdinh, "SELECT hoten from tblcanbo ORDER BY hoten")
        MyDataTableToCombobox(cbemailntd, "SELECT email from tblcanbo ORDER BY hoten")
        Dim dt1 As DataTable = MyLoadDataTable($"SELECT nguoi_xu_ly,nguoi_tham_dinh,email_nxl,email_ntd,ngaygiaoxuly,deadline FROM tblcnhq WHERE so_ho_so='{sohoso}' AND trang_thai='{trang_thai_hs}'")

        bindControl(cbNguoixuly, dt1, "nguoi_xu_ly")
        bindControl(cbNguoithamdinh, dt1, "nguoi_tham_dinh")
        bindControl(cbemailnxl, dt1, "email_nxl")
        bindControl(cbemailntd, dt1, "email_ntd")

        If hinhthucCombo = "Combo toàn phần" Then
            MyUpdateData($"UPDATE tblcnhq SET cap_tbp = 0 WHERE so_ho_so='{sohoso}' AND cap_tbp = 1")
        End If
        lblCombo.Text = hinhthucCombo
        Dim sql1 As String = $"SELECT id,`Chọn`, so_ho_so 'Số hồ sơ',ten_san_pham_vn 'Tên sản phẩm',stt STT,
        ky_hieu 'Ký hiệu',cap_gcn 'Cấp GCN',cap_tbp 'Cấp TBP',
        ma_i 'Mã I',
        loaihinh_cnhq 'Mã S',
        ma_nhom_san_pham_ppp 'Mã PPP', 
        ma_nguon_goc_tl 'Mã TL',
        so_gcn 'Số GCN',ngay_het_han_gcn 'Ngày hết hạn',idpheduyet,so_lan_chuyen_tdnb
        FROM tblcnhq WHERE so_ho_so='{sohoso}' AND trang_thai='{trang_thai_hs}'"

        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1)
        dt1 = New DataTable()
        adapter1.Fill(dt1)
        If dt1.Rows.Count > 0 Then
            Dim ma_i As String = dt1.Rows(0).Item("Mã I").ToString

            Dim ngay_het_han_gcn As String = dt1.Rows(0).Item("Ngày hết hạn").ToString
            so_lan_chuyen_tdnb = dt1.Rows(0).Item("so_lan_chuyen_tdnb").ToString
            GridControl1.DataSource = dt1
            FormatGrid(GridView1, True, False)
            With GridView1
                .Columns(0).Visible = False
                .Columns(2).Visible = False
                .Columns(3).Visible = False
                .Columns("STT").Width = 40 : .Columns("STT").OptionsColumn.FixedWidth = True : .Columns("STT").OptionsColumn.AllowEdit = False
                If quyenpd = True Then
                    .Columns("id").Width = 40 : .Columns(1).OptionsColumn.FixedWidth = True : .Columns(1).OptionsColumn.AllowEdit = False
                    .Columns(6).OptionsColumn.AllowEdit = False
                    .Columns(7).OptionsColumn.AllowEdit = False
                Else
                    .Columns(1).Width = 40 : .Columns(1).OptionsColumn.FixedWidth = True
                    .Columns(6).OptionsColumn.AllowEdit = True
                    lblCombo.Text = hinhthucCombo
                    If hinhthucCombo = "Combo toàn phần" Then
                        lblCombo.Text = "Combo toàn phần, không thu thêm phí"
                        .Columns(7).OptionsColumn.AllowEdit = False
                    Else
                        .Columns(7).OptionsColumn.AllowEdit = True
                    End If
                End If

                .Columns(5).Width = 90 : .Columns(5).OptionsColumn.FixedWidth = True : .Columns(5).OptionsColumn.AllowEdit = False
                .Columns(6).Width = 60 : .Columns(6).OptionsColumn.FixedWidth = True
                .Columns(7).Width = 60 : .Columns(7).OptionsColumn.FixedWidth = True
                .Columns("so_lan_chuyen_tdnb").Visible = False
                If CapGcn = True Then
                    .Columns("Mã I").Width = 50
                    .Columns("Mã I").OptionsColumn.FixedWidth = True
                    .Columns("Mã I").OptionsColumn.AllowEdit = False
                Else
                    .Columns("Mã I").Visible = False
                End If

                .Columns("Mã S").Width = 50 : .Columns("Mã S").OptionsColumn.FixedWidth = True : .Columns("Mã S").OptionsColumn.AllowEdit = False
                .Columns("Mã PPP").Width = 50 : .Columns("Mã PPP").OptionsColumn.FixedWidth = True : .Columns("Mã PPP").OptionsColumn.AllowEdit = False
                .Columns("Mã TL").Width = 50 : .Columns("Mã TL").OptionsColumn.FixedWidth = True : .Columns("Mã TL").OptionsColumn.AllowEdit = False
                .Columns("Số GCN").Width = 129 : .Columns("Số GCN").OptionsColumn.FixedWidth = True : .Columns("Số GCN").OptionsColumn.AllowEdit = False

            End With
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

    Private Sub btChuyenPDNB_Click(sender As Object, e As EventArgs) Handles btChuyenPDNB.Click
        TongSp = 0
        Dim idpheduyet As String
        Cursor = Cursors.WaitCursor

        Dim bOk As Boolean = False
        Dim sotbp As String
        Dim so_tbp As String = ""
        Dim id_pheduyet As String = ""
        Dim idpheduyet1 As String = $"{Now:yyyyMMdd-HHmmss}"
        Dim idpheduyet2 As String = $"{Now.AddSeconds(1):yyyyMMdd-HHmmss}"
        For i As Integer = 0 To GridView1.RowCount - 1
            Dim id As String = Convert.ToString(GridView1.GetRowCellValue(i, "id"))
            Dim chon As Boolean = Convert.ToBoolean(GridView1.GetRowCellValue(i, "Chọn"))
            Dim capgcn As Boolean = Convert.ToBoolean(GridView1.GetRowCellValue(i, "Cấp GCN"))
            Dim captbp As Boolean = Convert.ToBoolean(GridView1.GetRowCellValue(i, "Cấp TBP"))
            Dim idpheduyeti As String = GridView1.GetRowCellValue(i, "idpheduyet").ToString
            If chon = True Then
                TongSp += 1
                If capgcn = True Then
                    If idpheduyeti = "" Then
                        idpheduyet = idpheduyet1
                        id_pheduyet = idpheduyet1
                    Else
                        idpheduyet = idpheduyeti
                        id_pheduyet = idpheduyeti
                    End If

                Else
                    idpheduyet = idpheduyet2
                End If
                If captbp = True Then
                    sotbp = $"'{idpheduyet}/{Now.Year}/DT'"
                    so_tbp = $"{idpheduyet}/{Now.Year}/DT"
                Else
                    sotbp = "NULL"
                End If
                Dim sql As String = $"UPDATE tblcnhq SET cap_tbp={captbp},cap_gcn={capgcn}, trang_thai='Chờ thẩm định',dadoc = 0,`Chọn`={chon},
                    ngay_de_nghi_cap_gcn='{Now():yyyy-MM-dd}', idpheduyet='{idpheduyet}',so_thong_bao_nop_tien={sotbp},last_edit='{hoten}' 
                    WHERE id={id};
                    Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) SELECT id,so_ho_so,'{X2NhayDon(TxtYKienNxl.Text)}','{hoten}' 
                    FROM tblcnhq WHERE so_ho_so='{sohoso}' AND id='{id}'"

                bOk = MyUpdateData(sql)
                If bOk = False Then
                    MsgBox($"Chuyển thẩm định nội bộ: sản phẩm có ký hiệu '{kyhieu}' không thành công!", vbExclamation)
                End If
            End If
        Next

        If so_tbp <> "" Then
            If so_lan_chuyen_tdnb <> "0" Then
                TinhPhi(sohoso, so_tbp, "NULL", id_pheduyet, False)
            End If
        End If

        bSendMail = ckcSendEmail.Checked
        SendEmail()
        Me.Close()
        Cursor = Cursors.Arrow

        If TongSp = 0 Then
            MsgBox("Bạn chưa chọn sản phẩm nào!", vbInformation)
        Else
            If bOk = True Then
                MsgBox($"Đã chuyển thẩm định {TongSp} sản phẩm thành công! Hãy tính thông báo phí nếu khác giá trị mặc định!", vbInformation)
                Me.Close()
                'Dim frm = New frmBaoPhi
                'frm.ShowDialog()
            End If
        End If
        NeedReload = bOk
    End Sub

    Private Sub SendEmail()
        Dim title As String = IIf(nguoixuly = hoten, "Chuyển thẩm định", "Chuyển xử lý").ToString
        Dim borderStyle As String = """border: 1px solid grey; padding: 8px;"""
        Dim content As String = "
                <table style=""border-collapse: collapse; width: 100%;"">
                    <tr><td style=" + borderStyle + ">Số hồ sơ</th>      <td style=" + borderStyle + ">" + sohoso + "</td></tr>
                    <tr><td style=" + borderStyle + ">Phương thức</th>      <td style=" + borderStyle + ">" + phuongthuc + "</td></tr>
                    <tr><td style=" + borderStyle + ">Người xử lý</th>      <td style=" + borderStyle + ">" + cbNguoixuly.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Người thẩm định</th>  <td style=" + borderStyle + ">" + cbNguoithamdinh.Text + "</td></tr>
                    <tr><td style=" + borderStyle + $">{IIf(nguoixuly = hoten, "Ngày xử lý xong", "Ngày thẩm định xong")}</td>   <td style=" + borderStyle + ">" + $"{Now:dd/MM/yyyy}" + "</td></tr>
                </table>"
        Email_To = cbemailntd.Text
        Email_Cc = cbemailnxl.Text
        SendMail1(content, title, hoten)

    End Sub
End Class