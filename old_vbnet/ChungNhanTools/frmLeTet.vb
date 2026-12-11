Public Class frmLeTet
    Private Sub btUpdate_Click(sender As Object, e As EventArgs) Handles btUpdate.Click
        Dim ngay As String = $"{DateEdit1.DateTime:yyyy-MM-dd}"
        If MyCheckDataExists($"SELECT ngayletet FROM tblletet WHERE ngayletet='{ngay}'") = False Then
            Dim sql As String = $"INSERT INTO tblletet(ngayletet,ghichu) VALUES('{ngay}','{ComboBoxEdit1.Text}')"
            MyUpdateData(sql)
            Timer1.Enabled = True
        Else
            MsgBox("Ngày bạn nhập đã tồn tại!", vbInformation)
        End If
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Timer1.Enabled = False
        For i As Integer = Now.Year To Now.Year + 1
            Dim nl As String() = {$"{i}-01-01", $"{i}-04-30", $"{i}-05-01", $"{i}-09-02", $"{i}-11-24"}
            Dim gc As String() = {$"Tết Dương lịch", $"Giải phóng Miền nam", $"Quốc tế Lao động", $"Quốc khánh 2/9", $"Ngày văn hóa Việt Nam"}
            If MyCheckDataExists($"SELECT ngayletet FROM tblletet WHERE ngayletet='{nl(0)}'") = False Then
                For ind As Integer = 0 To nl.Length - 1
                    MyUpdateData($"INSERT INTO tblletet(ngayletet,ghichu) VALUES('{nl(ind)}','{gc(ind)}')")
                Next
            End If
        Next
        Dim sql As String = $"SELECT * FROM tblletet WHERE YEAR(ngayletet) >= YEAR(NOW()) ORDER BY ngayletet"
        Dim dt As DataTable = MyLoadDataTable(sql)
        GridControl1.DataSource = dt
        '
    End Sub

    Private Sub frmLeTet_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        FormatGrid(GridView1)
    End Sub
End Class