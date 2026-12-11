Imports DevExpress.XtraEditors

Public Class frmDvdk
    Dim Them As Boolean = False
    Dim RowClicked As Integer

    Private Sub frmKhachHang_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        FormatGrid(GridView1)
        EnableControl(False)
        GridView1.FocusedRowHandle = RowClicked
        Dim dt As DataTable
        dt = MyLoadDataTable("Select * from tbldvdk Order by ten_don_vi_do_kiem_vn")
        GridControl1.DataSource = dt
        bindControl(TextEdit1, dt, "id")
        bindControl(TextEdit2, dt, "ten_don_vi_do_kiem_vn")
        bindControl(TextEdit3, dt, "ten_don_vi_do_kiem_en")
        bindControl(TextEdit4, dt, "dien_thoai")
        bindControl(TextEdit5, dt, "email")
        bindControl(TextEdit6, dt, "dia_chi")
    End Sub

    Private Sub GridView1_Click(sender As Object, e As EventArgs) Handles GridView1.Click
        cmdThem.Enabled = True
        cmdSua.Enabled = True
        cmdXoa.Enabled = True
        cmdLuu.Enabled = False
        EnableControl(False)
        If Them = True Then
            Them = False
        End If
    End Sub

    Private Sub GridView1_RowCellClick(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellClickEventArgs) Handles GridView1.RowCellClick
        RowClicked = e.RowHandle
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
        TextEdit6.Enabled = b
    End Sub

    Private Sub cmdThem_Click(sender As Object, e As EventArgs) Handles cmdThem.Click
        cmdThem.Enabled = False
        cmdSua.Enabled = False
        cmdXoa.Enabled = False
        cmdLuu.Enabled = True
        Them = True
        EnableControl(True)

        TextEdit1.Text = ""
        TextEdit2.Text = ""
        TextEdit3.Text = ""
        TextEdit4.Text = ""
        TextEdit5.Text = ""
        TextEdit6.Text = ""
        TextEdit2.Focus()
    End Sub

    Private Sub cmdSua_Click(sender As Object, e As EventArgs) Handles cmdSua.Click
        cmdThem.Enabled = False
        cmdSua.Enabled = False
        cmdXoa.Enabled = False
        cmdLuu.Enabled = True
        Them = False
        EnableControl(True)
        TextEdit2.Focus()
    End Sub

    Private Sub cmdXoa_Click(sender As Object, e As EventArgs) Handles cmdXoa.Click
        If MsgBox("Xác nhận xóa QCVN '" & TextEdit2.Text & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
            MyUpdateData("Delete from tbldvdk where id='" & TextEdit1.Text & "'")
            frmKhachHang_Load(Nothing, Nothing)
            cmdThem.Enabled = True
            cmdSua.Enabled = False
            cmdXoa.Enabled = False
            cmdLuu.Enabled = False
        End If
    End Sub

    Private Sub cmdLuu_Click(sender As Object, e As EventArgs) Handles cmdLuu.Click
        Try
            If Them = True Then
                If Trim(TextEdit2.Text) <> "" Then
                    MyUpdateData($"Insert Into tbldvdk(ten_don_vi_do_kiem_vn,ten_don_vi_do_kiem_en,dien_thoai,email,dia_chi) 
                    values('{TextEdit2.Text}','{TextEdit3.Text}','{TextEdit4.Text}','{TextEdit5.Text}','{TextEdit6.Text}')")
                Else
                    TextEdit2.Focus()
                    Exit Sub
                End If
            Else
                MyUpdateData($"Update tbldvdk Set ten_don_vi_do_kiem_vn='{TextEdit2.Text}',ten_don_vi_do_kiem_en='{TextEdit3.Text}', 
                dien_thoai='{TextEdit4.Text}',email='{TextEdit5.Text}',dia_chi='{TextEdit6.Text}'
                Where id='{TextEdit1.Text}'")
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error")
        End Try
        frmKhachHang_Load(Nothing, Nothing)
        GridView1.FocusedRowHandle = RowClicked
        cmdThem.Enabled = True
        cmdSua.Enabled = False
        cmdXoa.Enabled = False
        cmdLuu.Enabled = False
        EnableControl(False)
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub
End Class