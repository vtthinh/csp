Imports MySqlConnector

Public Class frmHoaDon
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable
    Dim sql1 As String
    Dim mien As String = $"ma_i='{ma_i}'"

    Private Sub frmHoaDon_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        FormatGrid(GridView1, True, True)
    End Sub

    Private Sub Luu()
        Try
            GridView1.PostEditor()
            GridView1.UpdateCurrentRow()

            If dt1.GetChanges() IsNot Nothing Then
                adapter1.Update(dt1)
                dt1.AcceptChanges()
                dt1.Clear()
                adapter1.Fill(dt1)
                btDaNopPhi.Enabled = False
            End If

        Catch ex As Exception
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub

    Private Sub GridView1_CellValueChanged(sender As Object, e As DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs) Handles GridView1.CellValueChanged
        btDaNopPhi.Enabled = True
    End Sub

    Private Sub btHoanThanh_Click(sender As Object, e As EventArgs) Handles btDaNopPhi.Click
        Cursor = Cursors.WaitCursor
        For i As Integer = 0 To GridView1.RowCount - 1
            With GridView1
                Dim sotbp As String = .GetRowCellValue(i, "Số thông báo phí").ToString
                Dim sohd As String = .GetRowCellValue(i, "Số hóa đơn").ToString
                Dim ngayhd As String = .GetRowCellValue(i, "Ngày hóa đơn").ToString
                Dim so_ho_so As String = .GetRowCellValue(i, "Số hồ sơ").ToString

                If sohd.Trim <> "" AndAlso ngayhd.Trim <> "" Then
                    Dim WHERE As String = $"so_thong_bao_nop_tien='{sotbp}'"
                    If sotbp = "" Then
                        WHERE = $"so_ho_so='{so_ho_so}'"
                    End If
                    ngayhd = $"{Convert.ToDateTime(.GetRowCellValue(i, "Ngày hóa đơn")):yyyy-MM-dd}"
                    sql1 = $"UPDATE tblcnhq SET trang_thai= 'Đã nộp phí',so_hoa_don='{sohd}',ngay_hoa_don='{ngayhd}',thanhtoan='{cbHttt.Text}' WHERE {WHERE}"
                    MyUpdateData(sql1)
                    savelog($"Xác nhận đã nộp phí cho số TBP {sotbp}", "CNHQ")
                End If

                NeedReload = True
                Me.Close()
            End With
        Next
        Cursor = Cursors.Arrow
    End Sub

    Private Sub OptAll_CheckedChanged(sender As Object, e As EventArgs) Handles OptAll.CheckedChanged, OptMien.CheckedChanged
        If OptAll.Checked = True Then
            mien = $"ma_i IS NOT NULL"
        Else
            mien = $"ma_i='{ma_i}'"
        End If
        TimerLoad.Enabled = True
    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        sql1 = $"SELECT DISTINCT
            c.so_ho_so AS 'Số hồ sơ',
            c.ten_don_vi_bao_phi AS 'Tên đơn vị báo phí',
            c.so_thong_bao_nop_tien AS 'Số thông báo phí',
            k.so_tb_2 AS 'Số thông báo phí 2',
            c.so_hoa_don AS 'Số hóa đơn',
            c.ngay_hoa_don AS 'Ngày hóa đơn',
            IFNULL(b.tong_thanhtien, 0) AS 'Tổng phí',
            c.trang_thai AS 'Trạng thái hồ sơ',
            c.hinhthuc AS 'Hình thức'
        FROM tblcnhq c 
        LEFT JOIN (
            SELECT sothongbaonoptien, SUM(thanhtien) AS tong_thanhtien
            FROM tblbaophi 
            WHERE Tick = 1 AND sothongbaonoptien IS NOT NULL AND sothongbaonoptien <> ''
            GROUP BY sothongbaonoptien
        ) b ON b.sothongbaonoptien = c.so_thong_bao_nop_tien
        LEFT JOIN (
            SELECT idpheduyet, GROUP_CONCAT(DISTINCT sothongbaonoptien SEPARATOR '; ') AS so_tb_2
            FROM tblbaophi 
            WHERE sothongbaonoptien NOT LIKE '%DT' AND idpheduyet IS NOT NULL
            GROUP BY idpheduyet
        ) k ON k.idpheduyet = c.idpheduyet
        WHERE ({mien}) 
          AND TRIM(c.trang_thai) IN ('Hoàn thành', 'Chờ nộp phí') 
        ORDER BY c.so_thong_bao_nop_tien IS NULL, c.so_thong_bao_nop_tien"
        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1)

        dt1 = New DataTable()
        adapter1.Fill(dt1)
        GridControl1.DataSource = dt1
        bindControl(lblShs, dt1, "Số hồ sơ")
        bindControl(lblTbp, dt1, "Số thông báo phí")
        bindControl(lblSoHd, dt1, "Số hóa đơn")
        bindControl(lblNgayHd, dt1, "Ngày hóa đơn")

        With GridView1
            .Columns(0).OptionsColumn.AllowEdit = False : .Columns(0).Width = 100 : .Columns(0).OptionsColumn.FixedWidth = True
            .Columns(1).OptionsColumn.AllowEdit = False : .Columns(1).Width = 180 : .Columns(1).OptionsColumn.FixedWidth = False
            .Columns(2).OptionsColumn.AllowEdit = False : .Columns(2).Width = 120 : .Columns(2).OptionsColumn.FixedWidth = True
            .Columns(3).OptionsColumn.AllowEdit = False : .Columns(3).Width = 120 : .Columns(3).OptionsColumn.FixedWidth = True
            .Columns(4).OptionsColumn.AllowEdit = OptMien.Checked
            .Columns(5).OptionsColumn.AllowEdit = OptMien.Checked
            .Columns(6).OptionsColumn.AllowEdit = False : .Columns(5).Width = 100 : .Columns(5).OptionsColumn.FixedWidth = True
            .Columns(7).OptionsColumn.AllowEdit = False : .Columns(6).Width = 100 : .Columns(6).OptionsColumn.FixedWidth = True
            .Columns(8).OptionsColumn.AllowEdit = False
            .ActiveFilterString = $"[Trạng thái hồ sơ] = 'Chờ nộp phí'"
        End With
        With GridView1.Columns("Tổng phí")
            .DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
            .DisplayFormat.FormatString = "n0"
        End With
        btDaNopPhi.Enabled = OptMien.Checked
    End Sub
End Class