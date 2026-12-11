Public Class frmAddDoanhNghiep

    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        If sluDn1.Text = "" OrElse sluDn2.Text = "" OrElse sluDn3.Text = "" Then
            Exit Sub
        End If
        Dim dk As String = $"so_ho_so = '{sohoso}'"
        Dim sql1 As String = $"UPDATE tblcnhq SET
            don_vi_de_nghi_cnhq_vn='{X2NhayDon(sluDn1.Text)}',don_vi_de_nghi_cnhq_en='{X2NhayDon(txtKh1En.Text)}',ma_so_dn='{txtKh2Maso.Text}',
            dia_chi_dang_ky_kinh_doanh='{txtKh1DiachiVn.Text}',dia_chi_en='{txtKh1DiachiEn.Text}',email_nhan_hoa_don='{txtDn1Email.Text}',
            ten_don_vi_bao_phi='{sluDn2.Text}',ma_so_dn_bao_phi='{txtKh2Maso.Text}',dia_chi_dkkd_don_vi_bao_phi='{txtKh2Diachi.Text}',
            email_dvbp='{txtDn2Email.Text}',nguoi_lien_he='{sluDn3.Text}',so_dien_thoai='{txtDn3DienThoai.Text}',
            email_nlh='{txtDn3Email.Text}',cccd='{txtDn3CCCD.Text}',last_edit='{hoten}'
            WHERE {dk}"
        MyUpdateData(sql1)
        NeedReload = True
        Me.Close()
    End Sub

    Private Sub frmNlh_Load(sender As Object, e As EventArgs) Handles MyBase.Load

    End Sub

    Private Sub SluNmsx_Popup(sender As Object, e As EventArgs) Handles SluDn1.Popup
        'idDN1 = Convert.ToString(view.GetFocusedRowCellValue("id"))
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = SluDn1.Properties.View
        If view.Columns.Count > 0 Then
            'view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
            view.Columns("id").Visible = False
        End If
    End Sub

    Private Sub sluDn1_EditValueChanged(sender As Object, e As EventArgs) Handles sluDn1.EditValueChanged
        If Them = True Then
            If sluDn1.Text = "" Then Exit Sub
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn1.Properties.View
            idDN1 = sluDn1.EditValue.ToString
            Debug.Print($"ID1='{idDN1}'")
            Dim dt2 As DataTable = MyLoadDataTable($"SELECT id,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,email_dvbp FROM tbldn2 WHERE id1 = '{idDN1}' ORDER BY ten_don_vi_bao_phi")
            FormatSearchLookUpEdit(sluDn2, dt2, "id", "ten_don_vi_bao_phi")
            txtKh1En.Text = Convert.ToString(view.GetFocusedRowCellValue("don_vi_de_nghi_cnhq_en"))
            txtKh1Maso.Text = Convert.ToString(view.GetFocusedRowCellValue("ma_so_dn"))
            txtDn1Email.Text = Convert.ToString(view.GetFocusedRowCellValue("email_nhan_hoa_don"))
            txtKh1DiachiVn.Text = Convert.ToString(view.GetFocusedRowCellValue("dia_chi_dang_ky_kinh_doanh"))
            txtKh1DiachiEn.Text = Convert.ToString(view.GetFocusedRowCellValue("dia_chi_en"))
            If dt2.Rows.Count > 0 Then
                sluDn2.EditValue = Convert.ToString(dt2.Rows(0).Item("id"))
                txtKh2Maso.Text = Convert.ToString(dt2.Rows(0).Item("ma_so_dn_bao_phi"))
                txtKh2Diachi.Text = Convert.ToString(dt2.Rows(0).Item("dia_chi_dkkd_don_vi_bao_phi"))
                txtDn2Email.Text = Convert.ToString(dt2.Rows(0).Item("email_dvbp"))
            End If
        End If
    End Sub

    Private Sub sluDn1_Popup(sender As Object, e As EventArgs) Handles sluDn1.Popup
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn1.Properties.View
        'idDN1 = Convert.ToString(view.GetFocusedRowCellValue("id"))
        If view.Columns.Count > 0 Then
            'view.Columns(0).Visible = False
            view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
        End If
    End Sub

    Private Sub sluDn2_EditValueChanged(sender As Object, e As EventArgs) Handles sluDn2.EditValueChanged
        If Them = True Then
            If sluDn2.Text = "" Then Exit Sub
            idDN2 = sluDn2.EditValue.ToString
            Dim sql As String = $"SELECT id,nguoi_lien_he,so_dien_thoai,email_nlh,cccd FROM tbldn3 WHERE id2 = '{idDN2}' ORDER BY nguoi_lien_he"
            Dim dt3 As DataTable = MyLoadDataTable(sql)
            FormatSearchLookUpEdit(sluDn3, dt3, "id", "nguoi_lien_he")
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn2.Properties.View
            txtKh2Maso.Text = Convert.ToString(view.GetFocusedRowCellValue("ma_so_dn_bao_phi"))
            txtKh2Diachi.Text = Convert.ToString(view.GetFocusedRowCellValue("dia_chi_dkkd_don_vi_bao_phi"))
            txtDn2Email.Text = Convert.ToString(view.GetFocusedRowCellValue("email_dvbp"))

            If dt3.Rows.Count > 0 Then
                sluDn3.EditValue = Convert.ToString(dt3.Rows(0).Item("id"))
                txtDn3DienThoai.Text = Convert.ToString(dt3.Rows(0).Item("so_dien_thoai"))
                txtDn3Email.Text = Convert.ToString(dt3.Rows(0).Item("email_nlh"))
                txtDn3CCCD.Text = Convert.ToString(dt3.Rows(0).Item("cccd"))
            End If
        End If
    End Sub

    Private Sub sluDn2_Popup(sender As Object, e As EventArgs) Handles sluDn2.Popup
        'idDN1 = Convert.ToString(view.GetFocusedRowCellValue("id"))
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn2.Properties.View
        If view.Columns.Count > 0 Then
            'view.Columns(0).Visible = False
            view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
        End If
    End Sub

    Private Sub sluNguoiLienHe_EditValueChanged(sender As Object, e As EventArgs) Handles sluDn3.EditValueChanged
        If Them = True Then
            If sluDn2.Text = "" Then Exit Sub
            Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn3.Properties.View
            txtDn3Email.Text = Convert.ToString(view.GetFocusedRowCellValue("email_nlh"))
            txtDn3DienThoai.Text = Convert.ToString(view.GetFocusedRowCellValue("so_dien_thoai"))
            txtDn3CCCD.Text = Convert.ToString(view.GetFocusedRowCellValue("cccd"))
        End If

    End Sub

    Private Sub sluDn3_Popup(sender As Object, e As EventArgs) Handles sluDn3.Popup
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = sluDn3.Properties.View
        If view.Columns.Count > 0 Then
            'view.Columns(0).Visible = False
            view.Columns(0).Width = 40 : view.Columns(0).OptionsColumn.FixedWidth = True
        End If
    End Sub

    Private Sub btAdd1_Click(sender As Object, e As EventArgs) Handles btAdd1.Click
        Dim frm = New frmDn1
        frm.ShowDialog()
        TimerLoad.Enabled = True
    End Sub

    Private Sub btAdd2_Click(sender As Object, e As EventArgs) Handles btAdd2.Click
        If sluDn1.Text = "" Then
            MsgBox("Bạn phải chọn tên doanh nghiệp đề nghị CNHQ trước", vbInformation)
            Exit Sub
        End If
        idDN1 = sluDn1.EditValue.ToString
        Dim frm = New frmDn2
        frm.ShowDialog()
        sluDn1_EditValueChanged(Nothing, Nothing)
    End Sub

    Private Sub btAdd3_Click(sender As Object, e As EventArgs) Handles btAdd3.Click
        If sluDn2.Text = "" Then
            MsgBox("Bạn phải chọn tên doanh nghiệp báo phí trước", vbInformation)
            Exit Sub
        End If
        idDN2 = sluDn2.EditValue.ToString
        Dim frm = New frmNLH
        frm.ShowDialog()
        sluDn2_EditValueChanged(Nothing, Nothing)
    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Them = True 'Để không phải xóa điều kiện ở các chỗ khác
        Dim dt1 As DataTable = MyLoadDataTable("SELECT id,don_vi_de_nghi_cnhq_vn,don_vi_de_nghi_cnhq_en,
        ma_so_dn,dia_chi_dang_ky_kinh_doanh,dia_chi_en, email_nhan_hoa_don,duyet FROM tbldn1 ORDER BY don_vi_de_nghi_cnhq_vn")
        FormatSearchLookUpEdit(sluDn1, dt1, "id", "don_vi_de_nghi_cnhq_vn")
    End Sub
End Class