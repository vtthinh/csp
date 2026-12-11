Imports MySqlConnector

Public Class frmPheDuyet
    Dim adapter1 As MySqlDataAdapter
    Dim builder1 As MySqlCommandBuilder
    Dim dt1 As DataTable
    Dim TongSp As Integer = 0
    Dim last_nnnn As Integer = 0
    Dim last_tbp As Integer = 0
    Dim lastSoTbp As String = ""
    Dim SoTbp As String = ""
    Dim ngay_cap As Date = Now.Date

    Private Sub frmPheDuyet_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim sql1 As String = $"SELECT id,`Chọn`, so_ho_so 'Số hồ sơ',ten_san_pham_vn 'Tên sản phẩm',
            ky_hieu 'Ký hiệu',cap_gcn 'Cấp GCN',cap_tbp 'Cấp TBP',
            ma_i 'Mã I',so_lan_thu_hoi_pd,
            loaihinh_cnhq 'Mã S',
            ma_nhom_san_pham_ppp 'Mã PPP', 
            ma_nguon_goc_tl 'Mã TL',
            so_gcn 'Số GCN',ngay_cap_gcn 'Ngày cấp GCN',ngay_het_han_gcn 'Ngày hết hạn',so_thong_bao_nop_tien 'Số TBP',ngay_tbp 'Ngày TBP',
            trang_thai 'Trạng thái hồ sơ',nguoi_tham_dinh_2 'Người TĐTT'
            From tblcnhq Where so_ho_so ='{sohoso}' AND idpheduyet='{idpheduyet}'"
        lastSoTbp = MyGetOneValue($"SELECT so_thong_bao_nop_tien From tblcnhq Where so_ho_so ='{sohoso}' AND idpheduyet='{idpheduyet}' AND so_thong_bao_nop_tien IS NOT NULL").ToString
        adapter1 = New MySqlDataAdapter(sql1, conn)
        builder1 = New MySqlCommandBuilder(adapter1)
        dt1 = New DataTable()
        adapter1.Fill(dt1)
        If dt1.Rows.Count > 0 Then
            Dim ma_i As String = dt1.Rows(0).Item("Mã I").ToString
            Dim sohs As String() = Split(sohoso, "/")
            If sohs(sohs.Length - 1) = "TEST" Then
                last_nnnn = CInt(MyGetOneValue($"SELECT SUBSTRING(MAX(so_gcn),2,4) FROM tblcnhq WHERE RIGHT(so_ho_so,4)='TEST' AND  LEFT(so_gcn,5) REGEXP '^[Q][0-9]{{4}}$'",, True))
                last_tbp = CInt(MyGetOneValue($"SELECT SUBSTRING(MAX(so_thong_bao_nop_tien),1,4) FROM tblcnhq WHERE RIGHT(so_ho_so,4)='TEST' AND  RIGHT(so_thong_bao_nop_tien,2) = 'TT'",, True))
            Else
                last_nnnn = CInt(MyGetOneValue($"SELECT SUBSTRING(MAX(so_gcn),2,4) FROM tblcnhq WHERE ma_i='{ma_i}' AND YEAR(ngay_cap_gcn)=YEAR(NOW()) AND LEFT(so_gcn,5) REGEXP '^[ABC][0-9]{{4}}$'",, True))
                last_tbp = CInt(MyGetOneValue($"SELECT SUBSTRING(MAX(so_thong_bao_nop_tien),1,4) FROM tblcnhq WHERE ma_i='{ma_i}' AND YEAR(ngay_tbp)=YEAR(NOW()) AND RIGHT(so_thong_bao_nop_tien,2) NOT IN('DT') AND LEFT(so_thong_bao_nop_tien,4) REGEXP '^[0-9]{{4}}$'",, True))
            End If

            Select Case ngay_cap.DayOfWeek
                Case DayOfWeek.Saturday
                    ngay_cap = ngay_cap.AddDays(-1)
                Case DayOfWeek.Sunday
                    ngay_cap = ngay_cap.AddDays(-2)
            End Select
            Dim mien As String
            Select Case ma_i
                Case "A"
                    mien = "MB"
                Case "B"
                    mien = "MN"
                Case "C"
                    mien = "MT"
                Case Else
                    mien = "NA"
            End Select
            If mien = "NA" Then
                MsgBox($"Kiểm tra lại, mã i ({ma_i}) không phải là (A,B,C)", vbExclamation)
                Exit Sub
            End If
            SoTbp = $"{(last_tbp + 1):0000}/{ngay_cap.Year}/BP-{mien}"
            Dim ngay_het_han_gcn As String = dt1.Rows(0).Item("Ngày hết hạn").ToString
            If sohs(sohs.Length - 1) = "TEST" Then
                ma_i = "Q"
                SoTbp = $"{(last_tbp + 1):0000}/{ngay_cap.Year}/BP-TT"
            End If
            GridControl1.DataSource = dt1
            bindControl(lblSoHs, dt1, "Số hồ sơ")
            bindControl(lblTenSp, dt1, "Tên sản phẩm")
            FormatGrid(GridView1, True, False)
            With GridView1
                .Columns(0).Visible = False
                .Columns(2).Visible = False
                .Columns(3).Visible = False

                If quyentdtt = True Then
                    .Columns(1).Width = 40 : .Columns(1).OptionsColumn.FixedWidth = True : .Columns(1).OptionsColumn.AllowEdit = False
                    .Columns(5).OptionsColumn.AllowEdit = False
                    .Columns(6).OptionsColumn.AllowEdit = False
                Else
                    .Columns(1).Width = 40 : .Columns(1).OptionsColumn.FixedWidth = True
                    .Columns(5).OptionsColumn.AllowEdit = True
                    .Columns(6).OptionsColumn.AllowEdit = False
                End If

                .Columns(4).Width = 90 : .Columns(4).OptionsColumn.FixedWidth = True : .Columns(4).OptionsColumn.AllowEdit = False
                .Columns(5).Width = 60 : .Columns(5).OptionsColumn.FixedWidth = True
                .Columns(6).Width = 60 : .Columns(6).OptionsColumn.FixedWidth = True

                If CapGcn = True Then
                    .Columns("Mã I").Width = 50
                    .Columns("Mã I").OptionsColumn.FixedWidth = True
                    .Columns("Mã I").OptionsColumn.AllowEdit = False
                Else
                    .Columns("Mã I").Visible = False
                End If

                .Columns("Mã S").Width = 50 : .Columns("Mã S").OptionsColumn.FixedWidth = True : .Columns("Mã S").OptionsColumn.AllowEdit = False
                .Columns("Mã PPP").Width = 50 : .Columns("Mã PPP").OptionsColumn.FixedWidth = True : .Columns("Mã PPP").OptionsColumn.AllowEdit = False
                .Columns("Mã TL").Width = 50 : .Columns("Mã TL").OptionsColumn.FixedWidth = True : .Columns("Mã TL").OptionsColumn.AllowEdit = False
                .Columns("Số GCN").Width = 120 : .Columns("Số GCN").OptionsColumn.FixedWidth = True : .Columns("Số GCN").OptionsColumn.AllowEdit = False

                If quyentdtt = True Then
                    .Columns("Ngày cấp GCN").Width = 100 : .Columns("Ngày cấp GCN").OptionsColumn.FixedWidth = True : .Columns("Ngày cấp GCN").OptionsColumn.AllowEdit = False
                    .Columns("Ngày hết hạn").Width = 100 : .Columns("Ngày hết hạn").OptionsColumn.FixedWidth = True
                    .Columns("Số TBP").Width = 100 : .Columns("Số TBP").OptionsColumn.FixedWidth = True
                    .Columns("Ngày TBP").Width = 100 : .Columns("Ngày TBP").OptionsColumn.FixedWidth = True
                    .Columns("so_lan_thu_hoi_pd").Visible = False
                    Dim ind As Integer = 0
                    For i As Integer = 0 To .RowCount - 1
                        Dim chon As Boolean = Convert.ToBoolean(GridView1.GetRowCellValue(i, "Chọn"))
                        Dim cap_gcn As Boolean = Convert.ToBoolean(GridView1.GetRowCellValue(i, "Cấp GCN"))
                        Dim cap_tbp As Boolean = Convert.ToBoolean(GridView1.GetRowCellValue(i, "Cấp TBP"))
                        Dim ma_s As String = Convert.ToString(GridView1.GetRowCellValue(i, "Mã S"))
                        Dim ma_ppp As String = Convert.ToString(GridView1.GetRowCellValue(i, "Mã PPP"))
                        Dim ma_tl As String = Convert.ToString(GridView1.GetRowCellValue(i, "Mã TL"))
                        Dim ngay_cap_gcn As String = Convert.ToString(GridView1.GetRowCellValue(i, "Ngày cấp GCN"))
                        Dim ngay_cap_tbp As String = Convert.ToString(GridView1.GetRowCellValue(i, "Ngày TBP"))
                        Dim so_lan_thu_hoi_pd As String = Convert.ToString(GridView1.GetRowCellValue(i, "so_lan_thu_hoi_pd"))
                        If chon = False Then
                            .SetRowCellValue(i, "Chọn", True)
                            chon = True
                        End If
                        If chon = True Then
                            If cap_gcn = True Then
                                ind += 1
                                If so_lan_thu_hoi_pd = "0" OrElse ngay_cap_gcn = "" Then
                                    .SetRowCellValue(i, "Ngày cấp GCN", ngay_cap)

                                    Dim ngay_het_han As String = dt1.Rows(i).Item("Ngày hết hạn").ToString

                                    If ngay_het_han = "" Then
                                        If phuongthuc = "1" Then
                                            .SetRowCellValue(i, "Ngày hết hạn", ngay_cap.AddYears(3))
                                        End If
                                        If phuongthuc = "3" Then
                                            .SetRowCellValue(i, "Ngày hết hạn", ngay_cap.AddYears(5).AddDays(-1))
                                        End If
                                    Else
                                        '.SetRowCellValue(i, "Ngày hết hạn", ngay_het_han)
                                    End If
                                    Dim sogcn As String = $"{ma_i}{(last_nnnn + ind):0000}{ngay_cap:ddMMyy}{ma_s}{ma_ppp}{ma_tl}"
                                    .SetRowCellValue(i, "Số GCN", sogcn)
                                End If
                                If cap_tbp = True Then
                                    If so_lan_thu_hoi_pd = "0" Then
                                        .SetRowCellValue(i, "Số TBP", SoTbp)
                                        .SetRowCellValue(i, "Ngày TBP", ngay_cap)
                                    End If
                                    .SetRowCellValue(i, "Trạng thái hồ sơ", "Cấp GCN, cấp TBP")
                                Else
                                    .SetRowCellValue(i, "Trạng thái hồ sơ", "Cấp GCN, không cấp TBP")
                                End If
                            Else
                                If cap_tbp = True OrElse ngay_cap_tbp = "" Then
                                    If so_lan_thu_hoi_pd = "0" Then
                                        .SetRowCellValue(i, "Số TBP", SoTbp)
                                        .SetRowCellValue(i, "Ngày TBP", ngay_cap)
                                    End If
                                    .SetRowCellValue(i, "Trạng thái hồ sơ", "Không cấp GCN, cấp TBP")
                                Else
                                    .SetRowCellValue(i, "Trạng thái hồ sơ", "Tạm dừng xử lý")
                                End If
                            End If
                            .SetRowCellValue(i, "Người TĐTT", hoten)
                        End If
                    Next
                    .Columns("Số TBP").OptionsColumn.AllowEdit = False
                    .Columns("Ngày TBP").OptionsColumn.AllowEdit = False
                    .Columns("Ngày hết hạn").OptionsColumn.AllowEdit = False
                    .Columns("Trạng thái hồ sơ").OptionsColumn.AllowEdit = False
                    .Columns("Người TĐTT").OptionsColumn.AllowEdit = False
                Else

                End If
            End With
        End If
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click

    End Sub
    Private Sub GridView1_RowCellStyle(sender As Object, e As DevExpress.XtraGrid.Views.Grid.RowCellStyleEventArgs) Handles GridView1.RowCellStyle
        If e.RowHandle < 0 Then Exit Sub
        Dim view As DevExpress.XtraGrid.Views.Grid.GridView = CType(sender, DevExpress.XtraGrid.Views.Grid.GridView)

        If e.Column.OptionsColumn.AllowEdit = True Then
            e.Appearance.BackColor = Color.GreenYellow
            e.Appearance.ForeColor = Color.White
        End If
    End Sub

    Private Function Luu() As Boolean
        Try
            GridView1.PostEditor()
            GridView1.UpdateCurrentRow()

            If dt1.GetChanges() IsNot Nothing Then
                adapter1.Update(dt1)
                dt1.AcceptChanges()
                dt1.Clear()
                adapter1.Fill(dt1)
            End If
            Return True
        Catch ex As Exception
            Return False
            MsgBox("Lỗi khi lưu: " & ex.Message, vbExclamation)
        End Try
    End Function

    Private Sub btPheDuyet_Click(sender As Object, e As EventArgs) Handles btPheDuyet.Click
        TongSp = GridView1.RowCount
        If TongSp = 0 Then
            MsgBox("Bạn chưa chọn sản phẩm nào!", vbInformation)
        Else
            For i As Integer = 0 To GridView1.RowCount - 1
                Dim cap_gcn As Boolean = Convert.ToBoolean(GridView1.GetRowCellValue(i, "Cấp GCN"))
                Dim cap_tbp As Boolean = Convert.ToBoolean(GridView1.GetRowCellValue(i, "Cấp TBP"))
                Dim ngay_cap_gcn As String = Convert.ToString(GridView1.GetRowCellValue(i, "Ngày cấp GCN"))
                Dim ngay_het_han As String = Convert.ToString(GridView1.GetRowCellValue(i, "Ngày hết hạn"))
                Dim ngay_cap_tbp As String = Convert.ToString(GridView1.GetRowCellValue(i, "Ngày TBP"))
                If phuongthuc = "3" AndAlso cap_gcn = True Then
                    If ngay_het_han = "" Then
                        MsgBox("Ngày hết hạn không đúng, vui lòng kiểm tra lại!", vbInformation)
                        GoTo Kt
                    End If
                End If
            Next
            Luu()
            MyUpdateData($"INSERT INTO tblbaophi(Tick, stt, loaiphi, dongia, ghichu, soluong, thanhtien, sl1, dot1, sl2, dot2, sohoso, 
            sothongbaonoptien, ngay_tbp, idpheduyet) SELECT Tick, stt, loaiphi, dongia, ghichu, soluong, thanhtien, sl1, dot1, sl2, dot2, sohoso, 
            '{SoTbp}', '{ngay_cap:yyyy-MM-dd}', idpheduyet FROM tblbaophi WHERE sothongbaonoptien='{lastSoTbp}'")

            Dim sql As String = $"Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) 
            SELECT id,so_ho_so,'Nhất trí','{hoten}' FROM tblcnhq WHERE idpheduyet ='{idpheduyet}'"
            'Debug.Print(sql)
            NeedReload = MyUpdateData(sql)

            savelog($"Phê duyệt hồ sơ {sohoso}", "CNHQ")
            MsgBox($"Đã phê duyệt {TongSp} sản phẩm thành công!", vbInformation)
Kt:
            Me.Close()
        End If
    End Sub

    Private Sub btReject_Click(sender As Object, e As EventArgs) Handles btReject.Click
        If txtLyDo.Text = "" Or txtLyDo.Text = "Không nhất trí, đề nghị sửa lại các lỗi sau:" Then
            MsgBox("Bạn phải nhập lý do không nhất trí!", vbInformation)
            Exit Sub
        End If
        Dim sql As String = $"UPDATE tblcnhq SET trang_thai='Không nhất trí',dadoc = 0 WHERE so_ho_so ='{sohoso}' AND idpheduyet='{idpheduyet}';
           Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien) Select id,so_ho_so,'Không nhất trí. {txtLyDo.Text.Replace("'", "")}','{hoten}' 
           From tblcnhq Where so_ho_so ='{sohoso}' AND idpheduyet='{idpheduyet}'"
        NeedReload = MyUpdateData(sql)
        Me.Close()
    End Sub
End Class