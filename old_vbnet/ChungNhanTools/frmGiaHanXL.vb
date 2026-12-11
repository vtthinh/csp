Public Class frmGiaHanXL
    Private Sub frmGiaHanXL_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If quyenlc = True Then
            GroupPd.Enabled = True
            GroupDn.Enabled = False
            Deadline2.Enabled = False
        Else
            GroupPd.Enabled = False
            GroupDn.Enabled = True
            Deadline2.Enabled = True
        End If
        Dim sql As String = $"SELECT so_ho_so,deadline,deadline_new FROM tblcnhq a WHERE so_ho_so='{sohoso}'"
        Dim dt As DataTable = MyLoadDataTable(sql)
        bindControl(LblsoHS, dt, "so_ho_so")
        bindControl(Deadline1, dt, "deadline")
        bindControl(Deadline2, dt, "deadline_new")
        TxtLyDo.Text = MyGetOneValue($"SELECT y_kien FROM tblykienxl a WHERE ghi_chu ='Đề nghị gia hạn' AND so_ho_so='{sohoso}' ORDER BY id desc").ToString
        TxtyKien.Text = MyGetOneValue($"SELECT y_kien FROM tblykienxl a WHERE ghi_chu ='Phê duyệt gia hạn' AND so_ho_so='{sohoso}' ORDER BY id desc").ToString
        If Deadline1.DateTime.Date = Deadline2.DateTime.Date Then
            GroupPd.Enabled = False
        End If
    End Sub

    Private Sub btGiaHanXL_Click(sender As Object, e As EventArgs) Handles btGiaHanXL.Click
        If Deadline1.DateTime.Date < Deadline2.DateTime.Date Then
            If TxtLyDo.Text.Trim = "" Then
                TxtLyDo.Focus()
                Exit Sub
            End If
            Dim sql As String = $"UPDATE tblcnhq SET trang_thai='Chờ phê duyệt gia hạn xử lý',deadline_new='{Deadline2.DateTime.Date:yyyy-MM-dd}' WHERE so_ho_so='{sohoso}';
            Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien,ghi_chu) 
                SELECT id,so_ho_so,'{X2NhayDon(TxtLyDo.Text.Trim)}','{hoten}','Đề nghị gia hạn' 
                FROM tblcnhq WHERE so_ho_so='{sohoso}'"
            MyUpdateData(sql)
            savelog($"Đề nghị gia hạn lý hồ sơ {sohoso} đến {Deadline2.DateTime.Date:dd/MM/yyyy}")
            NeedReload = True
            Me.Close()
        Else
            MsgBox("Deadline mới phải lớn hơn Deadline hiện tại!", vbInformation)
        End If
    End Sub

    Private Sub btPheDuyet_Click(sender As Object, e As EventArgs) Handles btPheDuyet.Click
        If Deadline1.DateTime.Date < Deadline2.DateTime.Date Then
            If TxtyKien.Text.Trim = "" Then
                TxtyKien.Focus()
                Exit Sub
            End If
            Dim sql As String = $"UPDATE tblcnhq SET trang_thai='Đang xử lý',deadline=deadline_new WHERE so_ho_so='{sohoso}';
            Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien,ghi_chu) 
                SELECT id,so_ho_so,'{X2NhayDon(TxtyKien.Text.Trim)}','{hoten}','Phê duyệt gia hạn' 
                FROM tblcnhq WHERE so_ho_so='{sohoso}'"
            MyUpdateData(sql)
            savelog($"Phê duyệt gia hạn lý hồ sơ {sohoso} đến {Deadline2.DateTime.Date:dd/MM/yyyy}")
            NeedReload = True
            Me.Close()
        Else
            MsgBox("Deadline mới phải lớn hơn Deadline hiện tại!", vbInformation)
        End If
    End Sub

    Private Sub BtTuChoi_Click(sender As Object, e As EventArgs) Handles BtTuChoi.Click
        If TxtyKien.Text.Trim = "" Then
            TxtyKien.Focus()
            Exit Sub
        End If
        Dim sql As String = $"UPDATE tblcnhq SET trang_thai='Đang xử lý' WHERE so_ho_so='{sohoso}';
            Insert Into tblykienxl(idtn,so_ho_so,y_kien,nguoi_y_kien,ghi_chu) 
                SELECT id,so_ho_so,'{X2NhayDon(TxtyKien.Text.Trim)}','{hoten}','Phê duyệt gia hạn' 
                FROM tblcnhq WHERE so_ho_so='{sohoso}'"
        MyUpdateData(sql)
        savelog($"Từ chối phê duyệt gia hạn lý hồ sơ {sohoso} đến {Deadline2.DateTime.Date:dd/MM/yyyy}")
        NeedReload = True
        Me.Close()
    End Sub
End Class