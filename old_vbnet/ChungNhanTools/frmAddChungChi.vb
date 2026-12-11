Public Class frmAddChungChi
    Dim MotNmsx As Integer = 1

    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        If TextEdit3.Text = "" Then
            TextEdit3.Focus()
            Exit Sub
        End If
        Dim dk As String = IIf(RadioButton1.Checked = True, $"so_ho_so = '{sohoso}'", $"id = '{sogcn}'").ToString
        Dim sql As String = $"UPDATE tblcnhq SET
            nha_may_san_xuat='{X2NhayDon(TextEdit1.Text)}',
            dia_chi_noi_san_xuat='{X2NhayDon(TextEdit2.Text)}',
            so_gcn_iso_pt1='{X2NhayDon(TextEdit3.Text)}',
            ngay_cap_iso_pt1='{X2NhayDon(TextEdit4.Text)}',
            ngay_het_han_iso_pt1='{X2NhayDon(TextEdit5.Text)}',
            to_chuc_cap_iso_pt1='{X2NhayDon(TextEdit6.Text)}',
            loai_chung_chi='{X2NhayDon(TextEdit7.Text)}',last_edit='{hoten}' WHERE {dk}"
        MyUpdateData(sql)
        NeedReload = True
        Me.Close()
    End Sub

    Private Sub frmNlh_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblCanhBao.Text = ""
        RadioButton1.Text = $"Áp dụng cho Hồ sơ: {sohoso}"
        RadioButton2.Text = $"Áp dụng cho Ký hiệu: {kyhieu}"
        Dim dt As DataTable = MyLoadDataTable("SELECT id, so_gcn_iso_pt1, 
        DATE_FORMAT(`ngay_cap_iso_pt1`,'%Y-%m-%d') ngay_cap_iso_pt1, 
        DATE_FORMAT(`ngay_het_han_iso_pt1`,'%Y-%m-%d') ngay_het_han_iso_pt1,nha_may_san_xuat, dia_chi_noi_san_xuat, 
        to_chuc_cap_iso_pt1, loai_chung_chi,
        DATEDIFF(`ngay_het_han_iso_pt1`, CURDATE()) AS so_ngay_con_lai
        FROM `tblchungchi` ORDER BY so_gcn_iso_pt1")
        FormatSearchLookUpEdit(SluChungChi, dt, "id", "so_gcn_iso_pt1")

    End Sub

    Private Sub SluNmsx_EditValueChanged(sender As Object, e As EventArgs) Handles SluChungChi.EditValueChanged
        If SluChungChi.Text = "" Then Exit Sub
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = SluChungChi.Properties.View
        Dim so_ngay_con_lai As Double = Convert.ToDouble(view.GetFocusedRowCellValue("so_ngay_con_lai"))
        Dim so_gcn_iso_pt1 As String = Convert.ToString(view.GetFocusedRowCellValue("so_gcn_iso_pt1"))
        If so_ngay_con_lai < 50 Then
            If lblCanhBao.Text = "" Then
                lblCanhBao.Text = $"{so_gcn_iso_pt1}: Còn hạn {so_ngay_con_lai} ngày"
            Else
                lblCanhBao.Text += $"; {so_gcn_iso_pt1}: Còn hạn {so_ngay_con_lai} ngày"
            End If
        End If
        If MotNmsx = 1 Then
            TextEdit1.Text = Convert.ToString(view.GetFocusedRowCellValue("nha_may_san_xuat"))
            TextEdit2.Text = Convert.ToString(view.GetFocusedRowCellValue("dia_chi_noi_san_xuat"))
            TextEdit3.Text = Convert.ToString(view.GetFocusedRowCellValue("so_gcn_iso_pt1"))
            TextEdit4.Text = Convert.ToString(view.GetFocusedRowCellValue("ngay_cap_iso_pt1"))
            TextEdit5.Text = Convert.ToString(view.GetFocusedRowCellValue("ngay_het_han_iso_pt1"))
            TextEdit6.Text = Convert.ToString(view.GetFocusedRowCellValue("to_chuc_cap_iso_pt1"))
            TextEdit7.Text = Convert.ToString(view.GetFocusedRowCellValue("loai_chung_chi"))
        Else
            TextEdit1.Text += $"#*{(view.GetFocusedRowCellValue("nha_may_san_xuat"))}"
            TextEdit2.Text += $"#*{(view.GetFocusedRowCellValue("dia_chi_noi_san_xuat"))}"
            TextEdit3.Text += $"#*{(view.GetFocusedRowCellValue("so_gcn_iso_pt1"))}"
            TextEdit4.Text += $"#*{(view.GetFocusedRowCellValue("ngay_cap_iso_pt1"))}"
            TextEdit5.Text += $"#*{(view.GetFocusedRowCellValue("ngay_het_han_iso_pt1"))}"
            TextEdit6.Text += $"#*{(view.GetFocusedRowCellValue("to_chuc_cap_iso_pt1"))}"
            TextEdit7.Text += $"#*{(view.GetFocusedRowCellValue("loai_chung_chi"))}"
        End If

    End Sub

    Private Sub SluNmsx_Popup(sender As Object, e As EventArgs) Handles SluChungChi.Popup
        'idDN1 = Convert.ToString(view.GetFocusedRowCellValue("id"))
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = SluChungChi.Properties.View
        If view.Columns.Count > 0 Then
            view.Columns("so_ngay_con_lai").Width = 50 : view.Columns(0).OptionsColumn.FixedWidth = True
            view.Columns("id").Visible = False
            view.Columns(3).Visible = False
            view.Columns("ngay_cap_iso_pt1").Visible = False
            view.Columns("ngay_het_han_iso_pt1").Visible = False
            view.Columns("to_chuc_cap_iso_pt1").Visible = False
            view.Columns("loai_chung_chi").Visible = False
        End If
    End Sub

    Private Sub btAdd_Click(sender As Object, e As EventArgs) Handles btAdd.Click
        If TextEdit1.Text = "" Then
            SluChungChi.ShowPopup()
        Else
            MotNmsx += 1
            SluChungChi.Text = ""
            SluChungChi.ShowPopup()
        End If

    End Sub

    Private Sub btClear_Click(sender As Object, e As EventArgs) Handles btClear.Click
        TextEdit1.Text = ""
        TextEdit2.Text = ""
        TextEdit3.Text = ""
        TextEdit4.Text = ""
        TextEdit5.Text = ""
        TextEdit6.Text = ""
        TextEdit7.Text = ""
    End Sub
End Class