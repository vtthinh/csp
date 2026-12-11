Imports GemBox.Spreadsheet

Public Class frmReport

    Private Sub frmReport_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        cbThang.Text = Now.Month.ToString
        cbNam.Text = Now.Year.ToString
        Dim sql As String = $"SELECT IFNULL(b.trang_thai, 'Tổng cộng') AS 'Trạng thái', YEAR(b.ngay_tiep_nhan) Năm, SUM(a.thanhtien) AS 'Tổng phí'
        FROM tblbaophi a JOIN tblcnhq b ON a.sohoso = b.so_ho_so AND a.Tick=1
        GROUP BY YEAR(b.ngay_tiep_nhan),b.trang_thai WITH ROLLUP;"
        Dim dt As DataTable = MyLoadDataTable(sql)
        GridControl1.DataSource = dt

        With GridView1.Columns("Tổng phí")
            .DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric
            .DisplayFormat.FormatString = "n0"
        End With
        GridView1.Columns("Năm").GroupIndex = 0
        GridView1.ExpandAllGroups()
    End Sub

    Private Sub btImportFromExcel_Click(sender As Object, e As EventArgs) Handles btExportThang.Click
        XuatDuLieuHoaDon(cbThang.Text, cbNam.Text)
    End Sub

    Private Sub XuatDuLieuHoaDon(ByVal thang As String, ByVal nam As String)
        Dim dk As String = $"YEAR(ngay_hoa_don)={cbNam.Text} AND MONTH(ngay_hoa_don)={cbThang.Text} AND ma_i='{ma_i}'"
        If thang = "" Then dk = $"YEAR(ngay_hoa_don)={cbNam.Text} AND ma_i='{ma_i}'"
        Dim sql1 As String = $"SELECT ROW_NUMBER() OVER (ORDER BY a.so_hoa_don) AS STT,
        a.so_hoa_don 'Số hóa đơn',
        a.ngay_hoa_don 'Ngày, tháng, năm lập hóa đơn',
        a.don_vi_de_nghi_cnhq_vn 'Tên người mua',
        a.ma_so_dn 'Mã số thuế người mua',
        SUM(b.thanhtien) AS 'Doanh thu chưa có thuế GTGT',
        SUM(b.thanhtien)/10 AS 'Thuế GTGT', '' AS 'Ghi chú'
        FROM tblcnhq a
        LEFT JOIN tblbaophi b 
            ON a.so_thong_bao_nop_tien = b.sothongbaonoptien
        WHERE a.so_hoa_don IS NOT NULL AND {dk}
        GROUP BY 
        a.so_hoa_don,
        a.ngay_hoa_don,
        a.don_vi_de_nghi_cnhq_vn,
        a.ma_so_dn;"
        Dim filename As String = $"Bảng kê hóa đơn bán tháng {cbThang.Text}.{cbNam.Text}.xlsx"
        If thang = "" Then filename = $"Bảng kê hóa đơn bán năm {cbNam.Text}.xlsx"
        Dim filesave As New SaveFileDialog With {
            .Filter = "Excel (*.xlsx)|*.xlsx",
            .FileName = filename
        }
        If filesave.ShowDialog = DialogResult.OK Then
            Dim FilePath As String = filesave.FileName
            If FilePath <> "" Then
                Dim dt1 As DataTable

                Dim workbook = New ExcelFile
                If sql1 <> "" Then
                    dt1 = MyLoadDataTable(sql1)
                    ExportToBaoCaoThang(workbook, "Bảng kê bán ra", dt1, thang, nam)
                End If
                Try
                    workbook.Save(FilePath)
                    OpenFile(FilePath)
                Catch ex As Exception
                    MsgBox(ex.Message)
                End Try
            End If
        End If
    End Sub

    Private Sub TheoDoiHoSo(ByVal nam As String)
        Dim dk As String = $"YEAR(ngay_hoa_don)={cbNam.Text} AND ma_i='{ma_i}'"
        Dim sql1 As String = $"SELECT ROW_NUMBER() OVER (ORDER BY a.so_hoa_don) AS STT, '' AS `Ký hiệu`,
        a.so_hoa_don 'Số hóa đơn',
        a.ngay_hoa_don 'Ngày tháng',
        a.don_vi_de_nghi_cnhq_vn 'Tên đối tượng nộp tiền',
        a.ma_so_dn 'Mã số thuế',
        SUM(b.thanhtien) AS 'Tiền phí',
        SUM(b.thanhtien)/10 AS 'VAT', SUM(b.thanhtien)*1.1 AS 'Tổng tiền',a.thanhtoan 'Hình thức TT',a.so_thong_bao_nop_tien 'Số TBP', a.ngay_tbp 'Ngày TBP','' AS `Ghi chú`
        FROM tblcnhq a
        LEFT JOIN tblbaophi b 
            ON a.so_thong_bao_nop_tien = b.sothongbaonoptien
        WHERE a.so_hoa_don IS NOT NULL AND {dk}
        GROUP BY 
        a.so_hoa_don,
        a.ngay_hoa_don,
        a.don_vi_de_nghi_cnhq_vn,
        a.ma_so_dn;"
        Debug.Print(sql1)
        Dim filename As String = $"Theo dõi hồ sơ cấp giấy CNHQ năm {cbNam.Text}.xlsx"
        Dim filesave As New SaveFileDialog With {
            .Filter = "Excel (*.xlsx)|*.xlsx",
            .FileName = filename
        }
        If filesave.ShowDialog = DialogResult.OK Then
            Dim FilePath As String = filesave.FileName
            If FilePath <> "" Then
                Dim dt1 As DataTable

                Dim workbook = New ExcelFile
                If sql1 <> "" Then
                    dt1 = MyLoadDataTable(sql1)
                    ExportToTheoDoiHoSo(workbook, "Hồ sơ cấp giấy CNHQ", dt1, nam)
                End If
                Try
                    workbook.Save(FilePath)
                    OpenFile(FilePath)
                Catch ex As Exception
                    MsgBox(ex.Message)
                End Try
            End If
        End If
    End Sub

    Private Sub btExportNam_Click(sender As Object, e As EventArgs) Handles btExportNam.Click
        XuatDuLieuHoaDon("", cbNam.Text)
    End Sub

    Private Sub BtExportTheoDoi_Click(sender As Object, e As EventArgs) Handles BtExportTheoDoi.Click
        TheoDoiHoSo(cbNam.Text)
    End Sub

    Private Sub BtExportCv_Click(sender As Object, e As EventArgs) Handles BtExportCv.Click
        Dim sql As String = "SELECT 'Phương thức 1' phuong_thuc_chung_nhan, COUNT(*) AS SoLuong,'Khách hàng chưa bổ sung đủ hồ sơ, tài liệu phù hợp theo quy định.' ghichu FROM tblcnhq WHERE (ngay_tiep_nhan < NOW() - INTERVAL 7 DAY) AND ngay_cap_gcn IS NULL AND phuong_thuc_chung_nhan=1 
UNION ALL
SELECT 'Phương thức 5' phuong_thuc_chung_nhan, COUNT(*) AS SoLuong,'' ghichu FROM tblcnhq WHERE (ngay_tiep_nhan < NOW() - INTERVAL 7 DAY) AND ngay_cap_gcn IS NULL AND phuong_thuc_chung_nhan=5 
UNION ALL
SELECT 'Phương thức 7' phuong_thuc_chung_nhan, COUNT(*) AS SoLuong,'-	Khách hàng chưa bổ sung kết quả đo kiểm;\n-	Khách hàng chưa sắp xếp được đầy đủ điều kiện để Trung tâm thực hiện việc đánh giá lô hàng.' ghichu FROM tblcnhq WHERE (ngay_tiep_nhan < NOW() - INTERVAL 7 DAY) AND ngay_cap_gcn IS NULL AND phuong_thuc_chung_nhan=7
UNION ALL
SELECT 'Tổng số' phuong_thuc_chung_nhan, COUNT(*) AS SoLuong,'' ghichu FROM tblcnhq WHERE (ngay_tiep_nhan < NOW() - INTERVAL 7 DAY) AND ngay_cap_gcn IS NULL"
        Dim dt As DataTable = MyLoadDataTable(sql)
        GridControl2.DataSource = dt
    End Sub
End Class