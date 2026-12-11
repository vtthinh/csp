Public Class FrmCode
    Dim maquanly1 As String
    Dim maquanly2 As String
    Dim UpdateNgayInCode As Boolean = False

    Private Sub FrmCode_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LblTenDn.Text = tendn
        diachi = diachi.ToLower.Replace("tp.", "").Replace("tp", "").Replace("việt nam", "").Trim.TrimEnd(","c)
        Dim diachis As String() = Split(diachi, ",")
        Dim tinh As String = diachis(diachis.Length - 1).Trim.TrimEnd("."c).ToLower
        tinh = tinh.Replace("thành phố", "").Replace("tỉnh", "").Trim

        maquanly1 = MyGetOneValue($"SELECT RIGHT(maquanly,5) AS maquanly FROM tbldn1 WHERE LEFT(maquanly,1) IN('A','B','C') ORDER BY RIGHT(maquanly,5) DESC LIMIT 1",, True).ToString
        maquanly2 = MyGetOneValue($"SELECT RIGHT(maquanly,5) AS maquanly FROM tbldn1 WHERE LEFT(maquanly,1) IN('I') ORDER BY RIGHT(maquanly,5) DESC LIMIT 1",, True).ToString
        LblNote.Text = $"CODE lớn nhất đơn vị trong nước: {maquanly1}, đơn vị nước ngoài: {maquanly2}"

        Dim dt As DataTable = MyLoadDataTable($"SELECT maquanly,tenviettat,ngayindau FROM tbldn1 WHERE don_vi_de_nghi_cnhq_vn='{tendn}' AND maquanly is not null")
        If dt.Rows.Count > 0 Then
            bindControl(TxtMaKhuVuc, dt, "maquanly")
            bindControl(TxtNAME, dt, "tenviettat")
            bindControl(NgayCODE, dt, "ngayindau")
            TxtMaKhuVuc.Enabled = False
            TxtNAME.Enabled = False
            UpdateNgayInCode = True
            BtDelCode.Enabled = True
            btPheDuyet.Text = "Thay đổi ngày in CODE"
        Else
            UpdateNgayInCode = False
            btPheDuyet.Text = "Cấp CODE và NAME"
            BtDelCode.Enabled = False
            Dim makhuvuc1 As String = MyGetOneValue($"SELECT makhuvuc FROM tblcode WHERE tinh='{tinh}'").ToString
            If makhuvuc1 = "" Then
                makhuvuc1 = "INT"
            End If
            TxtMaKhuVuc.Text = makhuvuc1

            If makhuvuc1 = "INT" Then
                TxtMaKhuVuc.Text += $"{(CInt(maquanly2) + 1):00000}"
            Else
                TxtMaKhuVuc.Text += $"{(CInt(maquanly1) + 1):00000}"
            End If
        End If

    End Sub

    Private Sub btPheDuyet_Click(sender As Object, e As EventArgs) Handles btPheDuyet.Click
        Dim NgayInDau As String = "NULL"
        If IsDate(NgayCODE.EditValue) Then
            NgayInDau = $"'{NgayCODE.DateTime.Date:yyyy-MM-dd}'"
        End If
        If UpdateNgayInCode = True Then
            If MyUpdateData($"UPDATE tbldn1 SET ngayindau={NgayInDau} WHERE don_vi_de_nghi_cnhq_vn='{tendn}'") = True Then
                savelog($"Thay đổi ngày in dấu ({NgayInDau.Replace("'", "")}) cho ({tendn}) thành công")
                NeedReload = True
                Me.Close()
            End If
            Exit Sub
        End If
        Dim makhuvuc As String = TxtMaKhuVuc.Text.Trim
        If TxtNAME.Text <> "TQC" Then TxtNAME.Text = "TQC"
        If makhuvuc.Length >= 8 AndAlso makhuvuc.Length <= 9 Then
            Dim nnnnn As String
            Select Case makhuvuc.Substring(0, 1)
                Case "A", "B", "C"
                    nnnnn = MyGetOneValue($"SELECT RIGHT(maquanly,5) AS maquanly FROM tbldn1 WHERE LEFT(maquanly,1) IN('A','B','C') AND RIGHT(maquanly,5) = '{makhuvuc.Substring(makhuvuc.Length - 5)}'",, True).ToString
                Case "I"
                    nnnnn = MyGetOneValue($"SELECT RIGHT(maquanly,5) AS maquanly FROM tbldn1 WHERE LEFT(maquanly,1) IN('I') AND RIGHT(maquanly,5) = '{makhuvuc.Substring(makhuvuc.Length - 5)}'",, True).ToString
                Case Else
                    nnnnn = "0"
            End Select
            If nnnnn = "0" Then
                nnnnn = makhuvuc.Substring(makhuvuc.Length - 5)
                If IsNumeric(nnnnn) = False Then
                    MsgBox($"Chuỗi {nnnnn} không đúng định dạng số", vbExclamation)
                    Exit Sub
                Else
                    Select Case makhuvuc.Substring(0, 1)
                        Case "A", "B", "C"
                            If CInt(nnnnn) - 1 > CInt(maquanly1) Then
                                MsgBox($"Chuỗi {nnnnn} không được lớn hơn {CInt(maquanly1) + 1}", vbExclamation)
                                Exit Sub
                            End If
                        Case "I"
                            If CInt(nnnnn) - 1 > CInt(maquanly2) Then
                                MsgBox($"Chuỗi {nnnnn} không được lớn hơn {CInt(maquanly2) + 1}", vbExclamation)
                                Exit Sub
                            End If
                        Case Else
                            MsgBox("CODE phải bắt đầu bằng A hoặc B hoặc C hoặc I", vbInformation)
                            Exit Sub
                    End Select
                End If

                If MyUpdateData($"UPDATE tbldn1 SET maquanly='{makhuvuc}',tenviettat='{TxtNAME.Text.Trim}',ngaycapcode='{Now:yyyy-MM-dd HH:mm:ss}',ngayindau={NgayInDau} WHERE don_vi_de_nghi_cnhq_vn='{tendn}'") = True Then
                    savelog($"Cấp CODE ({makhuvuc}) thành công")
                    NeedReload = True
                    Me.Close()
                End If
            Else
                MsgBox($"Mã nnnnn ({nnnnn}) này đã được cấp rồi!", vbInformation)
            End If

        Else
            MsgBox("Mã khu vực phải có đúng 08 ký tự", vbInformation)
        End If
    End Sub

    Private Sub BtDelCode_Click(sender As Object, e As EventArgs) Handles BtDelCode.Click
        If MsgBox($"Xác nhận xóa CODE và NAME cho doanh nghiệp ({LblTenDn.Text})? Sau khi xóa thì không thể khô phục lại được", vbYesNo) = vbYes Then
            If MyUpdateData($"UPDATE tbldn1 SET maquanly=NULL,tenviettat=NULL,ngaycapcode=NULL,ngayindau=NULL WHERE don_vi_de_nghi_cnhq_vn='{LblTenDn.Text}'") = True Then
                savelog($"Xóa CODE của DN {LblTenDn.Text}")
                NeedReload = True
                Me.Close()
            End If
        End If
    End Sub
End Class