Imports DevExpress.Data
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Views.Grid
Imports MySqlConnector

Public Class frmHangSanXuat
    Dim Them As Boolean = False
    Dim RowClicked As Integer
    Dim ColClicked As Integer
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable
    Dim UnSave As Boolean = False

    Private Sub frmHangSx_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        RadioButton1.Text = $"Áp dụng cho Hồ sơ: {sohoso}"
        RadioButton2.Text = $"Áp dụng cho Ký hiệu: {kyhieu}"
        btChon.Visible = UpdateHsx
        RadioButton1.Visible = UpdateHsx
        RadioButton2.Visible = UpdateHsx
        FormatGrid(GridView1)
        GridView1.FocusedRowHandle = RowClicked
        Dim sql1 As String = "SELECT id, hang_san_xuat_vn 'Hãng sản xuất - Tiếng Việt', hang_san_xuat_en 'Hãng sản xuất - Tiếng Anh'
        FROM tblhsx1 Order by hang_san_xuat_vn"
        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1)

        dt1 = New DataTable()
        adapter1.Fill(dt1)
        GridControl1.DataSource = dt1
        With GridView1
            .Columns("id").Visible = False
            .Columns("Hãng sản xuất - Tiếng Việt").Width = 90
        End With
        For i As Integer = 1 To dt1.Columns.Count - 1
            If dt1.Columns(i).DataType.ToString <> "System.DateTime" Then
                AddRepoMemo(GridControl1, GridView1, i)
            Else
                AddRepoDate(GridControl1, GridView1, i)
            End If
        Next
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
            Dim val As Object = GridView1.GetRowCellValue(GridView1.FocusedRowHandle, "Hãng sản xuất - Tiếng Việt")
            If MsgBox("Xác nhận xóa hãng sản xuất '" & val.ToString & "' khỏi cơ sở dữ liệu?", vbYesNo) = vbYes Then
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
        btEdit1.Enabled = True
        btDel1.Enabled = True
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
        ' Kiểm tra cột
        If e.Column.FieldName = "Ghi chú QCVN" Then
            Dim view As GridView = CType(sender, GridView)
            Dim qcvn As String = Convert.ToString(view.GetRowCellValue(e.RowHandle, "QCVN"))
            qcvn = $"'{qcvn.Replace(", ", ",").Replace(",", "','")}'"
            Dim sql As String = $"SELECT TRIM(ghichu) ghichu FROM tblqcvn WHERE qcvn IN ({qcvn}) AND ghichu is not null ORDER BY qcvn"
            Dim repoCombo As RepositoryItemCheckedComboBoxEdit = AddRepoComboChecked(sql, "ghichu", Chr(10))
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Tên ĐVĐK - Tiếng Việt" Then
            Dim sql As String = $"SELECT DISTINCT ten_don_vi_do_kiem_vn FROM tbldvdk ORDER BY ten_don_vi_do_kiem_vn"
            Dim repoCombo As RepositoryItemCheckedComboBoxEdit = AddRepoComboChecked(sql, "ten_don_vi_do_kiem_vn", "#"c)
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Tên ĐVĐK - Tiếng Anh" Then
            Dim view As GridView = CType(sender, GridView)
            Dim dvdk As String = Convert.ToString(view.GetRowCellValue(e.RowHandle, "Tên ĐVĐK - Tiếng Việt"))
            dvdk = $"'{dvdk.Replace("# ", "#").Replace("#", "','")}'"
            Dim sql As String = $"SELECT ten_don_vi_do_kiem_en FROM tbldvdk WHERE ten_don_vi_do_kiem_vn IN ({dvdk}) AND ten_don_vi_do_kiem_en is not null ORDER BY ten_don_vi_do_kiem_vn"
            Dim repoCombo As RepositoryItemCheckedComboBoxEdit = AddRepoComboChecked(sql, "ten_don_vi_do_kiem_en", "#"c)
            e.RepositoryItem = repoCombo
        End If

        If e.Column.FieldName = "Loại chứng chỉ" Then
            Dim sql As String = $"SELECT loai_chung_chi FROM tblloaicc ORDER BY id"
            Dim repoCombo As RepositoryItemComboBox = AddRepoCombo(sql, "loai_chung_chi", DevExpress.XtraEditors.Controls.TextEditStyles.Standard)
            e.RepositoryItem = repoCombo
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

    Private Sub btChon_Click(sender As Object, e As EventArgs) Handles btChon.Click
        Dim hsxvn As String = GridView1.GetFocusedRowCellValue("Hãng sản xuất - Tiếng Việt").ToString
        Dim hsxen As String = GridView1.GetFocusedRowCellValue("Hãng sản xuất - Tiếng Anh").ToString
        Dim sql As String = $"UPDATE tblcnhq SET hang_san_xuat_vn='{hsxvn}',hang_san_xuat_en='{hsxen}' WHERE id={sogcn}"
        If RadioButton1.Checked = True Then
            sql = $"UPDATE tblcnhq SET hang_san_xuat_vn='{hsxvn}',hang_san_xuat_en='{hsxen}' WHERE so_ho_so='{sohoso}'"
        End If
        Debug.Print(sql)
        MyUpdateData(sql)
        NeedReload = True
        Me.Close()
    End Sub
End Class