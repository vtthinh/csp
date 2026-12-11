Public Class frmLuanChuyen
    Private Sub frmLuanChuyenHs_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        MyDataTableToCombobox(cbLd, "SELECT hoten FROM tblcanbo WHERE quyenlc=1 ORDER BY chucdanh,hoten")

        Select Case ma_i
            Case "A"
                cbDv.Properties.Items.Add("Chi nhánh Miền Nam")
                cbDv.Properties.Items.Add("Chi nhánh Miền Trung")
            Case "B"
                cbDv.Properties.Items.Add("P. Chứng nhận")
                cbDv.Properties.Items.Add("Chi nhánh Miền Trung")
            Case "C"
                cbDv.Properties.Items.Add("P. Chứng nhận")
                cbDv.Properties.Items.Add("Chi nhánh Miền Nam")
        End Select

        Dim ld As String = GetFromReg("ld")
        Dim dv As String = GetFromReg("dv")
        If cbLd.Properties.Items.Contains(ld) Then
            cbLd.EditValue = ld
        End If

        If cbDv.Properties.Items.Contains(dv) Then
            cbDv.EditValue = dv
        End If

        txtSoHs.Text = sohoso
        txtLyDo.Focus()
    End Sub

    Private Sub ComboBoxEdit1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbLd.SelectedIndexChanged
        SaveToReg("ld", cbLd.EditValue.ToString)
    End Sub

    Private Sub ComboBoxEdit2_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbDv.SelectedIndexChanged
        SaveToReg("dv", cbDv.EditValue.ToString)
    End Sub

    Private Sub btChuyen_Click(sender As Object, e As EventArgs) Handles btChuyen.Click
        Dim sql As String = $"INSERT INTO tblluanchuyen(`so_ho_so`, `ly_do_luan_chuyen`, `chuyen_tu`, `chuyen_den`, `lddv`)
        VALUES('{sohoso}','{txtLyDo.Text}','{phongban}','{cbDv.Text}','{cbLd.Text}');
        UPDATE tblcnhq SET trang_thai='Chờ luân chuyển',last_edit='{cbLd.Text}' WHERE so_ho_so='{sohoso}'"
        NeedReload = MyUpdateData(sql)
        Me.Close()
    End Sub
End Class