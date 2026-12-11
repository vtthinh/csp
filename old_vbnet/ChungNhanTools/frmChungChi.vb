Imports DevExpress.Data
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Views.Grid
Imports MySqlConnector

Public Class frmChungChi
    Dim Them As Boolean = False
    Dim RowClicked As Integer
    Dim ColClicked As Integer
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable
    Dim UnSave As Boolean = False

    Private Sub frmHangSx_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        FormatGrid(GridView1)
        GridView1.FocusedRowHandle = RowClicked
        Dim sql1 As String = "SELECT id,so_gcn_iso_pt1 'Số GCN chứng chỉ',
        ngay_cap_iso_pt1 'Ngày cấp ISO',ngay_het_han_iso_pt1 'Ngày hết hạn ISO',to_chuc_cap_iso_pt1 'Tổ chức cấp',DATEDIFF(`ngay_het_han_iso_pt1`, CURDATE()) AS 'Số ngày còn lại',nha_may_san_xuat 'Nhà máy sản xuất', dia_chi_noi_san_xuat 'Địa chỉ nơi sản xuất',
        loai_chung_chi 'Loại chứng chỉ',duyet 'Trạng thái'
        FROM tblchungchi Order by so_gcn_iso_pt1"
        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1)
        btAdd1.Enabled = True
        btEdit1.Enabled = quyeniso
        btDel1.Enabled = quyeniso
        dt1 = New DataTable()
        adapter1.Fill(dt1)
        GridControl1.DataSource = dt1
        With GridView1
            .Columns("id").Visible = False
            .Columns("Số GCN chứng chỉ").Width = 90
            .Columns("Địa chỉ nơi sản xuất").Width = 150
        End With
        For i As Integer = 1 To dt1.Columns.Count - 1
            If dt1.Columns(i).DataType.ToString <> "System.DateTime" Then
                AddRepoMemo(GridControl1, GridView1, i)
            Else
                AddRepoDate(GridControl1, GridView1, i)
            End If
        Next
        BtDuyet.Enabled = quyeniso
        'GridView1.OptionsView.NewItemRowPosition = NewItemRowPosition.Top
        Me.KeyPreview = True
    End Sub

    Private Sub frmHangSx_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        If UnSave = True Then
            If MsgBox("Các thay đổi chưa được lưu, bạn có muốn lưu không?", vbYesNo) = MsgBoxResult.Yes Then
                Luu()
            End If
        End If
    End Sub

    Private Sub GridLookUpEdit_Enter(ByVal sender As Object, ByVal e As EventArgs)
        BeginInvoke(New MethodInvoker(Sub() CType(sender, GridLookUpEdit).ShowPopup()))
    End Sub

    Private Sub ComboBoxEdit_Enter(ByVal sender As Object, ByVal e As EventArgs)
        BeginInvoke(New MethodInvoker(Sub() CType(sender, ComboBoxEdit).ShowPopup()))
    End Sub

    Private Sub Add1_Click(sender As Object, e As EventArgs) Handles btAdd1.Click
        btAdd1.Enabled = False
        btEdit1.Enabled = False
        btDel1.Enabled = False
        GridView1.OptionsBehavior.Editable = True
        GridView1.AddNewRow()
        'GridView1.OptionsView.NewItemRowPosition = DevExpress.XtraGrid.Views.Grid.NewItemRowPosition.Bottom
        Dim newRowHandle As Integer = GridView1.FocusedRowHandle
        GridView1.FocusedColumn = GridView1.VisibleColumns(0)
        GridView1.ShowEditor()
        If quyeniso = False Then
            GridView1.SetFocusedRowCellValue("Trạng thái", "Chưa duyệt")
        Else
            GridView1.SetFocusedRowCellValue("Trạng thái", "Đã duyệt")
        End If
        GridView1.Columns("Trạng thái").OptionsColumn.AllowEdit = False
    End Sub

    Private Sub Edit1_Click(sender As Object, e As EventArgs) Handles btEdit1.Click
        btAdd1.Enabled = False
        btEdit1.Enabled = False
        btDel1.Enabled = False
        btCancel1.Enabled = True
        GridView1.OptionsBehavior.Editable = True
        Dim newRowHandle As Integer = GridView1.FocusedRowHandle
        GridView1.FocusedColumn = GridView1.Columns(ColClicked)
        GridView1.ShowEditor()

    End Sub

    Private Sub Del1_Click(sender As Object, e As EventArgs) Handles btDel1.Click
        If GridView1.FocusedRowHandle >= 0 Then
            Dim val As Object = GridView1.GetRowCellValue(GridView1.FocusedRowHandle, "Số GCN chứng chỉ")
            If MsgBox("Xác nhận xóa Số GCN chứng chỉ '" & val.ToString & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
                GridView1.DeleteRow(GridView1.FocusedRowHandle)
                Luu()
                btAdd1.Enabled = True
                btEdit1.Enabled = False
                btDel1.Enabled = False
            End If
        End If
    End Sub

    Private Sub Save1_Click(sender As Object, e As EventArgs) Handles btSave1.Click
        Luu()
    End Sub

    Private Sub Luu()
        Try
            GridView1.PostEditor()
            GridView1.UpdateCurrentRow()
            GridView1.OptionsBehavior.Editable = False
            If dt1.GetChanges() IsNot Nothing Then
                adapter1.Update(dt1)
                dt1.AcceptChanges()
                dt1.Clear()
                adapter1.Fill(dt1)
                btSave1.Enabled = False
                UnSave = False
            End If

        Catch ex As Exception
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try
    End Sub

    Private Sub GridView1_RowDeleted(sender As Object, e As RowDeletedEventArgs) Handles GridView1.RowDeleted
        btSave1.Enabled = True
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub

    Private Sub GridView1_RowCellClick(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellClickEventArgs) Handles GridView1.RowCellClick
        RowClicked = e.RowHandle
        ColClicked = e.Column.ColumnHandle
        btAdd1.Enabled = True
        btEdit1.Enabled = quyeniso
        btDel1.Enabled = quyeniso
    End Sub

    Private Sub GridView1_FocusedRowChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.FocusedRowChangedEventArgs) Handles GridView1.FocusedRowChanged
        GridView1.CloseEditor()
        GridView1.UpdateCurrentRow()
    End Sub

    Private Sub GridView1_CellValueChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs) Handles GridView1.CellValueChanged
        btSave1.Enabled = True
        btCancel1.Enabled = True
        UnSave = True
    End Sub

    Private Sub GridView1_CustomRowCellEditForEditing(sender As Object, e As CustomRowCellEditEventArgs) Handles GridView1.CustomRowCellEditForEditing
        If e.Column.FieldName = "Loại chứng chỉ" Then
            Dim sql As String = $"SELECT loai_chung_chi FROM tblloaicc ORDER BY id"
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo(sql, "loai_chung_chi", DevExpress.XtraEditors.Controls.TextEditStyles.Standard)
            e.RepositoryItem = repoCombo
        End If
    End Sub
    Private Sub GridView1_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles GridView1.RowCellStyle
        If e.RowHandle < 0 Then Exit Sub
        Dim view As GridView = CType(sender, GridView)

        If e.Column.FieldName = "Số ngày còn lại" Then
            Dim cellValue As Object = view.GetRowCellValue(e.RowHandle, e.Column)
            If IsNumeric(cellValue) = True Then
                Select Case Convert.ToDouble(cellValue)
                    Case <= 0
                        e.Appearance.BackColor = System.Drawing.Color.OrangeRed
                    Case < 50
                        e.Appearance.BackColor = System.Drawing.Color.Yellow
                End Select
            End If
        End If
    End Sub
    Private Sub frmHangSx_KeyDown(sender As Object, e As KeyEventArgs) Handles Me.KeyDown
        If e.Control AndAlso e.KeyCode = Keys.S Then
            e.SuppressKeyPress = True
            Luu()
        End If
    End Sub

    Private Sub btCancel_Click(sender As Object, e As EventArgs) Handles btCancel1.Click
        GridView1.OptionsBehavior.Editable = False
        GridView1.CloseEditor()
        GridView1.UpdateCurrentRow()

        Dim dt As DataTable = CType(GridControl1.DataSource, DataTable)
        dt.RejectChanges()

        GridView1.RefreshData()
        UnSave = False
        btSave1.Enabled = False
        btAdd1.Enabled = True
        btEdit1.Enabled = False
        btDel1.Enabled = False
        btCancel1.Enabled = False
    End Sub

    Private Sub btExit_Click(sender As Object, e As EventArgs) Handles btExit.Click
        Me.Close()
    End Sub

    Private Sub btExportExcel_Click(sender As Object, e As EventArgs) Handles btExportExcel.Click
        Dim sql As String = "SELECT * FROM tblchungchi ORDER BY id"
        MyDatatableToExcelMultiSheet({sql}, {"Data"})
    End Sub

    Private Sub BtDuyet_Click(sender As Object, e As EventArgs) Handles BtDuyet.Click
        If GridView1.FocusedRowHandle >= 0 Then
            Dim val As Object = GridView1.GetRowCellValue(GridView1.FocusedRowHandle, "Số GCN chứng chỉ")
            If MsgBox("Xác nhận duyệt Số GCN chứng chỉ '" & val.ToString & "'?", vbYesNo) = vbYes Then
                MyUpdateData($"UPDATE tblchungchi SET duyet= 'Đã duyệt' WHERE so_gcn_iso_pt1='{val}'")
                btAdd1.Enabled = True
                btEdit1.Enabled = False
                btDel1.Enabled = False
            End If
        End If
    End Sub
End Class