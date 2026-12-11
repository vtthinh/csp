Imports DevExpress.XtraEditors

Public Class frmCanbo
    Dim Them As Boolean = False
    Dim RowClicked As Integer

    Private Sub frmKhachHang_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If level = 0 Then
            btResetPass.Enabled = True
        Else
            btResetPass.Enabled = False
        End If


    End Sub

    Private Sub tmLoad_Tick(sender As Object, e As EventArgs) Handles tmLoad.Tick
        tmLoad.Enabled = False
        FormatGrid(GridView1)
        EnableControl(False)

        Dim dt As DataTable
        dt = MyLoadDataTable("Select * from tblcanbo Order by phongban,hoten")
        GridControl1.DataSource = dt
        GridView1.FocusedRowHandle = RowClicked
        MyDataTableToCombobox(cbphongban, "phongban", "tblcanbo")
        MyDataTableToCombobox(cbchucdanh, "chucdanh", "tblcanbo")

        bindControl(cbphongban, dt, "phongban")
        bindControl(cbchucdanh, dt, "chucdanh")
        bindControl(cbTrangthai, dt, "trangthai")
        bindControl(lblLevel, dt, "level")
        bindControl(txtemail, dt, "email")
        bindControl(txthoten, dt, "hoten")

        bindControl(id, dt, "id")
        bindControl(cbGioiTinh, dt, "gioitinh")
        bindControl(cbQuyenGv, dt, "quyengv")
        bindControl(cbQuyenPd, dt, "quyenpd")
        bindControl(cbQuyenTn, dt, "quyentn")
        bindControl(cbQuyenKt, dt, "quyenkt")
        bindControl(cbQuyenSp, dt, "quyensp")
        bindControl(cbQuyenXl, dt, "quyenxl")
        bindControl(cbQuyenTd, dt, "quyentd")
        bindControl(cbQuyenTDTT, dt, "quyentdtt")
    End Sub

    Private Sub GridView1_RowCellClick(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellClickEventArgs) Handles GridView1.RowCellClick
        RowClicked = e.RowHandle
        cmdThem.Enabled = True
        cmdSua.Enabled = True
        cmdXoa.Enabled = True
        cmdLuu.Enabled = False
        EnableControl(False)
        If Them = True Then
            Them = False
        End If
    End Sub

    Private Sub GridLookUpEdit_Enter(ByVal sender As Object, ByVal e As EventArgs)
        BeginInvoke(New MethodInvoker(Sub() CType(sender, GridLookUpEdit).ShowPopup()))
    End Sub

    Private Sub ComboBoxEdit_Enter(ByVal sender As Object, ByVal e As EventArgs) Handles cbphongban.Enter, cbchucdanh.Enter, cbTrangthai.Enter
        BeginInvoke(New MethodInvoker(Sub() CType(sender, ComboBoxEdit).ShowPopup()))
    End Sub

    Private Sub EnableControl(b As Boolean)
        cbphongban.Enabled = b
        cbchucdanh.Enabled = b
        cbTrangthai.Enabled = b
        txthoten.Enabled = b
        cbGioiTinh.Enabled = b
        cbQuyenGv.Enabled = b
        cbQuyenTn.Enabled = b
        cbQuyenKt.Enabled = b
        cbQuyenSp.Enabled = b
        txtemail.Enabled = b
        cbQuyenTd.Enabled = b
        cbQuyenTDTT.Enabled = b
        cbQuyenXl.Enabled = b
        cbQuyenPd.Enabled = b
    End Sub

    Private Sub TextEdit5_KeyPress(sender As Object, e As KeyPressEventArgs)
        If e.KeyChar = Chr(13) Then
            cmdLuu_Click(Nothing, Nothing)
        End If
    End Sub

    Private Sub cmdThem_Click(sender As Object, e As EventArgs) Handles cmdThem.Click
        cmdThem.Enabled = False
        cmdSua.Enabled = False
        cmdXoa.Enabled = False
        cmdLuu.Enabled = True
        Them = True
        EnableControl(True)
        txthoten.Enabled = True
        txthoten.Text = ""
        txtemail.Text = "@vnta.gov.vn"
        cbTrangthai.Text = "Enable"
        cbQuyenGv.Text = "False"
        cbQuyenTn.Text = "False"
        cbQuyenKt.Text = "False"
        cbQuyenSp.Text = "False"
        cbQuyenXl.Text = "False"
        cbQuyenTd.Text = "False"
        cbQuyenTDTT.Text = "False"
        txthoten.Focus()
    End Sub

    Private Sub cmdSua_Click(sender As Object, e As EventArgs) Handles cmdSua.Click
        If lblLevel.Text = "0" Then
            MsgBox("Bạn đang tác động đến tài khoản Admin", vbInformation)
            'Exit Sub
        End If
        cmdThem.Enabled = False
        cmdSua.Enabled = False
        cmdXoa.Enabled = False
        cmdLuu.Enabled = True
        Them = False
        EnableControl(True)
    End Sub

    Private Sub cmdXoa_Click(sender As Object, e As EventArgs) Handles cmdXoa.Click
        If lblLevel.Text = "0" Then
            MsgBox("Bạn không được phép tác động đến tài khoản Admin", vbInformation)
            Exit Sub
        End If
        If MsgBox("Xác nhận xóa cán bộ '" & txthoten.Text & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
            MyUpdateData("Delete from tblcanbo where id='" & id.Text & "'")
            savelog($"Xóa cán bộ ({txthoten.Text})", "Danh mục cán bộ")
            tmLoad.Enabled = True
            cmdThem.Enabled = True
            cmdSua.Enabled = False
            cmdXoa.Enabled = False
            cmdLuu.Enabled = False
        End If
    End Sub

    Private Sub cmdLuu_Click(sender As Object, e As EventArgs) Handles cmdLuu.Click
        Try
            Select Case cbphongban.Text.ToLower
                Case "chi nhánh miền nam"
                    ma_i = "B"
                Case "chi nhánh miền trung"
                    ma_i = "C"
                Case Else
                    ma_i = "A"
            End Select
            If Them = True Then
                If Trim(txthoten.Text) <> "" Then
                    MyUpdateData($"Insert Into tblcanbo(ma_i,hoten,gioitinh,email,password,phongban,chucdanh,trangthai,quyengv,quyentn,quyenkt,quyensp,quyenxl,quyentd,quyenpd,quyentdtt) 
                    values('{ma_i}','{txthoten.Text}','{cbGioiTinh.Text}','{txtemail.Text}',MD5('cnhq@12345'),'{cbphongban.Text}','{cbchucdanh.Text}',
                    '{cbTrangthai.Text}',{cbQuyenGv.Text},{cbQuyenTn.Text},{cbQuyenKt.Text},{cbQuyenSp.Text},{cbQuyenXl.Text},{cbQuyenTd.Text},{cbQuyenPd.Text},{cbQuyenTDTT.Text})")
                    savelog($"Thêm cán bộ ({txthoten.Text})", "Danh mục cán bộ")
                Else
                    txthoten.Focus()
                    Exit Sub
                End If
            Else
                Dim sql As String = $"Update tblcanbo Set hoten = '{txthoten.Text}',gioitinh = '{cbGioiTinh.Text}',
                email = '{txtemail.Text}',phongban = '{cbphongban.Text}',chucdanh = '{cbchucdanh.Text}',trangthai = '{cbTrangthai.Text}',
                quyengv = {cbQuyenGv.Text}, quyentn={cbQuyenTn.Text}, quyenkt={cbQuyenKt.Text}, quyensp={cbQuyenSp.Text},
                quyenxl={cbQuyenXl.Text}, quyentd={cbQuyenTd.Text}, quyentdtt={cbQuyenTDTT.Text}, quyenpd={cbQuyenPd.Text},ma_i='{ma_i}' WHERE id = {id.Text}"
                MyUpdateData(sql)
                savelog($"Sửa cán bộ ({txthoten.Text})", "Danh mục cán bộ")
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error")
        End Try
        tmLoad.Enabled = True
        GridView1.FocusedRowHandle = RowClicked
        cmdThem.Enabled = True
        cmdSua.Enabled = False
        cmdXoa.Enabled = False
        cmdLuu.Enabled = False
        EnableControl(False)
    End Sub

    Private Sub btResetPass_Click(sender As Object, e As EventArgs) Handles btResetPass.Click
        If MsgBox($"Bạn đang reset mật khẩu cho cán bộ ({txtemail.Text}), bấm Yes để thực hiện)", vbYesNo) = vbYes Then
            Dim sql As String = $"UPDATE tblcanbo SET password = MD5('cnhq@12345') WHERE email ='{txtemail.Text}'"
            If MyUpdateData(sql) = True Then
                Email_To = txtemail.Text
                Email_Cc = email
                bSendMail = True
                SendMailResetPass()
            End If
        End If
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub
End Class