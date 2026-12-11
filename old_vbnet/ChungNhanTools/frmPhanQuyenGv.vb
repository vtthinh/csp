Public Class frmPhanQuyenGv
    Private Sub frmPhanQuyenGv_Load(sender As Object, e As EventArgs) Handles MyBase.Load

    End Sub

    Private Sub TimerLoad_Tick(sender As Object, e As EventArgs) Handles TimerLoad.Tick
        TimerLoad.Enabled = False
        Dim sql As String = "SELECT id,hoten,email,quyengv,quyenpd FROM tblcanbo ORDER BY quyengv = 1 DESC, hoten"
        Dim dt As DataTable = MyLoadDataTable(sql)
        GridControl1.DataSource = dt
        bindControl(lblid, dt, "id")
        bindControl(cbQuyenGv, dt, "quyengv")
        bindControl(cbQuyenPd, dt, "quyenpd")
        bindControl(txthoten, dt, "hoten")
        FormatGrid(GridView1)
        With GridView1
            .Columns("id").Visible = False
            .BestFitColumns()
        End With
    End Sub

    Private Sub cmdLuu_Click(sender As Object, e As EventArgs) Handles cmdLuu.Click
        MyUpdateData($"Update tblcanbo SET quyengv={cbQuyenGv.Text}, quyenpd={cbQuyenPd.Text} WHERE id={lblid.Text}")
        TimerLoad.Enabled = True
    End Sub
End Class