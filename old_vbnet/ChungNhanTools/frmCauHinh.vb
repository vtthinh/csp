Public Class frmCauHinh
    Private Sub cbLdtt_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbLdtt.SelectedIndexChanged, cbLdtt.TextChanged
        If cbLdtt.Text <> "" Then
            Dim chucdanh As String = MyGetOneValue($"SELECT chucdanh FROM tblcanbo WHERE hoten='{cbLdtt.Text}' AND phongban='Trung tâm ĐLCLVT'").ToString
            If chucdanh.ToLower <> "giám đốc" Then
                txtChucdanhGcn.Text = $"KT. GIÁM ĐỐC{vbCrLf}PHÓ GIÁM ĐỐC{vbCrLf}*en*PP. Director*en#{vbCrLf}*en*Deputy Director*en#"
                txtChucdanhTbp.Text = $"KT. GIÁM ĐỐC{vbCrLf}PHÓ GIÁM ĐỐC"
            Else
                txtChucdanhGcn.Text = $"GIÁM ĐỐC{vbCrLf}*en*Director*en#"
                txtChucdanhTbp.Text = $"GIÁM ĐỐC{vbCrLf}"
            End If
        End If
        SaveToReg("ldtt", cbLdtt.Text)
        SaveToReg("cdgcn", txtChucdanhGcn.Text)
        SaveToReg("cdtbp", txtChucdanhTbp.Text)
    End Sub

    Private Sub frmCauHinh_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        CheckEdit1.Checked = Convert.ToBoolean(IIf(GetFromReg("oldversion") = "", False, GetFromReg("oldversion")))
        CheckEdit2.Checked = Convert.ToBoolean(IIf(GetFromReg("cauhinh") = "", False, GetFromReg("cauhinh")))
        MyDataTableToCombobox(cbLdtt, "SELECT hoten FROM tblcanbo WHERE phongban='Trung tâm ĐLCLVT' ORDER BY id")
        cbLdtt.Text = GetFromReg("ldtt")
    End Sub

    Private Sub CheckEdit1_CheckedChanged(sender As Object, e As EventArgs) Handles CheckEdit1.CheckedChanged
        SaveToReg("oldversion", CheckEdit1.Checked.ToString)
        If CheckEdit1.Checked = True Then
            frmMain.SplitContainerControl1.PanelVisibility = DevExpress.XtraEditors.SplitPanelVisibility.Both
            frmMain.mnuImport.Visible = True
        Else
            frmMain.SplitContainerControl1.PanelVisibility = DevExpress.XtraEditors.SplitPanelVisibility.Panel1
            frmMain.mnuImport.Visible = False
        End If
    End Sub

    Private Sub CheckEdit2_CheckedChanged(sender As Object, e As EventArgs) Handles CheckEdit2.CheckedChanged
        SaveToReg("cauhinh", CheckEdit2.Checked.ToString)
    End Sub
End Class