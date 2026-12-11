Imports DevExpress.Data
Imports DevExpress.XtraEditors
Imports DevExpress.XtraGrid.Views.Grid
Imports MySqlConnector

Public Class frmDn
    Dim Them As Boolean = False
    Dim RowClicked As Integer
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable
    Dim UnSave1 As Boolean = False

    Dim adapter2 As MySqlDataAdapter
    Dim builder2 As MySqlCommandBuilder
    Dim dt2 As DataTable
    Dim UnSave2 As Boolean = False

    Dim adapter3 As MySqlDataAdapter
    Dim builder3 As MySqlCommandBuilder
    Dim dt3 As DataTable
    Dim UnSave3 As Boolean = False

    Private Sub frmKhachHang_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        BtCode.Enabled = quyencn
        BtSendEmail.Enabled = Not quyencn
        btDel1.Enabled = quyendn
        btDel2.Enabled = quyendn
        btDel3.Enabled = quyendn
    End Sub


    Private Sub GridLookUpEdit_Enter(ByVal sender As Object, ByVal e As EventArgs)
        BeginInvoke(New MethodInvoker(Sub() CType(sender, GridLookUpEdit).ShowPopup()))
    End Sub

    Private Sub ComboBoxEdit_Enter(ByVal sender As Object, ByVal e As EventArgs)
        BeginInvoke(New MethodInvoker(Sub() CType(sender, ComboBoxEdit).ShowPopup()))
    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        FormatGrid(GridView1, quyendn, True)
        FormatGrid(GridView2, quyendn, False)
        FormatGrid(GridView3, quyendn, False)
        Dim sql1 As String = "Select * from tbldn1 Order BY (ngaydenghi IS NOT NULL AND ngaycapcode IS NULL) DESC, duyet, don_vi_de_nghi_cnhq_vn"
        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1)

        dt1 = New DataTable()
        adapter1.Fill(dt1)
        GridControl1.DataSource = dt1
        With GridView1
            .Columns("id").OptionsColumn.AllowEdit = False
            .Columns("id").AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
            .Columns("id").AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
            .Columns("maquanly").OptionsColumn.AllowEdit = False
            .Columns("duyet").OptionsColumn.AllowEdit = False
        End With
        GridControl1.DataSource = dt1

        GridView1.FocusedRowHandle = RowClicked
        bindControl(txtId1, dt1, "id")
        bindControl(LblTenDn, dt1, "don_vi_de_nghi_cnhq_vn")
        bindControl(LblDiachi, dt1, "dia_chi_dang_ky_kinh_doanh")
    End Sub

    Private Sub txtId1_EditValueChanged(sender As Object, e As EventArgs) Handles txtId1.EditValueChanged
        Try
            If txtId1.Text <> "" Then
                Dim sql2 As String = $"Select * from tbldn2 WHERE id1={txtId1.Text} Order by ten_don_vi_bao_phi"
                adapter2 = New MySqlDataAdapter(sql2, con2)
                builder2 = New MySqlCommandBuilder(adapter2)

                dt2 = New DataTable()
                adapter2.Fill(dt2)
                GridControl2.DataSource = dt2
                With GridView2
                    .Columns("id").OptionsColumn.AllowEdit = False
                    .Columns("id1").OptionsColumn.AllowEdit = False
                    .Columns("id").AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
                    .Columns("id").AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
                    .Columns("id1").AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
                    .Columns("id1").AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
                End With
                bindControl(txtId2, dt2, "id")
                If dt2.Rows.Count = 0 Then
                    txtId2.Text = 0.ToString
                End If
            End If
        Catch ex As Exception

        End Try

    End Sub

    Private Sub txtId2_EditValueChanged(sender As Object, e As EventArgs) Handles txtId2.EditValueChanged
        Try
            If txtId2.Text <> "" Then
                Dim sql3 As String = $"Select * from tbldn3 WHERE id2={txtId2.Text} Order by nguoi_lien_he"
                adapter3 = New MySqlDataAdapter(sql3, con2)
                builder3 = New MySqlCommandBuilder(adapter3)

                dt3 = New DataTable()
                adapter3.Fill(dt3)
                GridControl3.DataSource = dt3
                With GridView3
                    .Columns("id").OptionsColumn.AllowEdit = False
                    .Columns("id2").OptionsColumn.AllowEdit = False
                    .Columns("id").AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
                    .Columns("id").AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
                    .Columns("id2").AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
                    .Columns("id2").AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
                End With
                bindControl(txtId3, dt3, "id")
                If dt3.Rows.Count = 0 Then
                    txtId3.Text = 0.ToString
                End If
            End If
        Catch ex As Exception

        End Try

    End Sub


    Private Sub Add1_Click(sender As Object, e As EventArgs) Handles btAdd1.Click
        btAdd1.Enabled = False
        btDel1.Enabled = False
        'GridView1.AddNewRow()
        'GridView1.OptionsView.NewItemRowPosition = DevExpress.XtraGrid.Views.Grid.NewItemRowPosition.Bottom
        'Dim newRowHandle As Integer = GridView1.FocusedRowHandle
        'GridView1.FocusedColumn = GridView1.Columns(1)
        'GridView1.ShowEditor()
        'dt2.Clear()
        'dt3.Clear()
        Dim frm = New frmAddDoanhNghiep
        frm.ShowDialog()
    End Sub

    Private Sub Add2_Click(sender As Object, e As EventArgs) Handles btAdd2.Click
        idDN1 = txtId1.Text
        Dim frm = New frmDn2
        frm.ShowDialog()
        txtId1_EditValueChanged(Nothing, Nothing)
        Exit Sub
        btAdd2.Enabled = False
        btDel2.Enabled = False
        GridView2.AddNewRow()
        'GridView1.OptionsView.NewItemRowPosition = DevExpress.XtraGrid.Views.Grid.NewItemRowPosition.Bottom
        Dim view = GridView2

        view.SetRowCellValue(view.FocusedRowHandle, "id1", txtId1.Text)
        Dim newRowHandle As Integer = GridView2.FocusedRowHandle
        GridView2.FocusedColumn = GridView2.Columns(2)
        GridView2.ShowEditor()
    End Sub

    Private Sub Add3_Click(sender As Object, e As EventArgs) Handles btAdd3.Click
        idDN2 = txtId2.Text
        Dim frm = New frmNLH
        frm.ShowDialog()
        txtId2_EditValueChanged(Nothing, Nothing)
        Exit Sub

        btAdd3.Enabled = False
        btDel3.Enabled = False

        GridView3.AddNewRow()
        'GridView1.OptionsView.NewItemRowPosition = DevExpress.XtraGrid.Views.Grid.NewItemRowPosition.Bottom
        Dim view = GridView3

        view.SetRowCellValue(view.FocusedRowHandle, "id2", txtId2.Text)
        Dim newRowHandle As Integer = GridView3.FocusedRowHandle
        GridView3.FocusedColumn = GridView3.Columns(2)
        GridView3.ShowEditor()
    End Sub

    Private Sub Del1_Click(sender As Object, e As EventArgs) Handles btDel1.Click
        With GridView1
            If .FocusedRowHandle >= 0 Then
                Dim maql As String = .GetRowCellValue(.FocusedRowHandle, "maquanly").ToString.Trim
                If maql.Length = 8 Then
                    MsgBox("Bạn không được xóa doanh nghiệp đã được cấp CODE", vbExclamation)
                    Exit Sub
                End If
                Dim val As Object = .GetRowCellValue(.FocusedRowHandle, "don_vi_de_nghi_cnhq_vn")
                If MsgBox("Xác nhận xóa đơn vị đề nghị CNHQ '" & val.ToString & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
                    .DeleteRow(.FocusedRowHandle)
                    Luu1()
                    btAdd1.Enabled = True
                    btDel1.Enabled = False
                End If
            End If
        End With
    End Sub
    Private Sub Del2_Click(sender As Object, e As EventArgs) Handles btDel2.Click
        With GridView2
            If .FocusedRowHandle >= 0 Then
                Dim val As Object = .GetRowCellValue(.FocusedRowHandle, "ten_don_vi_bao_phi")
                If MsgBox("Xác nhận xóa đơn vị báo phí '" & val.ToString & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
                    .DeleteRow(.FocusedRowHandle)
                    Luu2()
                    btAdd2.Enabled = True
                    btDel2.Enabled = False
                End If
            End If
        End With
    End Sub
    Private Sub Del3_Click(sender As Object, e As EventArgs) Handles btDel3.Click
        With GridView3
            If .FocusedRowHandle >= 0 Then
                Dim val As Object = .GetRowCellValue(.FocusedRowHandle, "nguoi_lien_he")
                If MsgBox("Xác nhận xóa người liên hệ '" & val.ToString & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
                    .DeleteRow(.FocusedRowHandle)
                    Luu3()
                    btAdd3.Enabled = True
                    btDel3.Enabled = False
                End If
            End If
        End With
    End Sub

    Private Sub Save1_Click(sender As Object, e As EventArgs) Handles btSave1.Click
        Luu1()
    End Sub
    Private Sub Save2_Click(sender As Object, e As EventArgs) Handles btSave2.Click
        Luu2()
    End Sub
    Private Sub Save3_Click(sender As Object, e As EventArgs) Handles btSave3.Click
        Luu3()
    End Sub
    Private Sub Luu1()
        Try
            GridView1.PostEditor()
            GridView1.UpdateCurrentRow()
            If dt1.GetChanges() IsNot Nothing Then
                adapter1.Update(dt1)
                dt1.AcceptChanges()
                dt1.Clear()
                adapter1.Fill(dt1)
                btAdd1.Enabled = True
                btSave1.Enabled = False
                UnSave1 = False
            End If
        Catch ex As Exception
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try
    End Sub

    Private Sub Luu2()
        Try
            GridView2.PostEditor()
            GridView2.UpdateCurrentRow()
            If dt2.GetChanges() IsNot Nothing Then
                adapter2.Update(dt2)
                dt2.AcceptChanges()
                dt2.Clear()
                adapter2.Fill(dt2)
                btAdd2.Enabled = True
                btSave2.Enabled = False
                UnSave2 = False
            End If

        Catch ex As Exception
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try
    End Sub

    Private Sub Luu3()
        Try
            GridView3.PostEditor()
            GridView3.UpdateCurrentRow()
            If dt3.GetChanges() IsNot Nothing Then
                adapter3.Update(dt3)
                dt3.AcceptChanges()
                dt3.Clear()
                adapter3.Fill(dt3)
                btAdd3.Enabled = True
                btSave3.Enabled = False
                UnSave3 = False
            End If

        Catch ex As Exception
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try
    End Sub

    Private Sub GridView1_RowDeleted(sender As Object, e As RowDeletedEventArgs) Handles GridView1.RowDeleted
        btSave1.Enabled = True
    End Sub
    Private Sub GridView2_RowDeleted(sender As Object, e As RowDeletedEventArgs) Handles GridView2.RowDeleted
        btSave2.Enabled = True
    End Sub
    Private Sub GridView3_RowDeleted(sender As Object, e As RowDeletedEventArgs) Handles GridView3.RowDeleted
        btSave3.Enabled = True
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub

    Private Sub GridView1_Click(sender As Object, e As EventArgs) Handles GridView1.Click
        btAdd1.Enabled = True
        BtSendEmail.Enabled = True
    End Sub

    Private Sub GridView1_RowCellClick(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellClickEventArgs) Handles GridView1.RowCellClick
        RowClicked = e.RowHandle
        btAdd1.Enabled = True
        btDel1.Enabled = quyendn
        If quyendn = False Then Exit Sub
        If e.Column.FieldName = "duyet" Then
            Dim duyet As String = GridView1.GetFocusedDisplayText()
            If duyet = "Chưa duyệt" Then
                If MsgBox($"DN này chưa được phê duyệt, bạn có muốn phê duyệt hay không?", vbYesNo) = vbYes Then
                    MyUpdateData($"UPDATE tbldn1 SET duyet ='Đã duyệt' WHERE id = {txtId1.Text}")
                    GridView1.SetFocusedRowCellValue("duyet", "Đã duyệt")
                End If
            End If

            If duyet = "Đã duyệt" Then
                If MsgBox($"DN này đã được phê duyệt, bạn có muốn bỏ phê duyệt hay không?", vbYesNo) = vbYes Then
                    MyUpdateData($"UPDATE tbldn1 SET duyet ='Chưa duyệt' WHERE id = {txtId1.Text}")
                    GridView1.SetFocusedRowCellValue("duyet", "Chưa duyệt")
                End If
            End If
        End If
    End Sub

    Private Sub GridView1_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles GridView1.RowCellStyle

        If e.RowHandle < 0 Then Exit Sub

        Dim view As GridView = CType(sender, GridView)
        If e.Column.FieldName = "duyet" Then
            Dim duyet As String = view.GetRowCellValue(e.RowHandle, "duyet").ToString

            If duyet = "Chưa duyệt" Then
                e.Appearance.BackColor = Color.OrangeRed
                Exit Sub
            End If

        End If
    End Sub

    Private Sub GridView2_RowCellClick(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellClickEventArgs) Handles GridView2.RowCellClick
        RowClicked = e.RowHandle
        btAdd2.Enabled = True
        btDel2.Enabled = quyendn

    End Sub
    Private Sub GridView3_RowCellClick(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellClickEventArgs) Handles GridView3.RowCellClick
        RowClicked = e.RowHandle
        btAdd3.Enabled = True
        btDel3.Enabled = quyendn
    End Sub

    Private Sub GridView1_FocusedRowChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) Handles GridView1.FocusedRowChanged
        GridView1.CloseEditor()
        GridView1.UpdateCurrentRow()
    End Sub
    Private Sub GridView2_FocusedRowChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) Handles GridView2.FocusedRowChanged
        GridView2.CloseEditor()
        GridView2.UpdateCurrentRow()
    End Sub
    Private Sub GridView3_FocusedRowChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) Handles GridView3.FocusedRowChanged
        GridView3.CloseEditor()
        GridView3.UpdateCurrentRow()
    End Sub

    Private Sub GridView1_CellValueChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs) Handles GridView1.CellValueChanged
        btSave1.Enabled = True
        UnSave1 = True
    End Sub
    Private Sub GridView2_CellValueChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs) Handles GridView2.CellValueChanged
        btSave2.Enabled = True
        UnSave2 = True
    End Sub
    Private Sub GridView3_CellValueChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs) Handles GridView3.CellValueChanged
        btSave3.Enabled = True
        UnSave3 = True
    End Sub

    Private Sub btAddFromDnCnhq_Click(sender As Object, e As EventArgs) Handles btAddFromDnCnhq.Click
        GridView2.AddNewRow()
        'GridView1.OptionsView.NewItemRowPosition = DevExpress.XtraGrid.Views.Grid.NewItemRowPosition.Bottom
        Dim view1 = GridView1
        Dim view2 = GridView2
        view2.SetRowCellValue(view2.FocusedRowHandle, "id1", txtId1.Text)
        view2.SetRowCellValue(view2.FocusedRowHandle, "ten_don_vi_bao_phi", view1.GetRowCellValue(view1.FocusedRowHandle, "don_vi_de_nghi_cnhq_vn"))
        view2.SetRowCellValue(view2.FocusedRowHandle, "ma_so_dn_bao_phi", view1.GetRowCellValue(view1.FocusedRowHandle, "ma_so_dn"))
        view2.SetRowCellValue(view2.FocusedRowHandle, "dia_chi_dkkd_don_vi_bao_phi", view1.GetRowCellValue(view1.FocusedRowHandle, "dia_chi_dang_ky_kinh_doanh"))
        view2.SetRowCellValue(view2.FocusedRowHandle, "email_dvbp", view1.GetRowCellValue(view1.FocusedRowHandle, "email_nhan_hoa_don"))
    End Sub

    Private Sub btExportExcel_Click(sender As Object, e As EventArgs) Handles btExportExcel.Click
        Dim sql1 As String = "Select * from tbldn1 Order by don_vi_de_nghi_cnhq_vn"
        MyDatatableToExcelMultiSheet({sql1}, {"DN ĐN CNHQ"})
    End Sub

    Private Sub BtCode_Click(sender As Object, e As EventArgs) Handles BtCode.Click
        tendn = LblTenDn.Text
        diachi = LblDiachi.Text
        Dim frm = New FrmCode
        frm.ShowDialog()
        TimerLoad.Enabled = NeedReload
        NeedReload = False
    End Sub

    Private Sub BtSendEmail_Click(sender As Object, e As EventArgs) Handles BtSendEmail.Click
        BtSendEmail.Enabled = False
        SendMailYeuCauCapCode(LblTenDn.Text)
    End Sub
End Class