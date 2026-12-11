Imports DevExpress.XtraEditors

Public Class frmTenSanPham
    Dim Them As Boolean = False
    Dim RowClicked As Integer

    Private Sub frmKhachHang_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        FormatGrid(GridView1)
        EnableControl(False)
        GridView1.FocusedRowHandle = RowClicked
        Dim dt As DataTable
        dt = MyLoadDataTable("Select id,ten_san_pham_vn,ten_san_pham_en,qcvn,ma_s,duyet from tbltensp Order by ten_san_pham_vn")
        GridControl1.DataSource = dt
        MyDataTableToCheckedCombobox(ckbQcvn1, "Select qcvn from tblqcvn Order by qcvn")
        bindControl(TextEdit1, dt, "id")
        bindControl(TextEdit2, dt, "ten_san_pham_vn")
        bindControl(TextEdit3, dt, "ten_san_pham_en")
        bindControl(ckbQcvn1, dt, "qcvn")
        bindControl(cbDuyet, dt, "duyet")
        bindControl(cbMaS, dt, "ma_s")
        'GC2.Enabled = quyensp
    End Sub

    Private Sub GridView1_Click(sender As Object, e As EventArgs) Handles GridView1.Click
        cmdThem.Enabled = True
        cmdSua.Enabled = quyensp
        cmdXoa.Enabled = quyensp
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
        ckbQcvn1.Enabled = b
        cbDuyet.Enabled = b
        cbMaS.Enabled = b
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

        TextEdit1.Text = ""
        TextEdit2.Text = ""
        TextEdit3.Text = ""
        ckbQcvn1.Text = ""
        cbDuyet.Text = "Chưa duyệt"
        cbDuyet.Enabled = quyensp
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
        If MsgBox("Xác nhận xóa tên sản phẩm '" & TextEdit1.Text & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
            MyUpdateData("Delete from tbltensp where id='" & TextEdit1.Text & "'")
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
                    MyUpdateData($"Insert Into tbltensp(ten_san_pham_vn,ten_san_pham_en,qcvn,duyet,ma_s) 
                    values('{TextEdit2.Text}','{TextEdit3.Text}','{ckbQcvn1.Text}','{cbDuyet.Text}','{cbMaS.Text}')")
                Else
                    TextEdit1.Focus()
                    Exit Sub
                End If
                If quyensp = False Then
                    bSendMail = True
                    NhiemVu = TextEdit2.Text
                    SendMailSanPhamMoi()
                End If
            Else
                MyUpdateData($"Update tbltensp Set ten_san_pham_vn='{TextEdit2.Text}',ten_san_pham_en='{TextEdit3.Text}' ,qcvn='{ckbQcvn1.Text}',duyet='{cbDuyet.Text}',ma_s='{cbMaS.Text}'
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

    Private Sub btExportExcel_Click(sender As Object, e As EventArgs) Handles btExportExcel.Click
        Dim sql As String = "SELECT * FROM tbltensp ORDER BY id"
        MyDatatableToExcelMultiSheet({sql}, {"Data"})
    End Sub
End Class