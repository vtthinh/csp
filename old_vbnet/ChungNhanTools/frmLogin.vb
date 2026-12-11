Imports System.ComponentModel
Imports System.IO

Public Class frmLogin
    Private Sub frmLogin_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        'DrawLogo()
        EnsureDateTimeFormat()
        MyDataTableToCombobox(cbusername, "SELECT email FROM tblcanbo where trangthai = 'Enable' order by email")
        email = GetFromReg("username")
        If cbusername.Properties.Items.Contains(email) Then
            cbusername.Text = email
        End If
        txtpassword.Text = GetFromReg("password")
        Dim savepass As String = GetFromReg("savepass")
        If savepass = "" Then savepass = "False"
        ckcSavePass.Checked = Convert.ToBoolean(savepass)
        If loi = "" Then
            loi = ""
        End If
        lblLoi.Text = loi
    End Sub

    Private Sub btlogin_Click(sender As Object, e As EventArgs) Handles btlogin.Click
        If cbusername.Text = "" Then
            LoginSuccess = False
            lblLoi.Text = ("Chưa chọn Tên đăng nhập!")
            Exit Sub
        End If
        cbusername.Text = cbusername.Text.Replace(" ", "")
        If txtpassword.Text = "Pcn@12345" OrElse txtpassword.Text = "cnhq@12345" Then
            NeedChangePass = True
        Else
            NeedChangePass = False
        End If
        Dim a As Boolean = MyCheckDataExists($"SELECT password from tblcanbo where email = '{cbusername.Text}' and password=MD5('{txtpassword.Text}')")
        Dim b As Boolean = MyCheckDataExists($"SELECT email from tblcanbo where email = '{cbusername.Text}'")
        If a = True And b = True Then
            email = cbusername.Text
            Dim dt As DataTable = MyLoadDataTable($"SELECT * from tblcanbo where email = '{cbusername.Text}'")
            Dim emails As String() = Split(email, "@")
            abc = dt.Rows(0).Item("abc").ToString
            macb = emails(0)
            hoten = dt.Rows(0).Item("hoten").ToString
            level = CInt(dt.Rows(0).Item("level").ToString)
            ma_i = dt.Rows(0).Item("ma_i").ToString
            phongban = dt.Rows(0).Item("phongban").ToString
            gioitinh = dt.Rows(0).Item("gioitinh").ToString
            quyentn = Convert.ToBoolean(dt.Rows(0).Item("quyentn").ToString)
            quyengv = Convert.ToBoolean(dt.Rows(0).Item("quyengv").ToString)
            quyenpd = Convert.ToBoolean(dt.Rows(0).Item("quyenpd").ToString)
            quyenkt = Convert.ToBoolean(dt.Rows(0).Item("quyenkt").ToString)

            quyendn = Convert.ToBoolean(dt.Rows(0).Item("quyendn").ToString)
            quyensp = Convert.ToBoolean(dt.Rows(0).Item("quyensp").ToString)
            quyenhsx = Convert.ToBoolean(dt.Rows(0).Item("quyenhsx").ToString)
            quyendvdk = Convert.ToBoolean(dt.Rows(0).Item("quyendvdk").ToString)
            quyenqc = Convert.ToBoolean(dt.Rows(0).Item("quyenqc").ToString)
            quyenseri = Convert.ToBoolean(dt.Rows(0).Item("quyenseri").ToString)
            quyeniso = Convert.ToBoolean(dt.Rows(0).Item("quyeniso").ToString)

            quyenxl = Convert.ToBoolean(dt.Rows(0).Item("quyenxl").ToString)
            quyentd = Convert.ToBoolean(dt.Rows(0).Item("quyentd").ToString)
            quyencn = Convert.ToBoolean(dt.Rows(0).Item("quyencn").ToString)
            quyenlc = Convert.ToBoolean(dt.Rows(0).Item("quyenlc").ToString)
            quyentdtt = Convert.ToBoolean(dt.Rows(0).Item("quyentdtt").ToString)

            autoupdate = Convert.ToBoolean(dt.Rows(0).Item("autoupdate").ToString)

            Dim deviceid As String = dt.Rows(0).Item("deviceid").ToString
            If deviceid = "" Then
                MyUpdateData($"UPDATE tblcanbo SET deviceid='{serial}' WHERE email='{email}'")
            Else
                If MyGetOneValue($"SELECT id FROM tblcanbo WHERE email='{email}' AND deviceid LIKE '%{serial}%'").ToString = "" Then
                    MyUpdateData($"UPDATE tblcanbo SET deviceid=CONCAT(deviceid,'; ','{serial}') WHERE email='{email}'")
                    SendMailCanhBaoLoginThietBiMoi()
                End If
            End If
            SaveToReg("username", cbusername.Text.Replace(" ", ""))
            If ckcSavePass.Checked = True Then
                SaveToReg("password", txtpassword.Text)
            End If
            SaveToReg("savepass", ckcSavePass.Checked.ToString)
            savelog("Đăng nhập thành công vào hệ thống")
            If NeedChangePass = True Then
                Dim frm = New frmChangePass
                frm.ShowDialog()
            Else
                frmMain.tmLoad.Enabled = True
                'DownloadTempGcn()
                lblLoi.Text = ""
                Select Case phongban.ToLower
                    Case "chi nhánh miền nam"
                        mien = "MN"
                        tinh = "Tp. Hồ Chí Minh"
                    Case "chi nhánh miền trung"
                        mien = "MT"
                        tinh = "Đà Nẵng"
                    Case Else
                        mien = "MB"
                        tinh = "Hà Nội"
                End Select
                Me.Hide()
                LoginSuccess = True
                If autoupdate = True Then
                    CheckVersion(False)
                End If
                CreateFolder(RootFolder)
                If Convert.ToBoolean(IIf(GetFromReg("cauhinh") = "", False, GetFromReg("cauhinh"))) = False Then
                    Dim frm = New frmCauHinh
                    frm.ShowDialog()
                End If
            End If

        Else
            LoginSuccess = False
            lblLoi.Text = ("Email hoặc mật khẩu không chính xác!")
        End If
    End Sub

    Private Sub DownloadTempGcn()
        Try
            Dim sql As String = $"SELECT tempgcn FROM version_tn"
            Dim dtupdate As DataTable = MyLoadDataTable(sql)
            If IsNothing(dtupdate) = False Then
                If dtupdate.Rows.Count > 0 Then
                    Dim a As Byte() = CType(dtupdate.Rows(0).Item("tempgcn"), Byte())
                    If a.Length > 0 Then
                        Dim TempFilePath As String = $"{Application.StartupPath}\temps\tempgcn.docx"
                        Dim fileInfo As New FileInfo(TempFilePath)
                        Dim fl As Double = fileInfo.Length
                        If a.Length <> fl Then
                            SaveFileFromBytes(TempFilePath, a)
                        End If
                    End If
                End If
            End If
        Catch ex As Exception
            Debug.Print(ex.Message)
        End Try

    End Sub
    Private Sub frmLogin_Closed(sender As Object, e As EventArgs) Handles Me.Closed
        frmMain.Close()
    End Sub

    Private Sub TextEdit5_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtpassword.KeyPress
        If e.KeyChar = Chr(13) Then
            btlogin_Click(Nothing, Nothing)
        End If
    End Sub

End Class