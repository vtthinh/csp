Public Class frmAddTenSanPham
    Dim MotNmsx As Integer = 1

    Private Sub btSave_Click(sender As Object, e As EventArgs) Handles btSave.Click
        If TxtSpVN.Text = "" Then
            TxtSpVN.Focus()
            Exit Sub
        End If

        Dim lsqcvn As String = String.Join(vbCrLf, clbQcvn.CheckedItems.Cast(Of DevExpress.XtraEditors.Controls.CheckedListBoxItem).Select(Function(i) i.Value.ToString()))
        lsqcvn = lsqcvn.Replace(" (2G và 4G)", "").Replace(" (3G và 4G)", "").Replace(" (2G)", "").Replace(" (4G)", "").Replace(" (2G, 3G và 4G)", "")
        lsqcvn = lsqcvn.Replace(" (trạm 1-C)", "").Replace(" (trạm 1-H)", "").Replace(" (trạm 1-O)", "").Replace(" (trạm 2-O)", "")

        Dim sql As String = "SELECT CONCAT(ma_nhom, ma_sp) " & "FROM tblnhomsp " & "WHERE '" & TxtSpVN.Text & "' LIKE CONCAT(ten_sp, '%')"
        Dim ma_sp As String = MyGetOneValue(sql).ToString
        Dim soluong_qcvn As String = Split(ckbQcvn1.Text, ",").Length.ToString
        Dim mappp As String = ma_sp & soluong_qcvn
        Dim dk As String = IIf(RadioButton1.Checked = True, $"so_ho_so = '{sohoso}'", $"id = '{sogcn}'").ToString
        Dim sql1 As String = $"UPDATE tblcnhq SET
            ten_san_pham_vn='{TxtSpVN.Text}',
            ten_san_pham_en='{TxtSpEN.Text}',
            quy_chuan_ky_thuat='{ckbQcvn1.Text}',
            ghi_chu_qcvn='{lsqcvn}',ma_nhom_san_pham_ppp='{mappp}',loaihinh_cnhq='{TxtMaS.Text}',last_edit='{hoten}' WHERE {dk}"
        MyUpdateData(sql1)
        NeedReload = True
        Me.Close()
    End Sub

    Private Sub frmNlh_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        RadioButton1.Text = $"Áp dụng cho Hồ sơ: {sohoso}"
        RadioButton2.Text = $"Áp dụng cho Ký hiệu: {kyhieu}"
        Dim dt As DataTable = MyLoadDataTable("SELECT `id`, `ten_san_pham_vn`, `ten_san_pham_en`, `qcvn`,ma_s FROM `tbltensp` ORDER BY ten_san_pham_vn")
        FormatSearchLookUpEdit(SluTenSp, dt, "id", "ten_san_pham_vn")
        MyDataTableToCheckedCombobox(ckbQcvn1, "SELECT qcvn FROM tblqcvn ORDER BY CAST(SUBSTRING_INDEX(SUBSTRING(qcvn, 6), ':', 1) AS UNSIGNED)")
        Dim dt1 As DataTable = MyLoadDataTable($"SELECT id,ten_san_pham_vn,ten_san_pham_en,quy_chuan_ky_thuat FROM tblcnhq WHERE id={sogcn}")
        If dt1.Rows.Count > 0 Then
            TxtSpVN.Text = dt1.Rows(0).Item(1).ToString
            TxtSpEN.Text = dt1.Rows(0).Item(2).ToString
            ckbQcvn1.EditValue = dt1.Rows(0).Item(3).ToString
        End If
    End Sub

    Private Sub SluTenSp_EditValueChanged(sender As Object, e As EventArgs) Handles SluTenSp.EditValueChanged
        If SluTenSp.Text = "" Then Exit Sub
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = SluTenSp.Properties.View
        ckbQcvn1.EditValue = Convert.ToString(view.GetFocusedRowCellValue("qcvn"))
        TxtSpVN.Text = Convert.ToString(view.GetFocusedRowCellValue("ten_san_pham_vn"))
        TxtSpEN.Text = Convert.ToString(view.GetFocusedRowCellValue("ten_san_pham_en"))
        TxtMaS.Text = Convert.ToString(view.GetFocusedRowCellValue("ma_s"))
    End Sub

    Private Sub SluNmsx_Popup(sender As Object, e As EventArgs) Handles SluTenSp.Popup
        'idDN1 = Convert.ToString(view.GetFocusedRowCellValue("id"))
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = SluTenSp.Properties.View
        If view.Columns.Count > 0 Then
            view.Columns("ma_s").Width = 40 : view.Columns("ma_s").OptionsColumn.FixedWidth = True
            view.Columns("id").Visible = False
        End If
    End Sub

    Private Sub btClear_Click(sender As Object, e As EventArgs) Handles btClear.Click
        SluTenSp.Text = ""
        TxtSpVN.Text = ""
        TxtSpEN.Text = ""
        ckbQcvn1.Text = ""
        clbQcvn.Text = ""
    End Sub

    Private Sub ckbQcvn1_EditValueChanged(sender As Object, e As EventArgs) Handles ckbQcvn1.EditValueChanged
        Dim qcvn As String = $"'{ckbQcvn1.Text.Replace(", ", ",").Replace(",", "','")}'"
        Dim ghichu As String = "ghichu"
        If ngay_tiep_nhan >= New Date(2026, 7, 1) Then
            ghichu = "ghichu36"
        End If
        Dim sql As String = $"SELECT ghichu
        FROM (
            SELECT TRIM({ghichu}) AS ghichu, CAST(SUBSTRING_INDEX(SUBSTRING(qcvn, 6), ':', 1) AS UNSIGNED) AS stt
            FROM tblqcvn WHERE qcvn IN ({qcvn}) AND {ghichu} IS NOT NULL AND {ghichu} <> ''
        ) t
        ORDER BY stt;"
        If Split(ckbQcvn1.Text, ",").Length > 1 Then
            sql = $"SELECT ghichu
            FROM (
                SELECT CONCAT('- ',qcvn,': ',TRIM({ghichu})) AS ghichu, CAST(SUBSTRING_INDEX(SUBSTRING(qcvn, 6), ':', 1) AS UNSIGNED) AS stt
                FROM tblqcvn WHERE qcvn IN ({qcvn}) AND {ghichu} IS NOT NULL AND {ghichu} <> ''
            ) t
            ORDER BY stt;"
        End If
        MyDataTableToListBox(clbQcvn, sql)

    End Sub

    Private Sub TextEdit1_EditValueChanged(sender As Object, e As EventArgs) Handles TxtSpVN.EditValueChanged

    End Sub

    Private Sub GroupControl1_Paint(sender As Object, e As PaintEventArgs) Handles GroupControl1.Paint

    End Sub
End Class