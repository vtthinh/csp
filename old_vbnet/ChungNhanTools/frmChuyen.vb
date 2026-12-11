Imports DevExpress.XtraEditors.Controls

Public Class frmChuyen
    Private Sub frmTiepNhanUpdateTbp_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.Text = hanh_dong_chuyen
        MyDataTableToCombobox(cbNguoixuly, "SELECT hoten from tblcanbo ORDER BY hoten")
        MyDataTableToCombobox(cbemailnxl, "SELECT email from tblcanbo ORDER BY hoten")
        MyDataTableToCombobox(cbNguoithamdinh, "SELECT hoten from tblcanbo ORDER BY hoten")
        MyDataTableToCombobox(cbemailntd, "SELECT email from tblcanbo ORDER BY hoten")
        MyDataTableToCheckedCombobox(cbSanPham, $"SELECT CONCAT(stt,'. ',ky_hieu) AS ky_hieu FROM tblcnhq WHERE so_ho_so='{sohoso}' AND trang_thai='{trang_thai_hs}'",, True)
        txtSohs.Text = $"Số hồ sơ: {sohoso}, phương thức {phuongthuc}"

        Dim dt1 As DataTable = MyLoadDataTable($"SELECT nguoi_xu_ly,nguoi_tham_dinh,email_nxl,email_ntd,ngaygiaoxuly,deadline FROM tblcnhq WHERE so_ho_so='{sohoso}' AND trang_thai='{trang_thai_hs}'")

        bindControl(cbNguoixuly, dt1, "nguoi_xu_ly")
        bindControl(cbNguoithamdinh, dt1, "nguoi_tham_dinh")
        bindControl(cbemailnxl, dt1, "email_nxl")
        bindControl(cbemailntd, dt1, "email_ntd")
        If nguoixuly = hoten Then
            txtYKien.Text = "Đã xử lý xong, chuyển thẩm định"
            btTD1.Visible = False
            btTD2.Visible = False
            btToTd.Visible = True
        Else
            txtYKien.Text = "Nhất trí với nội dung đánh giá"
            btTD1.Visible = True
            btTD2.Visible = True
            btToTd.Visible = False
        End If
    End Sub

    Private Sub btChuyenThamDinh_Click(sender As Object, e As EventArgs)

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
    Private Sub cbNguoixuly_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbNguoixuly.SelectedIndexChanged

    End Sub

    Private Sub cbNguoixuly_Closed(sender As Object, e As ClosedEventArgs) Handles cbNguoixuly.Closed
        cbemailnxl.Text = cbemailnxl.Properties.Items(cbNguoixuly.SelectedIndex).ToString
    End Sub

    Private Sub cbNguoithamdinh_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbNguoithamdinh.SelectedIndexChanged

    End Sub

    Private Sub cbNguoithamdinh_Closed(sender As Object, e As ClosedEventArgs) Handles cbNguoithamdinh.Closed
        cbemailntd.Text = cbemailntd.Properties.Items(cbNguoithamdinh.SelectedIndex).ToString
    End Sub

    Private Sub btToTd_Click(sender As Object, e As EventArgs) Handles btToTd.Click

        btToTd.Enabled = False
        Cursor = Cursors.WaitCursor
        Dim danhxung1 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{cbNguoixuly.Text}'").ToString
        Dim danhxung2 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{cbNguoithamdinh.Text}'").ToString
        For i As Integer = 0 To cbSanPham.Properties.Items.Count - 1
            If cbSanPham.Properties.Items(i).CheckState = CheckState.Checked Then
                Dim kyhieu As String = cbSanPham.Properties.Items(i).ToString
                Dim stt As Integer = 1
                If Split(kyhieu, ". ").Length = 2 Then
                    stt = CInt(Split(kyhieu, ". ")(0))
                    kyhieu = Split(kyhieu, ". ")(1)
                End If
                Dim sql As String = $"UPDATE tblcnhq SET trang_thai='{hanh_dong_chuyen.Replace("Chuyển", "Chờ")}',dadoc = 0,last_edit='{hoten}' WHERE so_ho_so='{sohoso}' AND ky_hieu='{kyhieu}' and stt={stt};
                Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) SELECT id,so_ho_so,'{X2NhayDon(txtYKien.Text.Trim)}','{hoten}' 
                FROM tblcnhq WHERE so_ho_so='{sohoso}' AND ky_hieu='{kyhieu}' and stt={stt}"
                If MyUpdateData(sql) = False Then
                    MsgBox($"{hanh_dong_chuyen} sản phẩm '{kyhieu}' không thành công!", vbExclamation)
                End If
            End If
        Next
        bSendMail = ckcSendEmail.Checked
        SendEmail()
        Me.Close()
        Cursor = Cursors.Arrow
    End Sub

    Private Sub btTD1_Click(sender As Object, e As EventArgs) Handles btTD1.Click
        btToTd.Enabled = False
        Cursor = Cursors.WaitCursor
        Dim danhxung1 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{cbNguoixuly.Text}'").ToString
        Dim danhxung2 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{cbNguoithamdinh.Text}'").ToString
        For i As Integer = 0 To cbSanPham.Properties.Items.Count - 1
            If cbSanPham.Properties.Items(i).CheckState = CheckState.Checked Then
                Dim kyhieu As String = cbSanPham.Properties.Items(i).ToString
                Dim stt As Integer = 1
                If Split(kyhieu, ". ").Length = 2 Then
                    stt = CInt(Split(kyhieu, ". ")(0))
                    kyhieu = Split(kyhieu, ". ")(1)
                End If
                Dim sql As String = $"UPDATE tblcnhq SET trang_thai='Thẩm định nhất trí',dadoc = 0,last_edit='{hoten}' WHERE so_ho_so='{sohoso}' AND ky_hieu='{kyhieu}' and stt={stt};
                Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) 
                SELECT id,so_ho_so,'{X2NhayDon(txtYKien.Text.Trim)}','{hoten}' 
                FROM tblcnhq WHERE so_ho_so='{sohoso}' AND ky_hieu='{kyhieu}' and stt={stt}"
                If MyUpdateData(sql) = False Then
                    MsgBox($"{hanh_dong_chuyen} sản phẩm '{kyhieu}' không thành công!", vbExclamation)
                End If
            End If
        Next
        bSendMail = ckcSendEmail.Checked
        SendEmail()
        Me.Close()
        Cursor = Cursors.Arrow
    End Sub

    Private Sub btTD2_Click(sender As Object, e As EventArgs) Handles btTD2.Click
        btToTd.Enabled = False
        Cursor = Cursors.WaitCursor
        Dim danhxung1 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{cbNguoixuly.Text}'").ToString
        Dim danhxung2 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{cbNguoithamdinh.Text}'").ToString
        If txtYKien.Text = "Nhất trí với nội dung đánh giá" Then
            txtYKien.Text = "Chưa nhất trí với nội dung đánh giá"
        End If
        For i As Integer = 0 To cbSanPham.Properties.Items.Count - 1
            If cbSanPham.Properties.Items(i).CheckState = CheckState.Checked Then
                Dim kyhieu As String = cbSanPham.Properties.Items(i).ToString
                Dim stt As Integer = 1
                If Split(kyhieu, ". ").Length = 2 Then
                    stt = CInt(Split(kyhieu, ". ")(0))
                    kyhieu = Split(kyhieu, ". ")(1)
                End If
                Dim sql As String = $"UPDATE tblcnhq SET trang_thai='Thẩm định chưa nhất trí',dadoc = 0,last_edit='{hoten}' WHERE so_ho_so='{sohoso}' AND ky_hieu='{kyhieu}' and stt={stt};
                Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) SELECT id,so_ho_so,'{X2NhayDon(txtYKien.Text.Trim)}','{hoten}' 
                FROM tblcnhq WHERE so_ho_so='{sohoso}' AND ky_hieu='{kyhieu}' and stt={stt}"
                If MyUpdateData(sql) = False Then
                    MsgBox($"{hanh_dong_chuyen} sản phẩm '{kyhieu}' không thành công!", vbExclamation)
                End If
            End If
        Next
        bSendMail = ckcSendEmail.Checked
        SendEmail()
        Me.Close()
        Cursor = Cursors.Arrow
    End Sub

    Private Sub ckcSendEmail_CheckedChanged(sender As Object, e As EventArgs) Handles ckcSendEmail.CheckedChanged
        bSendMail = ckcSendEmail.Checked
    End Sub

    Private Sub frmChuyen_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed
        NeedReload = True
    End Sub
End Class