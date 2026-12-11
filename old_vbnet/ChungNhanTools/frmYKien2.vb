Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Repository

Public Class frmYKien2
    Private RowClicked As Integer = 0

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False

        Dim sql As String = $"SELECT id, so_ho_so, idtn, nguoi_y_kien, y_kien, ghi_chu, DATE_FORMAT(created, '%d/%m/%Y %H:%i:%s') created FROM tblykienxl WHERE so_ho_so='{sohoso}' AND idtn={id1} AND trang_thai_xl = 1 ORDER BY id"
        Dim dt As DataTable = MyLoadDataTable(sql)

        If dt.Rows.Count > 0 Then
            bindControl(TextEdit1, dt, "id")
            bindControl(TextEdit2, dt, "idtn")
            bindControl(TextEdit3, dt, "so_ho_so")
            bindControl(TextEdit4, dt, "y_kien")
            bindControl(txtEmailHd, dt, "ghi_chu")
            bindControl(TextEdit5, dt, "nguoi_y_kien")
            GridControl1.DataSource = dt

            GridView1.FocusedRowHandle = RowClicked

            AddRepoMemo(GridControl1, GridView1, "y_kien")
            EnableControl(False)
            cmdThem.Enabled = True And them_y_kien
            cmdSua.Enabled = False And sua_y_kien
            cmdXoa.Enabled = True And xoa_y_kien
            cmdLuu.Enabled = False
        Else
            cmdThem_Click(Nothing, Nothing)
        End If
        If txtEmailHd.Text.Trim = "" Then
            Dim emailhoadon As String = MyGetOneValue($"SELECT email_nhan_hoa_don FROM tblcnhq WHERE id={id1}").ToString
            txtEmailHd.Text = emailhoadon
        End If
    End Sub

    Private Sub GridView1_Click(sender As Object, e As EventArgs) Handles GridView1.Click
        cmdThem.Enabled = True And them_y_kien
        cmdSua.Enabled = False And sua_y_kien
        cmdXoa.Enabled = True And xoa_y_kien
        cmdLuu.Enabled = False

        EnableControl(False)
        If Them = True Then
            Them = False
            TimerLoad.Enabled = True
        End If
    End Sub

    Private Sub GridLookUpEdit_Enter(ByVal sender As Object, ByVal e As EventArgs)
        BeginInvoke(New MethodInvoker(Sub() CType(sender, GridLookUpEdit).ShowPopup()))
    End Sub

    Private Sub ComboBoxEdit_Enter(ByVal sender As Object, ByVal e As EventArgs)
        BeginInvoke(New MethodInvoker(Sub() CType(sender, ComboBoxEdit).ShowPopup()))
    End Sub

    Private Sub EnableControl(b As Boolean)
        TextEdit1.Enabled = False
        TextEdit2.Enabled = b
        TextEdit3.Enabled = b
        TextEdit4.Enabled = b
        TextEdit5.Enabled = b
        txtEmailHd.Enabled = b
    End Sub

    Private Sub TextEdit4_KeyPress(sender As Object, e As KeyPressEventArgs) 'Handles TextEdit4.KeyPress
        If e.KeyChar = Chr(13) Then
            cmdLuu_Click(Nothing, Nothing)
        End If
    End Sub

    Private Sub cmdThem_Click(sender As Object, e As EventArgs) Handles cmdThem.Click
        cmdThem.Enabled = False And them_y_kien
        cmdSua.Enabled = False And sua_y_kien
        cmdXoa.Enabled = False And xoa_y_kien
        cmdLuu.Enabled = True
        Them = True
        EnableControl(True)
        TextEdit1.Text = ""
        TextEdit2.Text = id1.ToString : TextEdit2.Enabled = False
        TextEdit3.Text = sohoso : TextEdit3.Enabled = False
        TextEdit5.Text = hoten : TextEdit5.Enabled = False
        TextEdit4.Text = $"Số hồ sơ: {sohoso}, ký hiệu: {kyhieu}"
        TextEdit4.Focus()
    End Sub

    Private Sub cmdSua_Click(sender As Object, e As EventArgs) Handles cmdSua.Click
        cmdThem.Enabled = False And them_y_kien
        cmdSua.Enabled = False And sua_y_kien
        cmdXoa.Enabled = False And xoa_y_kien
        cmdLuu.Enabled = True
        Them = False
        EnableControl(True)
        TextEdit4.Focus()
    End Sub

    Private Sub cmdXoa_Click(sender As Object, e As EventArgs) Handles cmdXoa.Click
        If MsgBox("Xác nhận xóa ý kiến xử lý '" & TextEdit4.Text & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
            MyUpdateData("Delete from tblykienxl where id='" & X2NhayDon(TextEdit1.Text) & "'")
            savelog($"Xóa ý kiến {X2NhayDon(TextEdit4.Text)} của HS {TextEdit3.Text}", "Ý kiến 2")
            If GridView1.RowCount = 1 Then GridControl1.DataSource = Nothing
            TimerLoad.Enabled = True
            cmdThem.Enabled = True And them_y_kien
            cmdSua.Enabled = False And sua_y_kien
            cmdXoa.Enabled = True And xoa_y_kien
            cmdLuu.Enabled = False
        End If
    End Sub

    Private Sub cmdLuu_Click(sender As Object, e As EventArgs) Handles cmdLuu.Click
        cmdLuu.Enabled = False
        Try
            If Them = True Then
                If Trim(TextEdit4.Text) <> "" Then
                    Dim sql As String = $"Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien,ghi_chu,trang_thai_xl) 
                    values('{TextEdit2.Text}','{TextEdit3.Text}','{TextEdit4.Text}','{TextEdit5.Text}','{txtEmailHd.Text}',1)"
                    'Debug.Print(sql)
                    MyUpdateData(sql)
                Else
                    TextEdit4.Focus()
                    Exit Sub
                End If
                If ckcSendEmail.Checked = True Then
                    bSendMail = True
                    SendEmail()
                End If
            Else
                MyUpdateData($"Update tblykienxl Set y_kien='{TextEdit4.Text}',ghi_chu='{txtEmailHd.Text}' Where id='{TextEdit1.Text}'")
            End If
            NeedReload = True
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error")
        End Try
        TimerLoad.Enabled = True
        GridView1.FocusedRowHandle = RowClicked
        cmdThem.Enabled = True And them_y_kien
        cmdSua.Enabled = False And sua_y_kien
        cmdXoa.Enabled = False And xoa_y_kien
        cmdLuu.Enabled = False
        EnableControl(False)
    End Sub

    Private Sub SendEmail()
        Dim dt As DataTable = MyLoadDataTable($"SELECT qrcode,ky_hieu,email_nhan_hoa_don FROM tblcnhq WHERE id = '{id1}'")

        Dim title As String = "Cập nhật trạng thái xử lý hồ sơ CNHQ"
        Dim borderStyle As String = """border: 1px solid silver; padding: 8px;"""
        Dim content As String = "<p>Kính gửi Quý khách hàng!</p>
                <table style=""border-collapse: collapse; width: 100%;"">
                    <tr><td style=" + borderStyle + ">Số hồ sơ</th>      <td style=" + borderStyle + ">" + sohoso + "</td></tr>
                    <tr><td style=" + borderStyle + ">Phương thức</th>      <td style=" + borderStyle + ">" + phuongthuc + "</td></tr>
                    <tr><td style=" + borderStyle + ">Ký hiệu</th><td style=" + borderStyle + ">" + dt.Rows(0).Item("ky_hieu").ToString + "</td></tr>
                    <tr><td style=" + borderStyle + ">Nội dung trao đổi</th><td style=" + borderStyle + ">" + TextEdit4.Text + "</td></tr>
                </table>
                <p>Để xem chi tiết, vui lòng quét QR Code ở phiếu tiếp nhận hồ sơ hoặc truy cập liên kết: https://hoso-cnhq.tqc.gov.vn?id=" + dt.Rows(0).Item(0).ToString + "</p>
                <p>Trân trọng!</p>
                <p>=============================</p>
                <p>TRUNG TÂM ĐO LƯỜNG CHẤT LƯỢNG VIỄN THÔNG</p>
                "
        Email_To = txtEmailHd.Text
        Email_Cc = email
        SendMail1(content, title, "TQC")

    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub

    Private Sub GridView1_RowCellClick(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellClickEventArgs) Handles GridView1.RowCellClick
        RowClicked = e.RowHandle
    End Sub

    Private Sub TextEdit4_TextChanged(sender As Object, e As EventArgs) Handles TextEdit4.TextChanged

    End Sub

    Private Sub frmYKien_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblSttKyHieu.Text = $"{stt}. {kyhieu}"
        FormatGrid(GridView1)
        them_y_kien = Convert.ToBoolean(MyGetOneValue("SELECT them_y_kien FROM tblcauhinh"))
        sua_y_kien = Convert.ToBoolean(MyGetOneValue("SELECT sua_y_kien FROM tblcauhinh"))
        xoa_y_kien = Convert.ToBoolean(MyGetOneValue("SELECT xoa_y_kien FROM tblcauhinh"))
        cmdThem.Enabled = them_y_kien
        cmdSua.Enabled = sua_y_kien
        cmdXoa.Enabled = xoa_y_kien

    End Sub

    Private Sub BtStop_Click(sender As Object, e As EventArgs) Handles BtStop.Click
        If MsgBox($"Xác nhận dừng xử lý hồ sơ {sohoso} này?", vbYesNo) = MsgBoxResult.Yes Then
            Try
                Dim dt As DataTable = MyLoadDataTable($"SELECT id FROM tblcnhq WHERE so_ho_so='{sohoso}'")
                If dt.Rows.Count > 0 Then
                    If Trim(TextEdit4.Text) <> "" Then
                        For i As Integer = 0 To dt.Rows.Count - 1
                            Dim id As String = dt.Rows(i).Item("id").ToString
                            Dim sql As String = $"Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien,ghi_chu,trang_thai_xl) 
                            values('{id}','{TextEdit3.Text}','{TextEdit4.Text}','{TextEdit5.Text}','{txtEmailHd.Text}',1);
                            UPDATE tblcnhq SET trang_thai= 'Dừng xử lý' WHERE so_ho_so='{sohoso}'"
                            Debug.Print(sql)
                            MyUpdateData(sql)
                        Next
                    Else
                        TextEdit4.Focus()
                        Exit Sub
                    End If
                    If ckcSendEmail.Checked = True Then
                        bSendMail = True
                        SendEmail()
                    End If
                    NeedReload = True

                End If

            Catch ex As Exception
                MessageBox.Show(ex.Message, "Error")
            End Try
        End If
    End Sub
End Class