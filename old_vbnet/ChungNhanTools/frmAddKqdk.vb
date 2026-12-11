Public Class frmAddKqdk
    Dim MotNmsx As Integer = 1

    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        If TextEdit1.Text = "" Then
            TextEdit1.Focus()
            Exit Sub
        End If
        Dim sql As String = $"UPDATE tblcnhq SET
            ten_don_vi_do_kiem_vn='{TextEdit1.Text}',
            ten_don_vi_do_kiem_en='{TextEdit2.Text}',
            nguon_goc_sp_mau='{TextEdit3.Text}',
            serial_mau_san_pham_do_kiem='{TextEdit4.Text}',
            so_ket_qua_do_kiem='{TextEdit5.Text}',
            ngay_cap_ket_qua_do='{TextEdit6.Text}',last_edit='{hoten}' WHERE id={sogcn}"
        Debug.Print(sql)
        MyUpdateData(sql)
        NeedReload = True
        Me.Close()
    End Sub

    Private Sub frmNlh_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim dt As DataTable = MyLoadDataTable("SELECT `id`, `ten_don_vi_do_kiem_vn`, `ten_don_vi_do_kiem_en` FROM `tbldvdk` ORDER BY ten_don_vi_do_kiem_vn")
        FormatSearchLookUpEdit(SluDvdk, dt, "id", "ten_don_vi_do_kiem_vn")
        Dim sql As String = $"SELECT
            ten_don_vi_do_kiem_vn,
            ten_don_vi_do_kiem_en,
            nguon_goc_sp_mau,
            serial_mau_san_pham_do_kiem,
            so_ket_qua_do_kiem,
            ngay_cap_ket_qua_do FROM  tblcnhq WHERE id={sogcn}"
        Dim dt1 As DataTable = MyLoadDataTable(sql)
        bindControl(TextEdit1, dt1, "ten_don_vi_do_kiem_vn")
        bindControl(TextEdit2, dt1, "ten_don_vi_do_kiem_en")
        bindControl(TextEdit3, dt1, "nguon_goc_sp_mau")
        bindControl(TextEdit4, dt1, "serial_mau_san_pham_do_kiem")
        bindControl(TextEdit5, dt1, "so_ket_qua_do_kiem")
        bindControl(TextEdit6, dt1, "ngay_cap_ket_qua_do")
        DateEdit1.DateTime = Now
        txtKyHieu.Text = kyhieu
    End Sub

    Private Sub SluDvdk_EditValueChanged(sender As Object, e As EventArgs) Handles SluDvdk.EditValueChanged
        If SluDvdk.Text = "" Then Exit Sub
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = SluDvdk.Properties.View
        If MotNmsx = 1 Then
            TextEdit1.Text = Convert.ToString(view.GetFocusedRowCellValue("ten_don_vi_do_kiem_vn"))
            TextEdit2.Text = Convert.ToString(view.GetFocusedRowCellValue("ten_don_vi_do_kiem_en"))
            TextEdit6.Text = $"{DateEdit1.DateTime:yyyy-MM-dd}"
        Else
            TextEdit1.Text += $"#*{(view.GetFocusedRowCellValue("ten_don_vi_do_kiem_vn"))}"
            TextEdit2.Text += $"#*{(view.GetFocusedRowCellValue("ten_don_vi_do_kiem_en"))}"
            TextEdit3.Text += "#*"
            TextEdit4.Text += "#*"
            TextEdit5.Text += "#*"
            TextEdit6.Text += $"#*{DateEdit1.DateTime:yyyy-MM-dd}"
        End If
    End Sub

    Private Sub SluNmsx_Popup(sender As Object, e As EventArgs) Handles SluDvdk.Popup
        'idDN1 = Convert.ToString(view.GetFocusedRowCellValue("id"))
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = SluDvdk.Properties.View
        If view.Columns.Count > 0 Then
            'view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
            view.Columns("id").Visible = False
        End If
    End Sub

    Private Sub btAdd_Click(sender As Object, e As EventArgs) Handles btAdd.Click

        MotNmsx += 1
        SluDvdk.Text = ""
        SluDvdk.ShowPopup()
    End Sub

    Private Sub btClear_Click(sender As Object, e As EventArgs) Handles btClear.Click
        TextEdit1.Text = ""
        TextEdit2.Text = ""
        TextEdit3.Text = ""
        TextEdit4.Text = ""
        TextEdit5.Text = ""
        TextEdit6.Text = ""
    End Sub

End Class