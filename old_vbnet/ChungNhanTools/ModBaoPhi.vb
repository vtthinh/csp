Module ModBaoPhi
    Public Sub TinhPhi(ByVal so_ho_so As String, ByVal so_tbp As String, ByVal ngay_tbp As String, ByVal id_pheduyet As String, ByVal TqcLay_mau As Boolean)
        Dim sql As String = $"SELECT so_ho_so,ngay_tiep_nhan,email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,
        don_vi_de_nghi_cnhq_vn,ma_so_dn,dia_chi_dang_ky_kinh_doanh,so_thong_bao_nop_tien,
        group_concat(so_luong_sp_cua_lo_hang_pt7 separator ';') so_luong_sp_cua_lo_hang_pt7,
        group_concat(so_dang_ky_ktcl_pt7 separator '#*') so_dang_ky_ktcl_pt7,
        group_concat(so_gcn_iso_pt1 separator '#*') 'caciso',group_concat(quy_chuan_ky_thuat separator ',') 'cacqcvn',
        group_concat(so_gcn separator ', ') 'cacsogcn',phuong_thuc_chung_nhan,COUNT(*) soluong,nguon_goc_nhap_khau_sxtn
        FROM tblcnhq WHERE so_ho_so = '{so_ho_so}' AND so_thong_bao_nop_tien='{so_tbp}' GROUP BY so_thong_bao_nop_tien"
        Dim dt As DataTable = MyLoadDataTable(sql)

        Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString

        Dim email_nhan_hoa_don As String = dt.Rows(0).Item("email_nhan_hoa_don").ToString
        Dim ten_don_vi_bao_phi As String = dt.Rows(0).Item("ten_don_vi_bao_phi").ToString
        Dim ma_so_dn_bao_phi As String = dt.Rows(0).Item("ma_so_dn_bao_phi").ToString
        Dim dia_chi_dkkd_don_vi As String = dt.Rows(0).Item("dia_chi_dkkd_don_vi_bao_phi").ToString
        Dim so_thong_bao_nop_tien As String = dt.Rows(0).Item("so_thong_bao_nop_tien").ToString
        Dim so_thong_bao_nop_tiens As String() = Split(so_thong_bao_nop_tien, "/")

        Dim nguon_goc_nhap_khau_sxtn As String = dt.Rows(0).Item("nguon_goc_nhap_khau_sxtn").ToString

        If so_thong_bao_nop_tiens.Length < 2 Then
            MsgBox($"Số thông báo nộp tiền ({so_thong_bao_nop_tien}) không đúng cấu trúc!", vbInformation)
            Exit Sub
        End If

        If ten_don_vi_bao_phi = "" Then
            ten_don_vi_bao_phi = dt.Rows(0).Item("don_vi_de_nghi_cnhq_vn").ToString
            ma_so_dn_bao_phi = dt.Rows(0).Item("ma_so_dn").ToString
            dia_chi_dkkd_don_vi = dt.Rows(0).Item("dia_chi_dang_ky_kinh_doanh").ToString
        End If
        Dim phuong_thuc_chung_nhan As String = dt.Rows(0).Item("phuong_thuc_chung_nhan").ToString

        Dim so_dang_ky_ktcl_pt7 As String = dt.Rows(0).Item("so_dang_ky_ktcl_pt7").ToString

        Dim so_luong_sp_cua_lo_hang_pt7 As String = dt.Rows(0).Item("so_luong_sp_cua_lo_hang_pt7").ToString
        Dim so_luong_sp_cua_lo_hang_pt7s As String() = Split(so_luong_sp_cua_lo_hang_pt7, ";")
        Dim cacqcvn As String = dt.Rows(0).Item("cacqcvn").ToString.Replace("2G, 3G và 4G", "2G3G4G")
        Dim caciso As String = dt.Rows(0).Item("caciso").ToString
        'Debug.Print(cacqcvn)
        Dim soluong As Integer = CInt(dt.Rows(0).Item("soluong"))
        'Debug.Print(sql)
        Dim cacsogcn As String = dt.Rows(0).Item("cacsogcn").ToString

        Dim pre_sobgs As String() = Split(so_ho_so, "/")
        Dim pre_sobg As String = ""
        If pre_sobgs.Length = 3 Then
            pre_sobg = $"{pre_sobgs(0)}/{pre_sobgs(1)}/"
        Else
            MsgBox($"Số tiếp nhận ({so_thong_bao_nop_tien}) không đúng cấu trúc!", vbInformation)
            Exit Sub
        End If
        Dim sdongia307 As String = "dongia"
        If CDate(ngay_tiep_nhan) >= New Date(2026, 7, 30) Then
            sdongia307 = "dongia2"
        End If
        Dim sqlqcvn As String = $"SET @list = CONVERT('{cacqcvn}' USING utf8mb4) COLLATE utf8mb4_unicode_ci;
            WITH RECURSIVE split_cte AS (
                SELECT 
                    TRIM(SUBSTRING_INDEX(@list, ',', 1)) AS qcvn,
                    CASE  WHEN LOCATE(',', @list) > 0 THEN SUBSTRING(@list, LOCATE(',', @list) + 1)  ELSE ''  END AS rest
                UNION ALL
                SELECT  TRIM(SUBSTRING_INDEX(rest, ',', 1)),
                    CASE WHEN LOCATE(',', rest) > 0 THEN SUBSTRING(rest, LOCATE(',', rest) + 1) ELSE '' END
                FROM split_cte WHERE rest <> ''),
            qcvn_count AS (SELECT qcvn, COUNT(*) AS soluong FROM split_cte GROUP BY qcvn)
            SELECT c.qcvn,c.soluong,t.dongia FROM qcvn_count c
            LEFT JOIN (SELECT qcvn, MAX({sdongia307}) AS dongia FROM tblqcvn GROUP BY qcvn) t ON t.qcvn = c.qcvn ORDER BY c.qcvn;"

        Dim dtqcvn As DataTable = MyLoadDataTable(sqlqcvn)

        Dim phixemxetpt As Integer = 0
        Dim sqldel As String = $"DELETE FROM tblbaophi WHERE sohoso='{so_ho_so}' AND sothongbaonoptien='{so_tbp}'"

        If MyUpdateData(sqldel) = True Then
            'phixemxetpt = CInt(MyGetOneValue($"SELECT soluong FROM tblbaophi WHERE sohoso = '{so_ho_so}' AND soluong IS NOT NULL AND loaiphi='Phí xem xét phương thức'",, True))
        End If
        Dim cacloaiphi As String

        If caciso <> "" Then
            If phixemxetpt > 0 And phuong_thuc_chung_nhan <> "7" Then
                cacloaiphi = "loaiphi NOT IN('Phí lấy mẫu sản phẩm','Phí đánh giá quá trình sản xuất xét cấp giấy Chứng nhận hợp quy','Phí xem xét phương thức')"
            Else
                cacloaiphi = "loaiphi NOT IN('Phí lấy mẫu sản phẩm','Phí đánh giá quá trình sản xuất xét cấp giấy Chứng nhận hợp quy')"
            End If
            If phuong_thuc_chung_nhan = "3" AndAlso TqcLay_mau = True Then
                cacloaiphi = cacloaiphi.Replace("'Phí lấy mẫu sản phẩm',", "")
            End If
        Else
            If phixemxetpt > 0 And phuong_thuc_chung_nhan <> "7" Then
                cacloaiphi = "loaiphi NOT IN('Phí xem xét phương thức')"
            Else
                cacloaiphi = "loaiphi NOT IN('')"
            End If
        End If
        Dim sql1 As String = $"SELECT loaiphi,dongia,ghichu FROM tbltbp WHERE pt='{phuong_thuc_chung_nhan}' AND {cacloaiphi} ORDER BY id"

        Dim dt1 As DataTable = MyLoadDataTable(sql1)
        Dim tong1 As Double = 0
        For j As Integer = 0 To dt1.Rows.Count - 1
            Dim loaiphi As String = dt1.Rows(j).Item("loaiphi").ToString
            Dim ghichu As String = dt1.Rows(j).Item("ghichu").ToString
            Dim sdongia As String = dt1.Rows(j).Item("dongia").ToString
            If sdongia = "" Then sdongia = "0"
            Dim dongia As Double = Convert.ToDouble(sdongia)
            Dim tong2 As Double = soluong * dongia

            If loaiphi = "Phí xem xét phương thức" Then
                If phuong_thuc_chung_nhan = "1" OrElse phuong_thuc_chung_nhan = "3" Then
                    If caciso = "" Then
                        ghichu = "Quy trình sản xuất"
                    End If
                    Dim items = Split(caciso, "#*").Select(Function(x) x.Trim()).Distinct().ToList()
                    soluong = items.Count
                    If items(items.Count - 1).Length < 2 Then
                        If IsNumeric(items(items.Count - 1)) = True Then
                            soluong = CInt(items(items.Count - 1))
                        End If
                    End If
                ElseIf phuong_thuc_chung_nhan = "7" Then
                    Dim items = Split(so_luong_sp_cua_lo_hang_pt7, ";")
                    soluong = items.Count
                Else
                    soluong = 1
                End If
            Else
                soluong = CInt(dt.Rows(0).Item("soluong"))
            End If

            tong2 = soluong * dongia
            If loaiphi = "Phí đánh giá sự phù hợp" Then
                Dim tong3 As Double
                If dtqcvn.Rows.Count = 1 Then
                    Dim tenqcvn As String = dtqcvn.Rows(0).Item("qcvn").ToString
                    Dim sdongia2 As String = dtqcvn.Rows(0).Item("dongia").ToString
                    If sdongia2 = "" Then sdongia2 = "0"
                    Dim dongia2 As Double = Convert.ToDouble(sdongia2)
                    Dim soluong2 As Double = Convert.ToDouble(dtqcvn.Rows(0).Item("soluong"))
                    tong3 = soluong2 * dongia2

                    tong1 += tong3

                    MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso,sothongbaonoptien,ngay_tbp,idpheduyet) 
                    VALUES({j + 1},'{loaiphi} {tenqcvn}',{dongia2},'Quy chuẩn áp dụng',{soluong2},{tong3},'{so_ho_so}','{so_tbp}','{ngay_tbp}','{id_pheduyet}')")
                ElseIf dtqcvn.Rows.Count > 1 Then
                    MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso,sothongbaonoptien,ngay_tbp,idpheduyet) 
                        VALUES({j + 1},'{loaiphi}',null,null,null,null,'{so_ho_so}','{so_tbp}','{ngay_tbp}','{id_pheduyet}')")
                    For q As Integer = 0 To dtqcvn.Rows.Count - 1
                        Dim sdongia2 As String = dtqcvn.Rows(q).Item("dongia").ToString
                        If sdongia2 = "" Then sdongia2 = "0"
                        Dim dongia2 As Double = Convert.ToDouble(sdongia2)
                        Dim soluong2 As Double = Convert.ToDouble(dtqcvn.Rows(q).Item("soluong"))
                        tong3 = soluong2 * dongia2
                        tong1 += tong3
                        MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso,sothongbaonoptien,ngay_tbp,idpheduyet) 
                        VALUES({j + 1}.{q + 1},'{dtqcvn.Rows(q).Item("qcvn").ToString.Replace("2G3G4G", "2G, 3G và 4G")}',{dongia2},
                        'Quy chuẩn áp dụng',{soluong2},{tong3},'{so_ho_so}','{so_tbp}','{ngay_tbp}','{id_pheduyet}')")
                    Next
                End If
            ElseIf loaiphi = "Phí đánh giá lô hàng" Then
                Dim tong3 As Double
                If so_luong_sp_cua_lo_hang_pt7s.Length >= 0 Then
                    Dim listQty As String = String.Join(",", so_luong_sp_cua_lo_hang_pt7s)
                    Dim sqlpt7 As String = $"SET @list_qty = '{listQty}';
                    WITH RECURSIVE qty AS (
                        SELECT 
                            CAST(TRIM(SUBSTRING_INDEX(@list_qty, ',', 1)) AS UNSIGNED) AS sl,
                            CASE WHEN LOCATE(',', @list_qty) > 0 THEN SUBSTRING(@list_qty, LOCATE(',', @list_qty) + 1) ELSE '' END AS rest
                        UNION ALL
                        SELECT 
                            CAST(TRIM(SUBSTRING_INDEX(rest, ',', 1)) AS UNSIGNED),
                            CASE WHEN LOCATE(',', rest) > 0 THEN SUBSTRING(rest, LOCATE(',', rest) + 1) ELSE '' END
                        FROM qty WHERE rest <> ''
                    )
                    SELECT t.lohang, t.dongia, COUNT(*) AS soluong
                    FROM qty q JOIN tblpt7 t
                        ON CAST(TRIM(SUBSTRING_INDEX(t.lohang, ' ', 1)) AS UNSIGNED) <= q.sl
                        AND (CASE 
                                WHEN t.lohang LIKE '%tới%' THEN CAST(TRIM(SUBSTRING_INDEX(t.lohang, 'tới', -1)) AS UNSIGNED)
                                WHEN t.lohang LIKE '%trở lên%' THEN 999999999 END) >= q.sl
                    GROUP BY t.lohang, t.dongia
                    ORDER BY MIN(q.sl);"

                    Dim dtpt7 As DataTable = MyLoadDataTable(sqlpt7)
                    For l As Integer = 0 To dtpt7.Rows.Count - 1
                        If dtpt7.Rows.Count > 0 Then
                            Dim ghichu2 As String = $"Lô hàng kích cỡ từ {dtpt7.Rows(l).Item("lohang")} sản phẩm"
                            If dtpt7.Rows(l).Item("lohang").ToString = "500001 trở lên" Then
                                ghichu2 = $"Lô hàng kích cỡ từ 500001 sản phẩm trở lên"
                            End If
                            Dim dongia2 As Double = Convert.ToDouble(dtpt7.Rows(l).Item("dongia"))
                            Dim soluong2 As Double = Convert.ToDouble(dtpt7.Rows(l).Item("soluong"))
                            tong3 = soluong2 * dongia2
                            tong1 += tong3
                            If dtpt7.Rows.Count = 1 Then
                                MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso,sothongbaonoptien,ngay_tbp,idpheduyet) 
                                VALUES({j + 1},'{loaiphi}: {ghichu2}',{dongia2},'Lô sản phẩm',{soluong2},{tong3},'{so_ho_so}','{so_tbp}','{ngay_tbp}','{id_pheduyet}')")
                            Else
                                If l = 0 Then
                                    MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso,sothongbaonoptien,ngay_tbp,idpheduyet) 
                                    VALUES({j + 1},'{loaiphi}',null,null,null,null,'{so_ho_so}','{so_tbp}','{ngay_tbp}','{id_pheduyet}')")
                                End If
                                MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso,sothongbaonoptien,ngay_tbp,idpheduyet) 
                                VALUES({j + 1}.{l + 1},'{ghichu2}',{dongia2},'Lô sản phẩm',{soluong2},{tong3},'{so_ho_so}','{so_tbp}','{ngay_tbp}','{id_pheduyet}')")
                            End If

                        End If
                    Next
                End If

            Else
                Dim stt As Integer = j + 1
                If loaiphi = "Phí cấp giấy" Then
                    If IsNumeric(so_luong_sp_cua_lo_hang_pt7) = True Then
                        If Convert.ToDouble(so_luong_sp_cua_lo_hang_pt7) = 1 Then
                            stt = j
                        End If
                    End If
                End If
                If nguon_goc_nhap_khau_sxtn = "SXTN" Then
                    If loaiphi = "Phí đánh giá mẫu sản phẩm" Then
                        Dim Ngay307 As Date = New Date(2026, 7, 30)
                        Dim NgayTN As Date = CDate(ngay_tiep_nhan)
                        If NgayTN >= Ngay307 Then
                            dongia = 2100000
                            tong2 = soluong * dongia
                        End If
                    End If
                End If
                tong1 += tong2
                MyUpdateData($"INSERT INTO tblbaophi(stt,loaiphi,dongia,ghichu,soluong,thanhtien,sohoso,sothongbaonoptien,ngay_tbp,idpheduyet) 
                VALUES({stt},'{loaiphi}',{dongia},'{ghichu}',{soluong},{tong2},'{so_ho_so}','{so_tbp}','{ngay_tbp}','{id_pheduyet}')")
            End If
        Next
    End Sub
End Module
