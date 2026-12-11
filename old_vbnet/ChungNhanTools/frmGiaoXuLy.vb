Imports DevExpress.XtraEditors.Controls

Public Class frmGiaoXuLy
    Private GroupBy1 As String = "a.hoten, b.phuong_thuc_chung_nhan"
    Private CoPt As String = "b.phuong_thuc_chung_nhan AS 'PT',"

    Private Sub GiaoXuLy_Load(sender As Object, e As EventArgs) Handles MyBase.Load

    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Dim phamvi As String = abc
        If phamvi = "" Then phamvi = $"'{ma_i}'"
        Dim dk1 As String = $"ma_i IN ({phamvi})"
        Dim dk2 As String = $"ma_i NOT IN ({phamvi})"
        Dim hotenNotIn As String = "hoten NOT IN('NXL. TEST','NTĐ. TEST','Vũ Trọng Thinh')"
        Dim sqlNxl As String = $"SELECT hoten 'Họ và tên',email 'Địa chỉ email',ma_i 'Mã I' from tblcanbo WHERE {dk1} AND {hotenNotIn} AND quyenxl =1 AND trangthai='Enable' ORDER BY hoten"
        Dim sqlNtd As String = $"SELECT hoten 'Họ và tên',email 'Địa chỉ email',ma_i 'Mã I' from tblcanbo WHERE {dk1} AND {hotenNotIn} AND quyentd =1 AND trangthai='Enable' ORDER BY hoten"
        'MyDataTableToCombobox(cbNguoixuly, $"SELECT hoten from tblcanbo WHERE {dk1} AND {hotenNotIn} AND quyenxl =1 AND trangthai='Enable' ORDER BY hoten")
        'MyDataTableToCombobox(cbemailnxl, $"SELECT email from tblcanbo WHERE {dk1} AND {hotenNotIn} AND quyenxl =1 AND trangthai='Enable' ORDER BY hoten")
        'MyDataTableToCombobox(CbNtd1, $"SELECT hoten from tblcanbo WHERE {dk1} AND {hotenNotIn} AND quyentd =1 AND trangthai='Enable' ORDER BY hoten")
        'MyDataTableToCombobox(CbEmailNtd1, $"SELECT email from tblcanbo WHERE {dk1} AND {hotenNotIn} AND quyentd =1 AND trangthai='Enable' ORDER BY hoten")

        'MyDataTableToCombobox(CbNtd2, $"SELECT hoten from tblcanbo WHERE {dk2} AND {hotenNotIn} AND quyentd =1 AND trangthai='Enable' ORDER BY hoten")
        'MyDataTableToCombobox(CbEmailNtd2, $"SELECT email from tblcanbo WHERE {dk2} AND {hotenNotIn} AND quyentd =1 AND trangthai='Enable' ORDER BY hoten")

        FormatSearchLookUpEdit(SluNxl, MyLoadDataTable(sqlNxl), "Họ và tên", "Họ và tên")
        FormatSearchLookUpEdit(SluNtd, MyLoadDataTable(sqlNtd), "Họ và tên", "Họ và tên")

        txtSohs.Text = $"Số hồ sơ: {sohoso}, phương thức {phuongthuc}"
        cbEmailNguoiGv.Properties.Items.Add(email)
        cbEmailNguoiGv.Text = email
        'Dim dtxl As DataTable = MyLoadDataTable($"SELECT nguoi_xu_ly 'Người xử lý',phuong_thuc_chung_nhan 'PT',COUNT(DISTINCT so_ho_so) 'Tổng HS đang xử lý', COUNT(*) 'Tổng SP đang xử lý' FROM tblcnhq WHERE ngay_cap_gcn IS NULL AND ma_i='{ma_i}' GROUP BY nguoi_xu_ly,phuong_thuc_chung_nhan ORDER BY COUNT(b.so_ho_so)")
        Dim sqlxl As String = $"SELECT 
            a.hoten AS 'Người xử lý',
            {CoPt}
            COUNT(DISTINCT b.so_ho_so) AS 'Tổng HS',
            COUNT(b.id) AS 'Tổng SP'
        FROM tblcanbo a
        LEFT JOIN tblcnhq b 
            ON a.hoten = b.nguoi_xu_ly 
            AND (b.ngay_cap_gcn IS NULL AND b.trang_thai IN ('Chờ xử lý','Đang xử lý','Chờ thẩm định','Đang thẩm định','Thẩm định nhất trí','Thẩm định chưa nhất trí')) AND b.{dk1}
        WHERE a.{dk1} AND a.quyenxl=1 AND a.{hotenNotIn}
        GROUP BY {GroupBy1} ORDER BY `Tổng HS` DESC;"
        Debug.Print(sqlxl)
        Dim dtxl As DataTable = MyLoadDataTable(sqlxl)
        GridControl1.DataSource = dtxl
        FormatGrid(GridView1,, False)
        GridView1.Columns(1).Width = 40 : GridView1.Columns(1).OptionsColumn.FixedWidth = True
        'Dim dttd As DataTable = MyLoadDataTable($"SELECT nguoi_tham_dinh 'Người thẩm định',phuong_thuc_chung_nhan 'PT',COUNT(DISTINCT so_ho_so) 'Tổng HS đang thẩm định', COUNT(*) 'Tổng SP đang thẩm định' FROM tblcnhq WHERE ngay_cap_gcn IS NULL AND ma_i='{ma_i}' GROUP BY nguoi_xu_ly,phuong_thuc_chung_nhan ORDER BY COUNT(*)")
        Dim sqltd As String = $"SELECT 
            a.hoten AS 'Người thẩm định',
            {CoPt}
            COUNT(DISTINCT b.so_ho_so) AS 'Tổng HS',
            COUNT(b.id) AS 'Tổng SP'
        FROM tblcanbo a
        LEFT JOIN tblcnhq b 
            ON a.hoten = b.nguoi_tham_dinh AND a.ma_i=b.ma_i AND b.trang_thai IN ('Chờ xử lý','Đang xử lý','Chờ thẩm định','Đang thẩm định') AND b.{dk1}
        WHERE a.{dk1} AND a.quyentd=1 AND a.{hotenNotIn} 
        GROUP BY {GroupBy1} ORDER BY `Tổng HS` DESC;"

        Dim dttd As DataTable = MyLoadDataTable(sqltd)
        GridControl2.DataSource = dttd
        FormatGrid(GridView2,, False)
        'GridView2.Columns(1).Width = 40 : GridView2.Columns(1).OptionsColumn.FixedWidth = True
        GridView1.PopulateColumns()
        GridView2.PopulateColumns()
        GridView1.BestFitColumns()
        GridView2.BestFitColumns()
        Dim dt1 As DataTable = MyLoadDataTable($"SELECT nguoi_xu_ly,nguoi_tham_dinh,email_nxl,email_ntd,ngaygiaoxuly,deadline,ma_i FROM tblcnhq WHERE so_ho_so='{sohoso}' AND nguoi_xu_ly IS NOT NULL")
        'MsgBox(dt1.Rows.Count)
        If dt1.Rows.Count > 0 Then
            bindControl(SluNxl, dt1, "nguoi_xu_ly")
            bindControl(SluNtd, dt1, "nguoi_tham_dinh")
            bindControl(cbemailnxl, dt1, "email_nxl")
            bindControl(CbEmailNtd1, dt1, "email_ntd")
            bindControl(dateNgayGiao, dt1, "ngaygiaoxuly")
            bindControl(dateDateline, dt1, "deadline")
            bindControl(LblMaINxl, dt1, "ma_i")
        Else
            Dim nxl As String = dtxl.Rows(0).Item(0).ToString
            Dim ntd As String = dttd.Rows(0).Item(0).ToString

            If ntd = nxl AndAlso nxl <> "" Then
                'ntd = dttd.Rows(1).Item(0).ToString
            End If
            'SluNxl.EditValue = nxl
            'SluNtd.EditValue = ntd
        End If
        If dateNgayGiao.Text = "" Then
            dateNgayGiao.DateTime = Now
            dateDateline.DateTime = DeadLineCal(Now)
        End If
    End Sub
    Private Sub btGiaoXuLy_Click(sender As Object, e As EventArgs) Handles btGiaoXuLy.Click

        If dateNgayGiao.Text.Trim = "" Then
            MsgBox("Bạn chưa nhập ngày giao việc", vbExclamation)
            Exit Sub
        End If

        If dateNgayGiao.DateTime.Date = dateDateline.DateTime.Date Then
            MsgBox("Ngày giao việc trùng ngày Deadline", vbExclamation)
            Exit Sub
        End If

        If SluNxl.Text = SluNtd.Text Then
            MsgBox("Người xử lý và Người thẩm định không được giống nhau!", vbExclamation)
            Exit Sub
        End If
        Select Case LblMaINxl.Text.ToUpper
            Case "A", "B", "C"
            Case Else
                MsgBox($"Mã i ({LblMaINxl.Text}) không phải là (A,B,C), kiểm tra lại!", vbExclamation)
                Exit Sub
        End Select

        bSendMail = ckcEmail.Checked
        btGiaoXuLy.Enabled = False
        Cursor = Cursors.WaitCursor
        Dim danhxung1 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{SluNxl.Text}'").ToString
        Dim danhxung2 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{SluNtd.Text}'").ToString

        danhxung1 = IIf(danhxung1 = "Nam", "anh", "chị").ToString
        danhxung2 = IIf(danhxung2 = "Nam", "anh", "chị").ToString

        Dim sql As String = $"UPDATE tblcnhq SET trang_thai='Chờ xử lý',nguoigiao='{hoten}',nguoi_xu_ly='{SluNxl.Text}',
        nguoi_tham_dinh='{SluNtd.Text}',email_nxl='{cbemailnxl.Text}',email_ntd='{CbEmailNtd1.Text}',ngaygiaoxuly='{dateNgayGiao.DateTime:yyyy-MM-dd}',
        deadline='{dateDateline.DateTime:yyyy-MM-dd}' ,ma_i='{LblMaINxl.Text}'
        WHERE so_ho_so='{sohoso}';
        Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) SELECT id,so_ho_so,'Phân công {danhxung1} {SluNxl.Text} xử lý, {danhxung2} {SluNtd.Text} thẩm định','{hoten}' FROM tblcnhq WHERE so_ho_so='{sohoso}'"
        'If CbNtd2.Text.Trim <> "" Then
        'Dim danhxung3 As String = MyGetOneValue($"SELECT gioitinh FROM tblcanbo WHERE hoten='{CbNtd2.Text}'").ToString
        'danhxung3 = IIf(danhxung3 = "Nam", "anh", "chị").ToString
        'sql = $"UPDATE tblcnhq SET trang_thai='Chờ xử lý',nguoigiao='{hoten}',nguoi_xu_ly='{cbNguoixuly.Text}',
        'nguoi_tham_dinh ='{CbNtd1.Text}',nguoi_tham_dinh_2 ='{CbNtd2.Text}',email_nxl='{cbemailnxl.Text}',email_ntd='{CbEmailNtd1.Text}',
        'ngaygiaoxuly ='{dateNgayGiao.DateTime:yyyy-MM-dd}',deadline='{dateDateline.DateTime:yyyy-MM-dd}' 
        'WHERE so_ho_so='{sohoso}';
        'Insert Into tblykienxl(idtn, so_ho_so, y_kien, nguoi_y_kien) SELECT id,so_ho_so,'Phân công {danhxung1} {cbNguoixuly.Text} xử lý, 
        '{danhxung2} {CbNtd1.Text} thẩm định bước 1, {danhxung3} {CbNtd1.Text} thẩm định bước 2','{hoten}' FROM tblcnhq WHERE so_ho_so='{sohoso}'"
        'End If

        If MyUpdateData(sql) = False Then
            MsgBox("Giao xử lý, thẩm định không thành công!", vbExclamation)
            Cursor = Cursors.Arrow
            Me.Close()
        Else
            savelog("Giao xử lý, thẩm định thành công", "CNHQ")
            Dim title As String = "Giao xử lý, thẩm định hồ sơ CNHQ"
            Dim borderStyle As String = """border: 1px solid grey; padding: 8px;"""
            Dim content As String = "
                <table style=""border-collapse: collapse; width: 100%;"">
                    <tr><td style=" + borderStyle + ">Số hồ sơ</th>      <td style=" + borderStyle + ">" + sohoso + "</td></tr>
                    <tr><td style=" + borderStyle + ">Phương thức</th>      <td style=" + borderStyle + ">" + phuongthuc + "</td></tr>
                    <tr><td style=" + borderStyle + ">Người xử lý</th>      <td style=" + borderStyle + ">" + SluNxl.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Người thẩm định</th>  <td style=" + borderStyle + ">" + SluNtd.Text + "</td></tr>
                    <tr><td style=" + borderStyle + ">Ngày giao việc</td>   <td style=" + borderStyle + ">" + $"{dateNgayGiao.DateTime:dd/MM/yyyy}" + "</td></tr>
                </table>"
            Email_To = cbemailnxl.Text
            Email_Cc = CbEmailNtd1.Text + ";" + email
            bSendMail = ckcEmail.Checked
            SendMail1(content, title, hoten)

            frmMain.tmLoad.Enabled = True
            Cursor = Cursors.Arrow
            Me.Close()
        End If
    End Sub

    Private Sub dateNgayGiao_EditValueChanged(sender As Object, e As EventArgs) Handles dateNgayGiao.EditValueChanged
        Dim holidays As New HashSet(Of Date) From {#4/30/2026#, #5/1/2026#, #9/2/2026#}
        Dim songay As Integer
        Dim receiveDate As DateTime = dateNgayGiao.DateTime ' #4/27/2026#
        Select Case phuongthuc
            Case "1"
                songay = 7
            Case "5", "7"
                songay = 15
        End Select
        Dim deadline As DateTime = CalculateDeadline(receiveDate, songay, holidays)

        dateDateline.DateTime = deadline
    End Sub

    Private Sub RadioButton1_CheckedChanged(sender As Object, e As EventArgs) Handles RadioButton1.CheckedChanged
        GroupBy1 = "a.hoten, b.phuong_thuc_chung_nhan"
        CoPt = "b.phuong_thuc_chung_nhan AS 'PT',"
        TimerLoad.Enabled = True
    End Sub

    Private Sub RadioButton2_CheckedChanged(sender As Object, e As EventArgs) Handles RadioButton2.CheckedChanged
        GroupBy1 = "a.hoten"
        CoPt = ""
        TimerLoad.Enabled = True
    End Sub

    Private Sub SluNxl_EditValueChanged(sender As Object, e As EventArgs) Handles SluNxl.EditValueChanged
        If SluNxl.Text <> "" Then
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = SluNxl.Properties.View
            cbemailnxl.Text = Convert.ToString(view.GetFocusedRowCellValue("Địa chỉ email"))
            LblMaINxl.Text = Convert.ToString(view.GetFocusedRowCellValue("Mã I"))
        End If
    End Sub

    Private Sub SluNtd_EditValueChanged(sender As Object, e As EventArgs) Handles SluNtd.EditValueChanged
        If SluNtd.Text <> "" Then
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = SluNtd.Properties.View
            CbEmailNtd1.Text = Convert.ToString(view.GetFocusedRowCellValue("Địa chỉ email"))
        End If
    End Sub
End Class