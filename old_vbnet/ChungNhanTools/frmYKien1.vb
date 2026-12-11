Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Repository

Public Class frmYKien1
    Private RowClicked As Integer = 0

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        lblSttKyHieu.Text = $"{stt}. {kyhieu}"
        Dim sql As String = $"SELECT id, so_ho_so, idtn, nguoi_y_kien, y_kien, ghi_chu, DATE_FORMAT(created, '%d/%m/%Y %H:%i:%s') created FROM tblykienxl WHERE so_ho_so='{sohoso}' AND idtn={id1} AND trang_thai_xl = 0 ORDER BY id"
        Dim dt As DataTable = MyLoadDataTable(sql)

        If dt.Rows.Count > 0 Then
            bindControl(TextEdit1, dt, "id")
            bindControl(TextEdit2, dt, "idtn")
            bindControl(TextEdit3, dt, "so_ho_so")
            bindControl(TextEdit5, dt, "nguoi_y_kien")
            bindControl(lblYKien1, dt, "y_kien")
            GridControl1.DataSource = dt

            GridView1.FocusedRowHandle = RowClicked

            AddRepoMemo(GridControl1, GridView1, "y_kien")
            AddRepoMemo(GridControl1, GridView1, "ghi_chu")
            EnableControl(False)
            cmdThem.Enabled = True And them_y_kien
            cmdSua.Enabled = False And sua_y_kien
            cmdXoa.Enabled = True And xoa_y_kien
        Else
            cmdThem_Click(Nothing, Nothing)
        End If
    End Sub

    Private Sub GridView1_Click(sender As Object, e As EventArgs) Handles GridView1.Click
        If sua_y_kien = True Then
            cmdThem.Enabled = True And them_y_kien
            cmdSua.Enabled = False And sua_y_kien
            cmdXoa.Enabled = True And xoa_y_kien

            EnableControl(False)
            If Them = True Then
                Them = False
                TimerLoad.Enabled = True
            End If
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
        'TextEdit4.Enabled = b
        TextEdit5.Enabled = b
        'TextEdit6.Enabled = b
    End Sub

    Private Sub cmdThem_Click(sender As Object, e As EventArgs) Handles cmdThem.Click
        cmdThem.Enabled = False And them_y_kien
        cmdSua.Enabled = False And sua_y_kien
        cmdXoa.Enabled = False And xoa_y_kien
        Them = True
        cmdLuu.Enabled = True
        EnableControl(True)
        TextEdit1.Text = ""
        TextEdit2.Text = id1.ToString : TextEdit2.Enabled = False
        TextEdit3.Text = sohoso : TextEdit3.Enabled = False
        TextEdit5.Text = hoten : TextEdit5.Enabled = False
        Dim dt As DataTable = MyLoadDataTable($"SELECT id,stt,ky_hieu, null y_kien FROM tblcnhq WHERE so_ho_so='{sohoso}'")
        GridControl2.DataSource = dt
        AddRepoMemo(GridControl2, GridView2, "y_kien")
        AddRepoMemo(GridControl2, GridView2, "ghi_chu")
    End Sub

    Private Sub cmdSua_Click(sender As Object, e As EventArgs) Handles cmdSua.Click
        cmdThem.Enabled = False And them_y_kien
        cmdSua.Enabled = False And sua_y_kien
        cmdXoa.Enabled = False And xoa_y_kien
        Them = False
        EnableControl(True)
        'TextEdit4.Focus()
    End Sub

    Private Sub cmdXoa_Click(sender As Object, e As EventArgs) Handles cmdXoa.Click
        If MsgBox("Xác nhận xóa ý kiến xử lý '" & X2NhayDon(lblYKien1.Text) & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
            MyUpdateData("Delete from tblykienxl where id='" & TextEdit1.Text & "'")
            savelog($"Xóa ý kiến {X2NhayDon(lblYKien1.Text)} của HS {TextEdit3.Text}")
            If GridView1.RowCount = 1 Then GridControl1.DataSource = Nothing
            TimerLoad.Enabled = True
            cmdThem.Enabled = True And them_y_kien
            cmdSua.Enabled = False And sua_y_kien
            cmdXoa.Enabled = False And xoa_y_kien
        End If
    End Sub

    Private Sub cmdLuu_Click(sender As Object, e As EventArgs) Handles cmdLuu.Click
        Dim email_nxl As String = MyGetOneValue($"SELECT email_nxl FROM tblcnhq WHERE so_ho_so='{TextEdit3.Text}'").ToString
        Dim email_ntd As String = MyGetOneValue($"SELECT email_ntd FROM tblcnhq WHERE so_ho_so='{TextEdit3.Text}'").ToString
        cmdLuu.Enabled = False
        Try
            For i As Integer = 0 To GridView2.DataRowCount - 1
                With GridView2
                    Dim id As String = $"{ .GetRowCellValue(i, "id")}"
                    Dim ky_hieu As String = $"{ .GetRowCellValue(i, "ky_hieu")}"
                    Dim y_kien As String = $"{ .GetRowCellValue(i, "y_kien")}".Trim
                    Dim ghi_chu As String = $"{ .GetRowCellValue(i, "ghi_chu")}".Trim
                    If Them = True Then
                        If y_kien <> "" Then
                            MyUpdateData($"Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien,ghi_chu,trang_thai_xl) 
                            values('{id}','{TextEdit3.Text}','{y_kien}','{hoten}','{ghi_chu}',0)")
                        End If
                    Else
                        MyUpdateData($"Update tblykienxl Set y_kien='{y_kien}',ghi_chu='{ghi_chu}' Where id='{id}'")
                    End If
                End With
            Next
            If email <> email_nxl AndAlso email <> email_ntd Then
                Email_To = email_nxl
                Email_Cc = $"{email};{email_ntd}"
                SendMailThongBaoYKienMoi(TextEdit3.Text, "Truy cập hồ sơ để xem thông tin chi tiết", hoten)
            End If
            GridControl2.DataSource = Nothing
            NeedReload = True
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error")
        End Try
        TimerLoad.Enabled = True
        GridView1.FocusedRowHandle = RowClicked
        cmdThem.Enabled = True And them_y_kien
        cmdSua.Enabled = False And sua_y_kien
        cmdXoa.Enabled = False And xoa_y_kien
        cmdLuu.Enabled = True
        EnableControl(False)
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub

    Private Sub GridView2_RowCellClick(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellClickEventArgs) Handles GridView2.RowCellClick
        'RowClicked = e.RowHandle
        If e.Column.FieldName = "ky_hieu" Then
            id1 = CInt(GridView2.GetFocusedRowCellValue("id").ToString)
            stt = GridView2.GetFocusedRowCellValue("stt").ToString
            TimerLoad.Enabled = True
        End If
    End Sub

    Private Sub TextEdit4_TextChanged(sender As Object, e As EventArgs)

    End Sub

    Private Sub frmYKien_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        FormatGrid(GridView1)
        them_y_kien = Convert.ToBoolean(MyGetOneValue("SELECT them_y_kien FROM tblcauhinh"))
        sua_y_kien = Convert.ToBoolean(MyGetOneValue("SELECT sua_y_kien FROM tblcauhinh"))
        xoa_y_kien = Convert.ToBoolean(MyGetOneValue("SELECT xoa_y_kien FROM tblcauhinh"))
        cmdThem.Enabled = them_y_kien
        cmdSua.Enabled = sua_y_kien
        cmdXoa.Enabled = xoa_y_kien
    End Sub

    Private Sub TextEdit5_EditValueChanged(sender As Object, e As EventArgs) Handles TextEdit5.EditValueChanged
        If hoten <> TextEdit5.Text Then
            cmdXoa.Enabled = False
        Else
            cmdXoa.Enabled = xoa_y_kien
        End If
    End Sub
End Class