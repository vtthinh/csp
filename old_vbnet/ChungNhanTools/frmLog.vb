Public Class frmlog
    Private Sub frmlog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim dt As DataTable = MyLoadDataTable($"SELECT id, emaillogin 'Tài khoản thực hiện', action 'Hành động', bang 'Bảng dữ liệu',
        version 'Phiên bản', DATE_FORMAT(created, '%d-%m-%Y %H:%i:%s') 'Thời gian tạo',
        DATE_FORMAT(created, '%d-%m-%Y %H:%i:%s') 'Thời gian cập nhật' 
        FROM tbllog WHERE action NOT IN ('Tắt ứng dụng') ORDER BY id DESC LIMIT 5000")
        GridControl1.DataSource = dt
        With GridView1
            .Columns(0).Visible = False
            .Columns("Phiên bản").Width = 80 : .Columns("Phiên bản").OptionsColumn.FixedWidth = True
            .Columns("Tài khoản thực hiện").Width = 120 : .Columns("Tài khoản thực hiện").OptionsColumn.FixedWidth = True
            .Columns("Bảng dữ liệu").Width = 120 : .Columns("Bảng dữ liệu").OptionsColumn.FixedWidth = True
            .Columns("Thời gian tạo").Width = 120 : .Columns("Thời gian tạo").OptionsColumn.FixedWidth = True
            .Columns("Thời gian cập nhật").Width = 120 : .Columns("Thời gian cập nhật").OptionsColumn.FixedWidth = True
        End With
        FormatGrid(GridView1)
    End Sub
End Class