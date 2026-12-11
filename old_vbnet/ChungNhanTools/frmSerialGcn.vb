Public Class frmSerialGcn

    Private Sub frmSerialGcn_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        FormatGrid(GridView1)
        btUpdateSerial.Enabled = quyenseri
        GC1.Enabled = quyenseri
    End Sub

    Private Sub Del1_Click(sender As Object, e As EventArgs) Handles btDel1.Click
        If MsgBox("Xác nhận xóa toàn bộ Serial phôi GCN chưa sử dụng khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
            MyUpdateData("DELETE FROM tblserialgcn WHERE da_su_dung=0")
            TimerLoad.Enabled = True
        End If
    End Sub

    Private Sub btExit_Click(sender As Object, e As EventArgs)
        Me.Close()
    End Sub

    Private Sub btTaoSerial_Click(sender As Object, e As EventArgs) Handles btTaoSerial.Click
        btTaoSerial.Enabled = False
        Dim sobatdau As Integer = CInt(TextEdit2.Text)
        Dim soluong As Integer = CInt(TextEdit3.Text)
        Dim sql As String = "INSERT INTO tblserialgcn(so_serial_phoi_gcn) VALUES"
        For i As Integer = 0 To soluong - 1
            Dim serialnumber As String = $"{TextEdit1.Text}{(sobatdau + i):0000000}"
            If i = 0 Then
                sql += $"('{serialnumber}')"
            Else
                sql += $",('{serialnumber}')"
            End If
        Next
        MyUpdateData(sql)
        TimerLoad.Enabled = True
    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Dim sql As String = "SELECT id 'ID', so_serial_phoi_gcn 'Serial phôi GCN', created 'Ngày tạo',da_su_dung 'Đã sử dụng' FROM tblserialgcn WHERE da_su_dung=0 ORDER BY so_serial_phoi_gcn"
        Dim dt As DataTable = MyLoadDataTable(sql)
        GridControl1.DataSource = dt
        bindControl(txtSerial, dt, "Serial phôi GCN")
        'MyDataTableToCombobox(cbGcn, $"SELECT so_gcn FROM tblcnhq WHERE so_ho_so='{sohoso}' AND so_serial_phoi_gcn IS NULL")
        Dim dtgcn As DataTable = MyLoadDataTable("SELECT so_gcn,ngay_cap_gcn FROM tblcnhq WHERE so_serial_phoi_gcn IS NULL AND LEFT(so_gcn,1) IN('A','B','C') AND ngay_cap_gcn IS NOT NULL ORDER BY so_gcn")
        FormatSearchLookUpEdit(cbGcn, dtgcn, "so_gcn", "so_gcn")

        sql = "SELECT MAX(CAST(RIGHT(so_serial_phoi_gcn,7) AS UNSIGNED)) AS max_number FROM tblserialgcn"
        TextEdit2.Text = (CInt(MyGetOneValue(sql,, True)) + 1).ToString
    End Sub

    Private Sub btUpdateSerial_Click(sender As Object, e As EventArgs) Handles btUpdateSerial.Click
        If cbGcn.Text <> "" Then
            If cbGcn.Text.Substring(0, 1) = "A" OrElse cbGcn.Text.Substring(0, 1) = "B" OrElse cbGcn.Text.Substring(0, 1) = "C" Then
                MyUpdateData($"UPDATE tblcnhq SET so_serial_phoi_gcn ='{txtSerial.Text}' WHERE so_gcn ='{cbGcn.Text}'; UPDATE tblserialgcn SET da_su_dung=1 WHERE so_serial_phoi_gcn ='{txtSerial.Text}'")
                TimerLoad.Enabled = True
            Else
                MsgBox("Số GCN này không đúng!", vbInformation)
            End If
        End If
    End Sub

    Private Sub cbGcn_SelectedIndexChanged(sender As Object, e As EventArgs)
        If cbGcn.Text <> "" Then
            btUpdateSerial.Enabled = True
            btUpdateSerial.Text = $"Gán serial cho phôi GCN số: {cbGcn.Text}"
        Else
            btUpdateSerial.Enabled = False
        End If
    End Sub
End Class