Imports System.Globalization
Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks
Imports GemBox.Document
Imports GemBox.Document.Tables

Public Class frmExportGcn
    Dim dt1 As DataTable
    Private ldtt As String
    Private chucdanh As String
    Private _So_Gcn As String

    Public Sub New(ByVal pSo_Gcn As String)
        InitializeComponent()
        _So_Gcn = pSo_Gcn
    End Sub

    Private Sub frmExportGcn_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdgcn")
        If BangCnhq = "tblcnhq" Then
            btDel.Enabled = False
        End If
        If chucdanh = "" Then
            frmCauHinh.ShowDialog()
        End If
        lblsohoso.Text = sohoso
        lblsogcn.Text = sogcn
        Dim macode As String = MyGetOneValue($"SELECT b.maquanly FROM tblcnhq a LEFT JOIN tbldn1 b ON a.don_vi_de_nghi_cnhq_vn=b.don_vi_de_nghi_cnhq_vn 
        WHERE so_ho_so='{sohoso}' AND b.maquanly IS NOT NULL AND LENGTH(TRIM(b.maquanly)) > 0 AND (b.ngayindau IS NULL OR b.ngayindau <= CURDATE())").ToString
        If macode <> "" Then
            CkcInDauHq.Checked = True
        Else
            CkcInDauHq.Checked = False
        End If
        btDel.Text = $"Xóa GCN số: {sogcn}"
        If _So_Gcn <> "" Then
            btExportGcn_Click(Nothing, Nothing)
        End If

        'GridControl1.DataSource = dt1
        'FormatGrid(GridView1)
    End Sub

    Private Async Sub btExportGcn_Click(sender As Object, e As EventArgs) Handles btExportGcn.Click
        btExportGcn.Enabled = False
        btDel.Enabled = False
        Cursor = Cursors.WaitCursor
        ldtt = GetFromReg("ldtt")
        chucdanh = GetFromReg("cdgcn")
        FolderBrowserDialog.SelectedPath = GetFromReg("gcnfolder")
        Dim ngay_tiep_nhan As String = MyGetOneValue($"SELECT ngay_tiep_nhan FROM tblcnhq WHERE so_ho_so='{sohoso}' AND ngay_tiep_nhan >='2026-07-01'").ToString

        If _So_Gcn = "" Then
            If FolderBrowserDialog.ShowDialog = DialogResult.OK Then
                GCNFolder = FolderBrowserDialog.SelectedPath
                SaveToReg("gcnfolder", FolderBrowserDialog.SelectedPath)

                MyUpdateData($"UPDATE tblcnhq SET nha_may_san_xuat=null WHERE hang_san_xuat_vn=nha_may_san_xuat AND so_ho_so='{sohoso}'")
                If byGcn.Checked = True Then
                    If ngay_tiep_nhan <> "" Then
                        Await ExportGcnAsyncNew(lblsogcn.Text)
                    Else
                        Await ExportGcnAsync(lblsogcn.Text)
                    End If
                Else
                    Dim sql As String = $"SELECT so_ho_so `Số hồ sơ`,so_gcn `Số Giấy chứng nhận`,phuong_thuc_chung_nhan `Phương thức`,ngay_cap_gcn `Ngày cấp GCN` FROM {BangCnhq} WHERE so_ho_so='{lblsohoso.Text}' ORDER BY so_gcn"
                    dt1 = MyLoadDataTable(sql)
                    For i As Integer = 0 To dt1.Rows.Count - 1
                        Dim so_gcn As String = dt1.Rows(i).Item("Số Giấy chứng nhận").ToString
                        If ngay_tiep_nhan <> "" Then
                            Await ExportGcnAsyncNew(so_gcn)
                        Else
                            Await ExportGcnAsync(so_gcn)
                        End If
                    Next
                End If
                OpenFolder(GCNFolder) ' Đã tạo thư mục này rồi

            End If
        Else
            GCNFolder = $"{RootFolder}\Tam"
            CreateFolder(GCNFolder)
            If ngay_tiep_nhan <> "" Then
                Await ExportGcnAsyncNew(_So_Gcn)
            Else
                Await ExportGcnAsync(_So_Gcn)
            End If
        End If
        Cursor = Cursors.Arrow
        Me.Close()
    End Sub

    Private Async Function ExportGcnAsyncNew(ByVal so_gcn As String) As Task
        Try
            Dim ghichuDauHopQuy As String = "Hình dạng, kích thước và việc sử dụng dấu hợp quy thực hiện theo quy định tại Điều 4, Điều 14 và Phụ lục I của Thông tư số 14/2026/TT-BKHCN ngày 09/04/2026 / *en*The design, dimensions and use of the regulation mark shall comply with Article 4, Article 14 and Appendix I to Circular No. 14/2026/TT-BKHCN dated Apr 9, 2026*en#"
            Dim stt As Integer = 0
            Dim ghichus As String = ""
            Dim sql2 As String = $"SELECT a.*,b.maquanly,b.tenviettat FROM tblcnhq a LEFT JOIN tbldn1 b ON a.don_vi_de_nghi_cnhq_vn=b.don_vi_de_nghi_cnhq_vn WHERE a.so_gcn = '{so_gcn}'"
            Debug.Print(sql2)
            Dim dt2 As DataTable = MyLoadDataTable(sql2)
            With dt2.Rows(0)
                Dim so_ho_so As String = .Item("so_ho_so").ToString.Trim

                Dim sogcn As String = .Item("so_gcn").ToString.Trim
                Dim spvn As String = .Item("ten_san_pham_vn").ToString.Trim
                Dim spen As String = .Item("ten_san_pham_en").ToString.Trim

                Dim kyhieu As String = .Item("ky_hieu").ToString.Trim
                Dim thong_tin_bo_sung As String = .Item("thong_tin_bo_sung").ToString.Trim
                'MsgBox(thong_tin_bo_sung)
                Dim hang_san_xuat_vn As String = .Item("hang_san_xuat_vn").ToString.Trim
                Dim hang_san_xuat_en As String = .Item("hang_san_xuat_en").ToString.Trim
                Dim nha_may_san_xuat As String = .Item("nha_may_san_xuat").ToString.Trim
                Dim dia_chi_noi_san_xuat As String = .Item("dia_chi_noi_san_xuat").ToString.Trim

                Dim pt As String = .Item("phuong_thuc_chung_nhan").ToString.Trim

                Dim maquanly As String = .Item("maquanly").ToString.Trim
                Dim tenviettat As String = .Item("tenviettat").ToString.Trim

                Dim loai_chung_chi As String = .Item("loai_chung_chi").ToString.Trim
                Dim pt1_loai_cc As String() = Split(loai_chung_chi, "#*")

                Dim so_gcn_iso_pt1 As String = .Item("so_gcn_iso_pt1").ToString.Trim
                Dim pt1_iso As String() = Split(so_gcn_iso_pt1, "#*")
                Dim ngay_cap_iso_pt1 As String = .Item("ngay_cap_iso_pt1").ToString.Trim
                Dim ngay_het_han_iso_pt1 As String = .Item("ngay_het_han_iso_pt1").ToString.Trim
                Dim pt1_hh As String() = Split(ngay_het_han_iso_pt1, "#*")
                Dim to_chuc_cap_iso_pt1 As String = .Item("to_chuc_cap_iso_pt1").ToString.Trim
                Dim pt1_tcc As String() = Split(to_chuc_cap_iso_pt1, "#*")

                Dim so_dang_ky_ktcl_pt7 As String = .Item("so_dang_ky_ktcl_pt7").ToString.Trim
                Dim ngay_xac_nhan_dang_ky_ktcl_pt7 As String = .Item("ngay_xac_nhan_dang_ky_ktcl_pt7").ToString.Trim
                Dim pt7_date_dang_ky_ktcl As Date
                If IsDate(ngay_xac_nhan_dang_ky_ktcl_pt7) = True Then
                    pt7_date_dang_ky_ktcl = Convert.ToDateTime(ngay_xac_nhan_dang_ky_ktcl_pt7)
                End If

                Dim ngay_tiep_nhan As String = .Item("ngay_tiep_nhan").ToString.Trim
                Dim ngaytiepnhan As Date
                If IsDate(ngay_tiep_nhan) = True Then
                    ngaytiepnhan = Convert.ToDateTime(ngay_tiep_nhan)
                End If

                Dim so_to_khai_hai_quan_pt7 As String = .Item("so_to_khai_hai_quan_pt7").ToString.Trim
                Dim so_to_khai_hai_quan_pt7s As String() = Split(so_to_khai_hai_quan_pt7, "#*")
                Dim ngay_to_khai_hai_quan_pt7 As String = .Item("ngay_to_khai_hai_quan_pt7").ToString.Trim
                Dim ngay_to_khai_hai_quan_pt7s As String() = Split(ngay_to_khai_hai_quan_pt7, "#*")

                Dim so_luong_sp_cua_lo_hang_pt7 As String = .Item("so_luong_sp_cua_lo_hang_pt7").ToString.Trim
                If so_luong_sp_cua_lo_hang_pt7 = "" Then so_luong_sp_cua_lo_hang_pt7 = "0"
                Dim ghi_chu_thong_tin_lo_hang_pt7 As String = .Item("ghi_chu_thong_tin_lo_hang_pt7").ToString.Trim
                Dim so_hoa_don_pt7 As String = .Item("so_hoa_don_pt7").ToString.Trim
                Dim ngay_hoa_don_pt7 As String = .Item("ngay_hoa_don_pt7").ToString.Trim

                Dim so_ket_qua_do_kiem As String = .Item("so_ket_qua_do_kiem").ToString.Replace("  ", " ")
                Dim ngay_cap_ket_qua_do As String = Convert.ToString(.Item("ngay_cap_ket_qua_do"))
                Dim ten_don_vi_do_kiem_vn As String = .Item("ten_don_vi_do_kiem_vn").ToString.Trim
                Dim ten_don_vi_do_kiem_en As String = .Item("ten_don_vi_do_kiem_en").ToString.Trim

                Dim capchovn As String = .Item("don_vi_de_nghi_cnhq_vn").ToString.Trim
                Dim capchoen As String = .Item("don_vi_de_nghi_cnhq_en").ToString.Trim
                Dim quy_chuan_ky_thuat As String = .Item("quy_chuan_ky_thuat").ToString
                Dim quy_chuan_ky_thuats As String() = Split(quy_chuan_ky_thuat, "#*")
                quy_chuan_ky_thuat = quy_chuan_ky_thuats(0)
                quy_chuan_ky_thuat = quy_chuan_ky_thuat.Replace(" (2G và 4G)", "").Replace(" (3G và 4G)", "").Replace(" (2G)", "").Replace(" (4G)", "").Replace(" (2G, 3G và 4G)", "")
                quy_chuan_ky_thuat = quy_chuan_ky_thuat.Replace(" (trạm 1-C)", "").Replace(" (trạm 1-H)", "").Replace(" (trạm 1-O)", "").Replace(" (trạm 2-O)", "")
                Dim ghi_chu_qcvn As String = .Item("ghi_chu_qcvn").ToString.Trim

                Dim nhanhieu As String = .Item("nhanhieu").ToString.Trim
                Dim ghi_chu_ve_hieu_luc_gcn As String = .Item("ghi_chu_ve_hieu_luc_gcn").ToString.Trim

                Dim nguon_goc_nhap_khau_sxtn As String = .Item("nguon_goc_nhap_khau_sxtn").ToString.Trim

                Dim tungay As String = .Item("ngay_cap_gcn").ToString.Trim
                Dim fromday As String = tungay
                If IsDate(tungay) = True Then
                    tungay = $"{Convert.ToDateTime(tungay):dd/MM/yyyy}"
                Else
                    tungay = Now.Date.ToShortDateString
                    fromday = tungay
                End If
                fromday = Convert.ToDateTime(fromday).ToString("MMM dd, yyyy", New CultureInfo("en-US"))

                Dim denngay As String = .Item("ngay_het_han_gcn").ToString.Trim

                Dim today As String = denngay
                If IsDate(denngay) = True Then
                    denngay = $"{Convert.ToDateTime(denngay):dd/MM/yyyy}"
                Else
                    denngay = Convert.ToDateTime(tungay).AddYears(5).AddDays(-1).ToShortDateString
                    today = denngay
                End If
                today = Convert.ToDateTime(denngay).ToString("MMM dd, yyyy", New CultureInfo("en-US"))

                Dim GCNTempFilePath As String = $"{RootFolder}\temps\gcnnew.docx"
                Dim GCNOutputFilePath As String = $"{GCNFolder}\{sogcn}.docx"

                document = DocumentModel.Load(GCNTempFilePath)
                section = New Section(document)
                document.Sections.Add(section)
                'section.Blocks.Clear()

                Dim tables = document.GetChildElements(True, ElementType.Table).Cast(Of Table)().ToList()
                Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(2), Table)
                'MsgBox(tables.Count & " - " & table.Rows.Count)
                Dim row As New TableRow(document)
                Dim can_ngang As HorizontalAlignment = HorizontalAlignment.Left

                document.Content.Replace("#sogcn", sogcn)
                document.Content.Replace("#spvn", spvn)
                document.Content.Replace("#spen", spen)
                document.Content.Replace("#nhanhieu", nhanhieu)
                '===================================Thêm ghi chú liên quan đến ký hiệu=========================
                If thong_tin_bo_sung <> "" Then
                    stt += 1
                    If ghichus = "" Then
                        ghichus = $"({stt})"
                    Else
                        ghichus += $", ({stt})"
                    End If
                    ChenChiSo("#kyhieu", $" ({stt})", True)
                    table.Rows.Add(row)
                    AddOneCell(row, $"({stt})",,,, HorizontalAlignment.Center)
                    AddOneCell(row, thong_tin_bo_sung)
                End If
                document.Content.Replace("#kyhieu", kyhieu)


                '===========================Xử lý chuỗi liên quan nơi sản xuất============================================
                Dim noisx1 As String = ""
                Dim noisx2 As String = "Nơi sản xuất / *en*Place of manufacturing*en#: "
                Dim nmsxs As String() = Split(nha_may_san_xuat, "#*")
                Dim dcnsx As String() = Split(dia_chi_noi_san_xuat, "#*")

                If pt = "1" Or pt = "3" Or pt = "5" Then
                    If nha_may_san_xuat = "" Then
                        noisx1 = noisx2 + dia_chi_noi_san_xuat
                    Else
                        If nmsxs.Length = 1 Then
                            noisx1 = noisx2 + nmsxs(0) + vbCrLf + "Địa chỉ / *en*Address: *en#" + dia_chi_noi_san_xuat
                        Else
                            Dim preNumber As String = ""
                            If nmsxs.Length = dcnsx.Length Then
                                For n As Integer = 0 To nmsxs.Length - 1
                                    If nmsxs.Length > 1 Then
                                        preNumber = $"{n + 1}. "
                                    End If
                                    If n = 0 Then
                                        noisx1 += $"{preNumber}{nmsxs(n).Replace(vbCr, "").Replace(vbLf, "")}{vbCrLf}Địa chỉ / *en*Address: *en#{dcnsx(n).Replace(vbCr, "").Replace(vbLf, "")}"
                                    Else
                                        noisx1 += $"{vbCrLf}{preNumber}{nmsxs(n).Replace(vbCr, "").Replace(vbLf, "")}{vbCrLf}Địa chỉ / *en*Address: *en#{dcnsx(n).Replace(vbCr, "").Replace(vbLf, "")}"
                                    End If
                                Next
                                If nmsxs.Length > 1 Then
                                    noisx1 = $"{noisx2}{vbCrLf}{noisx1}"
                                Else
                                    noisx1 = noisx2 + noisx1
                                End If
                            Else
                                MsgBox($"Có {nmsxs.Length} nhà máy sản xuất nhưng có {dcnsx.Length} địa chỉ sản xuất")
                            End If
                        End If
                    End If

                ElseIf pt = "7" Then
                    Dim nsx As String = dia_chi_noi_san_xuat
                    If nmsxs.Length = 1 And nmsxs(0) <> "" Then
                        nsx = $"{nmsxs(0)}, {dia_chi_noi_san_xuat}"
                    End If
                    noisx1 = $"- {noisx2 + nsx}{vbCrLf}- Thông tin về hãng sản xuất, nơi sản xuất do đơn vị được cấp giấy chứng nhận tự khai báo và chịu trách nhiệm / *en*The information about manufacturer and place of manufacturing based on the declaration and responsibility of the certificate holder.*en#"
                End If

                '==========================Tạo ghi chú hãng sản xuất=====================================================
                stt += 1
                If ghichus = "" Then
                    ghichus = $"({stt})"
                Else
                    ghichus += $", ({stt})"
                End If
                ChenChiSo("#hangsxvn", $" ({stt})", True)
                If hang_san_xuat_en <> "" Then
                    ChenChiSo("#hangsxen", $" ({stt})", True)
                End If

                Dim row1 As New TableRow(document)
                table.Rows.Add(row1)
                AddOneCell(row1, $"({stt})",,,, HorizontalAlignment.Center)
                If nmsxs.Length > 1 Then
                    AddOneCell2(row1, noisx1)
                Else
                    AddOneCell(row1, noisx1)
                End If

                document.Content.Replace("#hangsxvn", hang_san_xuat_vn)
                document.Content.Replace("#hangsxen", hang_san_xuat_en)



                '================================Tạo ghi chú về địa chỉ=============================================
                stt += 1
                document.Content.Replace("*a#", (stt).ToString)
                If ghichus = "" Then
                    ghichus = $"({stt})"
                Else
                    ghichus += $", ({stt})"
                End If
                ChenChiSo("#capchovn", $" ({stt})", True)
                If capchoen <> "" Then
                    ChenChiSo("#capchoen", $" ({stt})", True)
                End If
                document.Content.Replace("#capchovn", capchovn)
                document.Content.Replace("#capchoen", capchoen)

                Dim dia_chi_vn As String = .Item("dia_chi_dang_ky_kinh_doanh").ToString.Trim
                Dim dia_chi_en As String = .Item("dia_chi_en").ToString.Trim
                Dim dia_chi_dang_ky_kinh_doanh As String = dia_chi_vn
                If dia_chi_en.Length > 0 Then
                    dia_chi_dang_ky_kinh_doanh += $" / *en*{dia_chi_en}*en#"
                End If
                Dim row3 As New TableRow(document)
                table.Rows.Add(row3)
                AddOneCell(row3, $"({stt})",,,, HorizontalAlignment.Center)
                AddOneCell(row3, $"Địa chỉ / *en*Address*en#: {dia_chi_dang_ky_kinh_doanh}")

                '============================Tạo ghi chú QCVN===========================================================
                If ghi_chu_qcvn <> "" Then
                    ghi_chu_qcvn = ghi_chu_qcvn.Replace(" (2G và 4G)", "").Replace(" (3G và 4G)", "").Replace(" (2G)", "").Replace(" (4G)", "").Replace(" (2G, 3G và 4G)", "")
                    ghi_chu_qcvn = ghi_chu_qcvn.Replace(" (trạm 1-C)", "").Replace(" (trạm 1-H)", "").Replace(" (trạm 1-O)", "").Replace(" (trạm 2-O)", "")

                    stt += 1
                    If ghichus = "" Then
                        ghichus = $"({stt})"
                    Else
                        ghichus += $", ({stt})"
                    End If
                    ChenChiSo("#qctc", $" ({stt})", True)
                    Dim row2 As New TableRow(document)
                    table.Rows.Add(row2)
                    AddOneCell(row2, $"({stt})",,,, HorizontalAlignment.Center)
                    AddOneCell(row2, ghi_chu_qcvn)
                End If
                document.Content.Replace("#qctc", quy_chuan_ky_thuat)

                '=================================Ghi chú phương thức==========================================================
                document.Content.Replace("(*c#)", "")
                document.Content.Replace("#notevn", "theo Thông tư số 14/2026/TT-BKHCN ngày 09/04/2026")
                document.Content.Replace("#noteen", "according to Circular No. 14/2026/TT-BKHCN dated Apr 09, 2026")

                Select Case phuongthuc
                    Case "3"
                        document.Content.Replace("(#hieulucvn)", $"Từ ngày {tungay} đến ngày {denngay}")
                        document.Content.Replace("(#hieulucen)", $"*en*From {fromday} to {today}*en#")
                    Case "7"
                        document.Content.Replace("Hiệu lực của Giấy chứng nhận", "Hiệu lực của Giấy chứng nhận cho lô hàng")
                        document.Content.Replace("Validity of the certificate", "Validity of the certificate for the shipment")
                        If nguon_goc_nhap_khau_sxtn = "SXTN" Then
                            document.Content.Replace("Phụ lục kèm theo", $"Phụ lục 1 kèm theo")
                            document.Content.Replace("attached Appendix", $"attached Appendix I")
                            document.Content.Replace("(#hieulucvn)", $"Theo Phụ lục II - Giấy chứng nhận hợp quy số {sogcn}")
                            document.Content.Replace("(#hieulucen)", $"Refer to Appendix II - Certificate No. {sogcn}")
                            document.Content.Replace("PHỤ LỤC GIẤY CHỨNG NHẬN", "PHỤ LỤC I GIẤY CHỨNG NHẬN")
                            document.Content.Replace("Appendix of the", "Appendix I of the")
                        Else
                            document.Content.Replace(" (#hieulucvn)", "")
                            document.Content.Replace(" (#hieulucen)", "")
                        End If
                End Select
                '=================================Tạo ghi chú về hiệu lực Giấy chứng nhận======================================


                Dim ghichuGCN As String = ""
                If pt = "3" OrElse (nguon_goc_nhap_khau_sxtn <> "SXTN" And pt = "7") Then
                    stt += 1
                    document.Content.Replace("*b#", (stt).ToString)
                    If ghichus = "" Then
                        ghichus = $"({stt})"
                    Else
                        ghichus += $", ({stt})"
                    End If
                    If pt = "7" Then
                        document.Content.Replace("Đơn vị được cấp", "Được nhập khẩu bởi")
                        document.Content.Replace("Certificate holder", "Imported by")

                        If so_to_khai_hai_quan_pt7s.Length <> ngay_to_khai_hai_quan_pt7s.Length Then
                            ghichuGCN = "Số lượng tờ khai hải quan không tương ứng với số ngày."
                        Else
                            ' ==============================================================
                            ' 1. XỬ LÝ TỜ KHAI HẢI QUAN (Quy tắc: 1 mục, 2 nối 'và', >=3 nối phẩy + 'và')
                            ' ==============================================================
                            Dim listTkVi As New List(Of String)()
                            Dim listTkEn As New List(Of String)()

                            For hq As Integer = 0 To so_to_khai_hai_quan_pt7s.Length - 1
                                Dim ngayvn As String = ngay_to_khai_hai_quan_pt7s(hq).Trim()
                                Dim ngayen As String = ngayvn
                                If IsDate(ngayvn) Then
                                    Dim dt As DateTime = Convert.ToDateTime(ngayvn)
                                    ngayvn = dt.ToString("dd/MM/yyyy")
                                    ngayen = dt.ToString("MMM dd, yyyy", New CultureInfo("en-US"))
                                End If
                                listTkVi.Add($"{so_to_khai_hai_quan_pt7s(hq).Trim()} ngày {ngayvn}")
                                listTkEn.Add($"{so_to_khai_hai_quan_pt7s(hq).Trim()} dated {ngayen}")
                            Next

                            Dim sovangayvn As String = ""
                            Dim sovangayen As String = ""
                            If listTkVi.Count = 1 Then
                                sovangayvn = listTkVi(0)
                                sovangayen = listTkEn(0)
                            ElseIf listTkVi.Count = 2 Then
                                sovangayvn = listTkVi(0) & " và " & listTkVi(1)
                                sovangayen = listTkEn(0) & " and " & listTkEn(1)
                            ElseIf listTkVi.Count > 2 Then
                                sovangayvn = String.Join(", ", listTkVi.Take(listTkVi.Count - 1)) & " và " & listTkVi.Last()
                                sovangayen = String.Join(", ", listTkEn.Take(listTkEn.Count - 1)) & " and " & listTkEn.Last()
                            End If

                            Dim ttlohang As String = "Thông tin của lô hàng / *en*Information of shipment*en#:"
                            Dim dkktcl_tkhq_vn As String = $"Tờ khai hàng hóa nhập khẩu số {sovangayvn}"
                            Dim dkktcl_tkhq_en As String = $"*en*Import Declaration No. {sovangayen}"

                            ' ==============================================================
                            ' 2. XỬ LÝ HÓA ĐƠN (Gom nhóm theo ngày + nối chuẩn 'và' / 'and')
                            ' ==============================================================
                            Dim hdSoArr = If(so_hoa_don_pt7, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
                            Dim hdNgayArr = If(ngay_hoa_don_pt7, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)

                            Dim nHd As Integer = Math.Max(hdSoArr.Length, hdNgayArr.Length)
                            Dim rawHdList As New List(Of Tuple(Of String, String))()

                            For i As Integer = 0 To nHd - 1
                                Dim s As String = If(i < hdSoArr.Length, hdSoArr(i), hdSoArr.LastOrDefault()).Trim()
                                Dim nd As String = If(i < hdNgayArr.Length, hdNgayArr(i), hdNgayArr.LastOrDefault()).Trim()
                                nd = Regex.Replace(nd, "\p{Cf}", "")

                                If String.IsNullOrEmpty(s) AndAlso String.IsNullOrEmpty(nd) Then Continue For
                                If String.IsNullOrEmpty(nd) Then nd = DateTime.Today.ToString("yyyy-MM-dd")

                                rawHdList.Add(Tuple.Create(s, nd))
                            Next

                            If rawHdList.Count > 0 Then
                                ' Sắp xếp tăng dần theo ngày
                                rawHdList.Sort(Function(a, b)
                                                   Dim da, db As DateTime
                                                   If DateTime.TryParse(a.Item2, da) AndAlso DateTime.TryParse(b.Item2, db) Then
                                                       Return da.CompareTo(db)
                                                   Else
                                                       Return String.Compare(a.Item2, b.Item2)
                                                   End If
                                               End Function)

                                ' Gom nhóm các số hóa đơn trùng ngày
                                Dim groupByDateHd As New Dictionary(Of String, List(Of String))()
                                For Each item In rawHdList
                                    If Not groupByDateHd.ContainsKey(item.Item2) Then
                                        groupByDateHd(item.Item2) = New List(Of String)()
                                    End If
                                    groupByDateHd(item.Item2).Add(item.Item1)
                                Next

                                Dim soNgayHdVi As New List(Of String)()
                                Dim soNgayHdEn As New List(Of String)()

                                For Each d In groupByDateHd
                                    Dim nd As String = d.Key
                                    Dim listSo = d.Value

                                    Dim ngayvn As String = nd
                                    Dim ngayen As String = nd
                                    If IsDate(nd) Then
                                        Dim dt As DateTime = Convert.ToDateTime(nd)
                                        ngayvn = dt.ToString("dd/MM/yyyy")
                                        ngayen = dt.ToString("MMM dd, yyyy", New CultureInfo("en-US"))
                                    End If

                                    ' Nối các số hóa đơn trong cùng 1 ngày
                                    Dim soGhepVi As String
                                    Dim soGhepEn As String
                                    If listSo.Count = 1 Then
                                        soGhepVi = listSo(0)
                                        soGhepEn = listSo(0)
                                    ElseIf listSo.Count = 2 Then
                                        soGhepVi = listSo(0) & " và " & listSo(1)
                                        soGhepEn = listSo(0) & " and " & listSo(1)
                                    Else
                                        soGhepVi = String.Join(", ", listSo.Take(listSo.Count - 1)) & " và " & listSo.Last()
                                        soGhepEn = String.Join(", ", listSo.Take(listSo.Count - 1)) & " and " & listSo.Last()
                                    End If

                                    soNgayHdVi.Add($"{soGhepVi} ngày {ngayvn}")
                                    soNgayHdEn.Add($"{soGhepEn} dated {ngayen}")
                                Next

                                ' Nối giữa các ngày hóa đơn với nhau
                                Dim chuoiHdVi As String = ""
                                Dim chuoiHdEn As String = ""
                                If soNgayHdVi.Count = 1 Then
                                    chuoiHdVi = soNgayHdVi(0)
                                    chuoiHdEn = soNgayHdEn(0)
                                ElseIf soNgayHdVi.Count = 2 Then
                                    chuoiHdVi = soNgayHdVi(0) & " và " & soNgayHdVi(1)
                                    chuoiHdEn = soNgayHdEn(0) & " and " & soNgayHdEn(1)
                                ElseIf soNgayHdVi.Count > 2 Then
                                    chuoiHdVi = String.Join(", ", soNgayHdVi.Take(soNgayHdVi.Count - 1)) & " và " & soNgayHdVi.Last()
                                    chuoiHdEn = String.Join(", ", soNgayHdEn.Take(soNgayHdEn.Count - 1)) & " and " & soNgayHdEn.Last()
                                End If

                                dkktcl_tkhq_vn += $"; Hóa đơn số {chuoiHdVi}"
                                dkktcl_tkhq_en += $"; Invoice No. {chuoiHdEn}"
                            End If

                            ' ==============================================================
                            ' 3. SỐ LƯỢNG LÔ HÀNG VÀ TỔNG HỢP GHI CHÚ
                            ' ==============================================================
                            Dim sl_lo_hang_vn As String = $"Số lượng sản phẩm thuộc lô hàng: {CInt(so_luong_sp_cua_lo_hang_pt7):00} (Bằng chữ: {modNumber2Text.TienBangChu(so_luong_sp_cua_lo_hang_pt7).Trim})"
                            Dim sl_lo_hang_en As String = $"Number of products in the lottery: {CInt(so_luong_sp_cua_lo_hang_pt7):00} (In words: {modNumber2Text.NumberToWords(CInt(so_luong_sp_cua_lo_hang_pt7))})*en#"

                            dkktcl_tkhq_vn += $"; {sl_lo_hang_vn}"
                            dkktcl_tkhq_en += $"; {sl_lo_hang_en}"

                            ghichuGCN = $"{ttlohang}{vbCrLf}{dkktcl_tkhq_vn} / {dkktcl_tkhq_en}"
                            If ghi_chu_thong_tin_lo_hang_pt7.Trim.Length > 0 Then
                                ghichuGCN += "; " + ghi_chu_thong_tin_lo_hang_pt7
                            End If
                        End If
                    Else
                        ghichuGCN = "Sản phẩm phải được đánh giá giám sát theo quy định tại Thông tư số 14/2026/TT-BKHCN ngày 09/04/2026 / *en*The product shall be subject to surveillance assessment in accordance with Circular No. 14/2026/TT-BKHCN dated Apr 9, 2026*en#"
                    End If
                    If ghi_chu_ve_hieu_luc_gcn <> "" Then
                        ghichuGCN = $"- {ghichuGCN}{vbCrLf}- {ghi_chu_ve_hieu_luc_gcn}"
                    End If
                    Dim row4 As New TableRow(document)
                    table.Rows.Add(row4)
                    AddOneCell(row4, $"({stt})",,,, HorizontalAlignment.Center)
                    AddOneCell(row4, ghichuGCN)

                Else

                End If

                If nguon_goc_nhap_khau_sxtn = "SXTN" AndAlso pt = "7" Then

                Else
                    Dim table3 As Table = CType(document.GetChildElements(True, ElementType.Table)(3), Table)
                    CType(table3.Parent, Section).Blocks.Remove(table3)
                End If

                Dim ngaycapgcn As String = .Item("ngay_cap_gcn").ToString.Trim
                Dim ngay_cap_gcn As Date = Now.Date
                If IsDate(ngaycapgcn) = True Then
                    ngay_cap_gcn = Convert.ToDateTime(ngaycapgcn)
                End If

                If CkcInDauHq.Checked = True Then
                    stt += 1
                    Dim row6 As New TableRow(document)
                    table.Rows.Add(row6)
                    AddOneCell(row6, $"({stt})",,,, HorizontalAlignment.Center)
                    AddOneCell(row6, ghichuDauHopQuy)
                End If


                Dim noicap As String = sogcn.Substring(0, 1).ToUpper
                Dim noicapvn As String = ""
                Dim noicapen As String = ""
                Select Case noicap
                    Case "A"
                        noicapvn = "Hà Nội"
                        noicapen = "Hanoi"
                    Case "B"
                        noicapvn = "Tp. Hồ Chí Minh"
                        noicapen = "Ho Chi Minh City"
                    Case "C"
                        noicapvn = "Đà Nẵng"
                        noicapen = "Danang"
                    Case Else
                        noicapvn = "Chưa xác định"
                        noicapen = "Unknown"
                End Select
                document.Content.Replace("#noicapvn", noicapvn)
                document.Content.Replace("#noicapen", noicapen)

                document.Content.Replace("#tungay", tungay)
                document.Content.Replace("#denngay", denngay)
                document.Content.Replace("#fromday", fromday)
                document.Content.Replace("#today", today)

                document.Content.Replace("#chucdanh", chucdanh)
                document.Content.Replace("#ldtt", ldtt)
                document.Content.Replace("#pt", phuongthuc)
                If CkcInDauHq.Checked = False Then
                    DelSharp()
                    document.Content.Replace("(#stthq)", "")
                    document.Content.Replace("Dấu hợp quy và  thông tin liên quan", "")
                    document.Content.Replace("CR mark and related information", "")
                    DelDongTrongBang("Và được phép sử dụng dấu hợp quy / And permitted to use conformity regulation (CR) mark")
                Else
                    tenviettat = "TQC"
                    document.Content.Replace("TQC - T12345678", $"{tenviettat} - {maquanly}")
                    document.Content.Replace("(#stthq)", $"({stt})")
                    If ghichus = "" Then
                        ghichus = $"({stt})"
                    Else
                        ghichus += $", ({stt})"
                    End If
                End If

                document.Content.Replace("*ghichu#", ghichus) ' Phải ở cuối cùng như này

                '====================Tạo QR Code và chèn vào GCN==============================================================
                Dim qrcodepath As String = Await CreateQRCodeTronAsync(sogcn)
                If qrcodepath <> "" Then
                    Dim pic = document.GetChildElements(True, ElementType.Picture).OfType(Of Picture)().FirstOrDefault()

                    If pic IsNot Nothing Then
                        pic.PictureStream = New MemoryStream(File.ReadAllBytes(qrcodepath))
                    End If
                Else
                    MsgBox("Không bắt tay được với hệ thống tạo QR Code. Vui lòng liên hệ quản trị viên!", vbInformation)
                End If

                '==============================================================================================================

                ApplyItalicBetweenMarkers() ' In nghiêng cho toàn bộ chữ trong cặp *en**en#

                ReplaceOrdinalSuperscript()

                '=================Xóa breakpage cuối cùng=====================================================================
                Dim lastSec = document.Sections(document.Sections.Count - 1)

                If lastSec.Blocks.Count = 0 Then
                    document.Sections.RemoveAt(document.Sections.Count - 1)
                End If
                '=============================================================================================================
                If FileExists(GCNOutputFilePath) = True Then
                    Try
                        Kill(GCNOutputFilePath)
                    Catch ex As Exception
                        MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
                    End Try

                End If
                If _So_Gcn = "" Then
                    document.Save(GCNOutputFilePath)
                    savelog($"Xuất GCN số {sogcn}, hồ sơ {so_ho_so}", "Truy cập bảng Tiếp nhận")
                    If qrcodepath = "" Then
                        MsgBox("Đã xuất GCN thành công nhưng không thể tạo QR Code, vui lòng liên hệ quản trị hệ thống!", vbExclamation)
                    End If
                Else
                    PdfPathToView = GCNOutputFilePath.Replace(".docx", ".pdf")
                    document.Save(PdfPathToView)
                End If

            End With
        Catch ex As Exception
            MsgBox("Xuất GCN gặp lỗi: " + ex.Message)
        End Try

    End Function

    Private Async Function ExportGcnAsync(ByVal so_gcn As String) As Task
        Try
            Dim ghichuGCNpt1 As String = "Trong thời hạn hiệu lực của Giấy chứng nhận, các thay đổi trên chứng chỉ chứng nhận hệ thống quản lý chất lượng của cơ sở sản xuất phải được báo cáo tới Trung tâm Đo lường Chất lượng Viễn thông / *en*During the validity of the Certificate, changes on the manufacturer's quality management system certificate must be reported to the Telecom Metrology and Quality Center*en#"
            Dim ghichuGCNpt7 As String = " / *en**en#"

            Dim stt As Integer = 0
            Dim ghichus As String = ""
            Dim sql2 As String = $"SELECT * FROM {BangCnhq} WHERE so_gcn = '{so_gcn}'"
            'Debug.Print(sql2)
            Dim dt2 As DataTable = MyLoadDataTable(sql2)
            With dt2.Rows(0)
                Dim so_ho_so As String = .Item("so_ho_so").ToString.Trim

                Dim sogcn As String = .Item("so_gcn").ToString.Trim
                Dim spvn As String = .Item("ten_san_pham_vn").ToString.Trim
                Dim spen As String = .Item("ten_san_pham_en").ToString.Trim

                Dim kyhieu As String = .Item("ky_hieu").ToString.Trim
                Dim thong_tin_bo_sung As String = .Item("thong_tin_bo_sung").ToString.Trim
                'MsgBox(thong_tin_bo_sung)
                Dim hang_san_xuat_vn As String = .Item("hang_san_xuat_vn").ToString.Trim
                Dim hang_san_xuat_en As String = .Item("hang_san_xuat_en").ToString.Trim
                Dim nha_may_san_xuat As String = .Item("nha_may_san_xuat").ToString.Trim
                Dim dia_chi_noi_san_xuat As String = .Item("dia_chi_noi_san_xuat").ToString.Trim

                Dim pt As String = .Item("phuong_thuc_chung_nhan").ToString.Trim

                Dim loai_chung_chi As String = .Item("loai_chung_chi").ToString.Trim
                Dim pt1_loai_cc As String() = Split(loai_chung_chi, "#*")

                Dim so_gcn_iso_pt1 As String = .Item("so_gcn_iso_pt1").ToString.Trim
                Dim pt1_iso As String() = Split(so_gcn_iso_pt1, "#*")
                Dim ngay_cap_iso_pt1 As String = .Item("ngay_cap_iso_pt1").ToString.Trim
                Dim ngay_het_han_iso_pt1 As String = .Item("ngay_het_han_iso_pt1").ToString.Trim
                Dim pt1_hh As String() = Split(ngay_het_han_iso_pt1, "#*")
                Dim to_chuc_cap_iso_pt1 As String = .Item("to_chuc_cap_iso_pt1").ToString.Trim
                Dim pt1_tcc As String() = Split(to_chuc_cap_iso_pt1, "#*")

                Dim so_dang_ky_ktcl_pt7 As String = .Item("so_dang_ky_ktcl_pt7").ToString.Trim
                Dim ngay_xac_nhan_dang_ky_ktcl_pt7 As String = .Item("ngay_xac_nhan_dang_ky_ktcl_pt7").ToString.Trim
                Dim pt7_date_dang_ky_ktcl As Date
                If IsDate(ngay_xac_nhan_dang_ky_ktcl_pt7) = True Then
                    pt7_date_dang_ky_ktcl = Convert.ToDateTime(ngay_xac_nhan_dang_ky_ktcl_pt7)
                End If

                Dim ngay_tiep_nhan As String = .Item("ngay_tiep_nhan").ToString.Trim
                Dim ngaytiepnhan As Date
                If IsDate(ngay_tiep_nhan) = True Then
                    ngaytiepnhan = Convert.ToDateTime(ngay_tiep_nhan)
                End If

                Dim so_to_khai_hai_quan_pt7 As String = .Item("so_to_khai_hai_quan_pt7").ToString.Trim
                Dim so_to_khai_hai_quan_pt7s As String() = Split(so_to_khai_hai_quan_pt7, "#*")
                Dim ngay_to_khai_hai_quan_pt7 As String = .Item("ngay_to_khai_hai_quan_pt7").ToString.Trim
                Dim ngay_to_khai_hai_quan_pt7s As String() = Split(ngay_to_khai_hai_quan_pt7, "#*")

                Dim so_luong_sp_cua_lo_hang_pt7 As String = .Item("so_luong_sp_cua_lo_hang_pt7").ToString.Trim
                If so_luong_sp_cua_lo_hang_pt7 = "" Then so_luong_sp_cua_lo_hang_pt7 = "0"
                Dim ghi_chu_thong_tin_lo_hang_pt7 As String = .Item("ghi_chu_thong_tin_lo_hang_pt7").ToString.Trim

                Dim so_ket_qua_do_kiem As String = .Item("so_ket_qua_do_kiem").ToString.Replace("  ", " ")
                Dim ngay_cap_ket_qua_do As String = Convert.ToString(.Item("ngay_cap_ket_qua_do"))
                Dim ten_don_vi_do_kiem_vn As String = .Item("ten_don_vi_do_kiem_vn").ToString.Trim
                Dim ten_don_vi_do_kiem_en As String = .Item("ten_don_vi_do_kiem_en").ToString.Trim

                Dim capchovn As String = .Item("don_vi_de_nghi_cnhq_vn").ToString.Trim
                Dim capchoen As String = .Item("don_vi_de_nghi_cnhq_en").ToString.Trim
                Dim quy_chuan_ky_thuat As String = .Item("quy_chuan_ky_thuat").ToString
                Dim quy_chuan_ky_thuats As String() = Split(quy_chuan_ky_thuat, "#*")
                quy_chuan_ky_thuat = quy_chuan_ky_thuats(0)
                quy_chuan_ky_thuat = quy_chuan_ky_thuat.Replace(" (2G và 4G)", "").Replace(" (3G và 4G)", "").Replace(" (2G)", "").Replace(" (4G)", "").Replace(" (2G, 3G và 4G)", "")
                quy_chuan_ky_thuat = quy_chuan_ky_thuat.Replace(" (trạm 1-C)", "").Replace(" (trạm 1-H)", "").Replace(" (trạm 1-O)", "").Replace(" (trạm 2-O)", "")
                Dim ghi_chu_qcvn As String = .Item("ghi_chu_qcvn").ToString.Trim

                Dim ghi_chu_ve_hieu_luc_gcn As String = .Item("ghi_chu_ve_hieu_luc_gcn").ToString.Trim

                Dim tungay As String = .Item("ngay_cap_gcn").ToString.Trim
                Dim fromday As String = tungay
                If IsDate(tungay) = True Then
                    tungay = $"{Convert.ToDateTime(tungay):dd/MM/yyyy}"
                    fromday = Convert.ToDateTime(tungay).ToString("MMM dd, yyyy", New CultureInfo("en-US"))
                Else
                    tungay = Now.Date.ToShortDateString
                    fromday = tungay
                End If

                Dim denngay As String = .Item("ngay_het_han_gcn").ToString.Trim

                Dim today As String = denngay
                If IsDate(denngay) = True Then
                    denngay = $"{Convert.ToDateTime(denngay):dd/MM/yyyy}"
                    today = Convert.ToDateTime(denngay).ToString("MMM dd, yyyy", New CultureInfo("en-US"))
                End If

                Dim GCNTempFilePath As String = $"{RootFolder}\temps\gcn.docx"
                Dim GCNOutputFilePath As String = $"{GCNFolder}\{sogcn}.docx"

                document = DocumentModel.Load(GCNTempFilePath)
                section = New Section(document)
                document.Sections.Add(section)
                'section.Blocks.Clear()
                Dim tables = document.GetChildElements(True, ElementType.Table).Cast(Of Table)().ToList()
                Dim table As Table = CType(document.GetChildElements(True, ElementType.Table)(3), Table)
                'MsgBox(tables.Count & " - " & table.Rows.Count)
                Dim row As New TableRow(document)
                Dim can_ngang As HorizontalAlignment = HorizontalAlignment.Left

                document.Content.Replace("#sogcn", sogcn)
                document.Content.Replace("#spvn", spvn)
                document.Content.Replace("#spen", spen)

                '===================================Thêm ghi chú liên quan đến ký hiệu=========================
                If thong_tin_bo_sung <> "" Then
                    stt += 1
                    If ghichus = "" Then
                        ghichus = $"({stt})"
                    Else
                        ghichus += $", ({stt})"
                    End If
                    ChenChiSo("#kyhieu", $" ({stt})", True)
                    table.Rows.Add(row)
                    AddOneCell(row, $"({stt})",,,, HorizontalAlignment.Center)
                    AddOneCell(row, thong_tin_bo_sung)
                End If
                document.Content.Replace("#kyhieu", kyhieu)

                document.Content.Replace("#capchovn", capchovn)
                document.Content.Replace("#capchoen", capchoen)

                '================================Xử lý chuỗi ISO=============================================
                Dim iso As String = ""
                Dim isos As New List(Of String)
                Dim prefix As String = ""
                If pt = "1" Or pt = "3" Then
                    If pt1_iso(pt1_iso.Length - 1).Length < 2 Then
                        pt1_iso = pt1_iso.Take(pt1_iso.Length - 1).ToArray()
                    End If
                    If pt1_iso.Length = pt1_hh.Length AndAlso pt1_iso.Length = pt1_tcc.Length Then
                        For cc As Integer = 0 To pt1_iso.Length - 1
                            Dim dl As Date
                            Dim hlvn As String = pt1_hh(cc)
                            Dim hlen As String = pt1_hh(cc)
                            If IsDate(pt1_hh(cc)) = True Then
                                dl = Convert.ToDateTime(pt1_hh(cc))
                                hlvn = $"{dl:dd/MM/yyyy}"
                                hlen = Convert.ToDateTime(dl).ToString("MMM dd, yyyy", New CultureInfo("en-US"))
                            End If

                            Dim loaicc As String = loai_chung_chi
                            If pt1_loai_cc.Length <> 1 Then
                                If pt1_loai_cc.Length <> pt1_iso.Length Then
                                    MsgBox("Số lượng Loại chứng chỉ khác với số lượng chứng chỉ, nên sẽ không được tách.")
                                Else
                                    loaicc = pt1_loai_cc(cc)
                                End If

                            End If
                            isos.Add($"{vbCrLf}Chứng chỉ {loaicc} số {pt1_iso(cc)}, có hiệu lực đến ngày {hlvn} / *en*{loaicc} certificate No. {pt1_iso(cc)}, valid until {hlen}*en#")
                        Next
                    Else
                        MsgBox("Kiểm tra lại số lượng iso, ngày cấp, tổ chức cấp (PT1)")
                    End If
                End If
                '===========================Xử lý chuỗi liên quan nơi sản xuất============================================
                Dim noisx1 As String = ""
                Dim noisx2 As String = "Nơi sản xuất / *en*Place of manufacturing*en#: "
                Dim nmsxs As String() = Split(nha_may_san_xuat, "#*")
                Dim dcnsx As String() = Split(dia_chi_noi_san_xuat, "#*")

                If pt = "1" Or pt = "3" Or pt = "5" Then
                    If nha_may_san_xuat = "" Then
                        noisx1 = noisx2 + dia_chi_noi_san_xuat + isos(0)
                    Else
                        If nmsxs.Length = 1 Then
                            noisx1 = noisx2 + nmsxs(0) + vbCrLf + "Địa chỉ / *en*Address: *en#" + dia_chi_noi_san_xuat + isos(0)
                        Else
                            Dim preNumber As String = ""
                            If nmsxs.Length = dcnsx.Length Then
                                If nmsxs.Length = isos.Count Then
                                    For n As Integer = 0 To nmsxs.Length - 1
                                        If nmsxs.Length > 1 Then
                                            preNumber = $"{n + 1}. "
                                        End If
                                        If n = 0 Then
                                            noisx1 += $"{preNumber}{nmsxs(n).Replace(vbCr, "").Replace(vbLf, "")}{vbCrLf}Địa chỉ / *en*Address: *en#{dcnsx(n).Replace(vbCr, "").Replace(vbLf, "")}{isos(n)}"
                                        Else
                                            noisx1 += $"{vbCrLf}{preNumber}{nmsxs(n).Replace(vbCr, "").Replace(vbLf, "")}{vbCrLf}Địa chỉ / *en*Address: *en#{dcnsx(n).Replace(vbCr, "").Replace(vbLf, "")}{isos(n)}"
                                        End If
                                    Next
                                    If nmsxs.Length > 1 Then
                                        noisx1 = $"{noisx2}{vbCrLf}{noisx1}"
                                    Else
                                        noisx1 = noisx2 + noisx1
                                    End If
                                Else
                                    MsgBox($"Có {nmsxs.Length} nhà máy sản xuất nhưng có {isos.Count} chứng chỉ")
                                End If
                            Else
                                MsgBox($"Có {nmsxs.Length} nhà máy sản xuất nhưng có {dcnsx.Length} địa chỉ sản xuất")
                            End If
                        End If
                    End If


                ElseIf pt = "7" Then
                    noisx1 = $"- {noisx2 + dia_chi_noi_san_xuat}{vbCrLf}- Thông tin về hãng sản xuất, nơi sản xuất do đơn vị được cấp giấy chứng nhận tự khai báo và chịu trách nhiệm / *en*The information about manufacturer and place of manufacturing based on the declaration and responsibility of the certificate holder.*en#"
                End If

                '==========================Tạo ghi chú hãng sản xuất=====================================================
                stt += 1
                If ghichus = "" Then
                    ghichus = $"({stt})"
                Else
                    ghichus += $", ({stt})"
                End If
                ChenChiSo("#hangsxvn", $" ({stt})", True)
                If hang_san_xuat_en <> "" Then
                    ChenChiSo("#hangsxen", $" ({stt})", True)
                End If

                Dim row1 As New TableRow(document)
                table.Rows.Add(row1)
                AddOneCell(row1, $"({stt})")
                If nmsxs.Length > 1 Then
                    AddOneCell2(row1, noisx1)
                Else
                    AddOneCell(row1, noisx1)
                End If

                document.Content.Replace("#hangsxvn", hang_san_xuat_vn)
                document.Content.Replace("#hangsxen", hang_san_xuat_en)

                '============================Tạo ghi chú QCVN===========================================================
                If ghi_chu_qcvn <> "" Then
                    stt += 1
                    If ghichus = "" Then
                        ghichus = $"({stt})"
                    Else
                        ghichus += $", ({stt})"
                    End If
                    ChenChiSo("#qctc", $" ({stt})", True)
                    Dim row2 As New TableRow(document)
                    table.Rows.Add(row2)
                    AddOneCell(row2, $"({stt})",,,, HorizontalAlignment.Center)
                    AddOneCell(row2, ghi_chu_qcvn)
                End If
                document.Content.Replace("#qctc", quy_chuan_ky_thuat)

                '================================Tạo ghi chú về số kết quả đo kiểm=============================================
                stt += 1
                document.Content.Replace("*a#", (stt).ToString)
                If ghichus = "" Then
                    ghichus = $"({stt})"
                Else
                    ghichus += $", ({stt})"
                End If

                Dim listKetQua = GhepChuoi(so_ket_qua_do_kiem, ngay_cap_ket_qua_do, ten_don_vi_do_kiem_vn, ten_don_vi_do_kiem_en)

                'Dim ghichuKqdk As String = $"Kết quả đo kiểm số / *en*Test Report No*en#.: {so_ket_qua_do_kiem.Replace("#*", " và ")} ngày {ngay_cap_ket_qua_do: dd/MM/yyyy} của {ten_don_vi_do_kiem_vn} / *en*{so_ket_qua_do_kiem.Replace("#*", " and ")} dated {ngay_cap_ket_qua_do:MMM dd, yyyy} by {ten_don_vi_do_kiem_en}*en#"
                Dim row3 As New TableRow(document)
                table.Rows.Add(row3)
                AddOneCell(row3, $"({stt})",,,, HorizontalAlignment.Center)
                AddOneCell(row3, listKetQua)

                Dim ngay25 As Date = Convert.ToDateTime("25/05/2026")
                If Convert.ToDateTime(tungay) >= ngay25 Then
                    document.Content.Replace("(#notevn)", "")
                    document.Content.Replace("(#noteen)", "")
                    '=================================Ghi chú phương thức==========================================================
                    stt += 1
                    document.Content.Replace("*c#", (stt).ToString)
                    If ghichus = "" Then
                        ghichus = $"({stt})"
                    Else
                        ghichus += $", ({stt})"
                    End If
                    Dim row32 As New TableRow(document)
                    table.Rows.Add(row32)
                    AddOneCell(row32, $"({stt})")
                    AddOneCell(row32, "Theo Thông tư số 30/2011/TT-BTTTT ngày 31/10/2011 được sửa đổi, bổ sung tại Thông tư số 15/2018/TT-BTTTT ngày 15/11/2018 và Thông tư số 10/2020/TT-BTTTT ngày 07/05/2020 / *en*According to Circular No. 30/2011/TT-BTTTT dated Oct 31, 2011 amended and supplemented by Circular No. 15/2018/TT-BTTTT dated Nov 15, 2018 and Circular No. 10/2020/TT-BTTTT dated May 07, 2020*en#")

                Else
                    document.Content.Replace("(*c#)", "")
                    document.Content.Replace("#notevn", "theo Thông tư số 28/2012/TT-BKHCN ngày 12/12/2012")
                    document.Content.Replace("#noteen", "according to Circular No. 28/2012/TT-BKHCN dated Dec 12, 2012")
                End If

                Select Case phuongthuc
                    Case "1"
                        document.Content.Replace("(#hieulucvn)", $"Từ ngày {tungay} đến ngày {denngay}")
                        document.Content.Replace("(#hieulucen)", $"*en*From {fromday} to {today}*en#")
                    Case "5"
                        document.Content.Replace("(#hieulucvn)", $"Từ ngày {tungay} đến ngày {denngay} và được giám sát không quá 12 tháng/lần")
                        document.Content.Replace("(#hieulucen)", $"*en*From {fromday} to {today} and mornitoring assessment will be conducted not exceeding every 12 months*en#")
                    Case "7"
                        document.Content.Replace("Hiệu lực của Giấy chứng nhận: (#hieulucvn)", "Hiệu lực của Giấy chứng nhận cho lô hàng số:")
                        document.Content.Replace("Validity of the certificate: (#hieulucen)", "*en*Validity of the certificate for lottery No.:*en#")
                End Select
                '=================================Tạo ghi chú về hiệu lực Giấy chứng nhận======================================
                stt += 1
                document.Content.Replace("*b#", (stt).ToString)
                If ghichus = "" Then
                    ghichus = $"({stt})"
                Else
                    ghichus += $", ({stt})"
                End If

                Dim ghichuGCN As String = ""
                If pt = "1" Then
                    ghichuGCN = ghichuGCNpt1
                ElseIf pt = "7" Then
                    Dim sovangayvn As String = ""
                    Dim sovangayen As String = ""
                    If so_to_khai_hai_quan_pt7s.Length <> ngay_to_khai_hai_quan_pt7s.Length Then
                        ghichuGCN = "Số lượng tờ khai hải quan không tương ứng với số ngày."
                    Else
                        For hq As Integer = 0 To so_to_khai_hai_quan_pt7s.Length - 1
                            Dim ngayvn As String = ngay_to_khai_hai_quan_pt7s(hq)
                            Dim ngayen As String = ngay_to_khai_hai_quan_pt7s(hq)
                            If IsDate(ngayvn) = True Then
                                ngayvn = $"{Convert.ToDateTime(ngayvn):dd/MM/yyyy}"
                                ngayen = $"{Convert.ToDateTime(ngayen).ToString("MMM dd, yyyy", New CultureInfo("en-US"))}"
                            End If
                            If hq = 0 Then
                                sovangayvn = $"{so_to_khai_hai_quan_pt7s(hq)} ngày {ngayvn}"
                                sovangayen = $"{so_to_khai_hai_quan_pt7s(hq)} dated {ngayen}"
                            Else
                                sovangayvn += $" và {so_to_khai_hai_quan_pt7s(hq)} ngày {ngayvn}"
                                sovangayen += $" and {so_to_khai_hai_quan_pt7s(hq)} dated {ngayen}"
                            End If
                        Next
                        Dim ttlohang As String = "Thông tin của lô hàng / *en*Information of lottery*en#:"
                        Dim dkktcl_tkhq_vn As String = $"Đăng ký kiểm tra nhà nước về chất lượng hàng hóa nhập khẩu số {so_dang_ky_ktcl_pt7} ngày {pt7_date_dang_ky_ktcl:dd/MM/yyyy}; Tờ khai hàng hóa nhập khẩu (thông quan) số {sovangayvn}; Số lượng sản phẩm thuộc lô hàng: {CInt(so_luong_sp_cua_lo_hang_pt7):00} (Bằng chữ: {modNumber2Text.TienBangChu(so_luong_sp_cua_lo_hang_pt7).Trim})"
                        Dim dkktcl_tkhq_en As String = $"*en*Registration for quality inspection No. {so_dang_ky_ktcl_pt7} dated {Convert.ToDateTime(pt7_date_dang_ky_ktcl).ToString("MMM dd, yyyy", New CultureInfo("en-US"))}; Import Declaration No. {sovangayen}; Number of products in the lottery: {CInt(so_luong_sp_cua_lo_hang_pt7):00} (In word: {modNumber2Text.NumberToWords(CInt(so_luong_sp_cua_lo_hang_pt7))})*en#"
                        ghichuGCN = $"{ttlohang}{vbCrLf}{dkktcl_tkhq_vn}{vbCrLf}{dkktcl_tkhq_en}"
                    End If
                End If

                If ghi_chu_ve_hieu_luc_gcn <> "" Then
                    ghichuGCN = $"- {ghichuGCN}{vbCrLf}- {ghi_chu_ve_hieu_luc_gcn}"
                End If
                Dim row4 As New TableRow(document)
                table.Rows.Add(row4)
                AddOneCell(row4, $"({stt})",,,, HorizontalAlignment.Center)
                AddOneCell(row4, ghichuGCN)
                Dim ngaycapgcn As String = .Item("ngay_cap_gcn").ToString.Trim
                Dim ngay_cap_gcn As Date = Now.Date
                If IsDate(ngaycapgcn) = True Then
                    ngay_cap_gcn = Convert.ToDateTime(ngaycapgcn)
                End If
                If ngaytiepnhan < New Date(2026, 7, 1) And ngay_cap_gcn >= New Date(2026, 7, 1) Then
                    Dim row5 As New TableRow(document)
                    table.Rows.Add(row5)
                    AddOneCell(row5, "")
                    AddOneCell(row5, "Giấy chứng nhận này được cấp trên cơ sở áp dụng quy định tại khoản 2 Điều 7 Thông tư số 36/2026/TT-BKHCN ngày 30/06/2026 / *en*This Certificate is issued based on the application of the provisions of Clause 2 Article 7 of Circular No. 36/2026/TT-BKHCN dated Jun 30, 2026*en#")
                End If

                document.Content.Replace("*ghichu#", ghichus)
                Dim noicap As String = sogcn.Substring(0, 1).ToUpper
                Dim noicapvn As String = ""
                Dim noicapen As String = ""
                Select Case noicap
                    Case "A"
                        noicapvn = "Hà Nội"
                        noicapen = "Hanoi"
                    Case "B"
                        noicapvn = "Tp. Hồ Chí Minh"
                        noicapen = "Ho Chi Minh City"
                    Case "C"
                        noicapvn = "Đà Nẵng"
                        noicapen = "Danang"
                    Case Else
                        noicapvn = "Chưa xác định"
                        noicapen = "Unknown"
                End Select
                document.Content.Replace("#noicapvn", noicapvn)
                document.Content.Replace("#noicapen", noicapen)

                document.Content.Replace("#tungay", tungay)
                document.Content.Replace("#denngay", denngay)
                document.Content.Replace("#fromday", fromday)
                document.Content.Replace("#today", today)

                document.Content.Replace("#chucdanh", chucdanh)
                document.Content.Replace("#ldtt", ldtt)
                document.Content.Replace("#pt", phuongthuc)


                '====================Tạo QR Code và chèn vào GCN==============================================================
                Dim qrcodepath As String = Await CreateQRCodeTronAsync(sogcn)
                If qrcodepath <> "" Then
                    For Each section As Section In document.Sections
                        For Each hf As HeaderFooter In section.HeadersFooters
                            '' Lấy tất cả phần tử Picture trong header/footer (đệ quy)
                            Dim pictureElements = hf.GetChildElements(True, ElementType.Picture)

                            For Each elem As Element In pictureElements
                                Dim pic As Picture = TryCast(elem, Picture)
                                If pic IsNot Nothing Then
                                    '' --- Cách 1: Thay tất cả ảnh trong footer ---
                                    pic.PictureStream = New MemoryStream(File.ReadAllBytes(qrcodepath))

                                    '' --- Hoặc: chỉ thay ảnh theo AltText (nếu bạn muốn chỉ định từng ảnh) ---
                                    ''If String.Equals(pic.AlternativeText, "LogoCty", StringComparison.OrdinalIgnoreCase) Then
                                    ''    pic.PictureStream = New MemoryStream(File.ReadAllBytes(newImagePath))
                                    ''End If

                                    '' (Tuỳ bạn có muốn đổi kích thước lại)
                                    '' pic.Layout.Size = New Size(100, 50) ' nếu cần (đơn vị là point)
                                End If
                            Next
                        Next
                    Next
                End If

                '==============================================================================================================

                ApplyItalicBetweenMarkers() ' In nghiêng cho toàn bộ chữ trong cặp *en**en#

                ReplaceOrdinalSuperscript()

                '=================Xóa breakpage cuối cùng=====================================================================
                Dim lastSec = document.Sections(document.Sections.Count - 1)

                If lastSec.Blocks.Count = 0 Then
                    document.Sections.RemoveAt(document.Sections.Count - 1)
                End If
                '=============================================================================================================
                If FileExists(GCNOutputFilePath) = True Then
                    Try
                        Kill(GCNOutputFilePath)
                    Catch ex As Exception
                        MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
                    End Try

                End If
                If _So_Gcn = "" Then
                    document.Save(GCNOutputFilePath)
                    savelog($"Xuất GCN số {sogcn}, hồ sơ {so_ho_so}", "Truy cập bảng Tiếp nhận")
                    If qrcodepath = "" Then
                        MsgBox("Đã xuất GCN thành công nhưng không thể tạo QR Code, vui lòng liên hệ quản trị hệ thống!", vbExclamation)
                    End If
                Else
                    PdfPathToView = GCNOutputFilePath.Replace(".docx", ".pdf")
                    document.Save(PdfPathToView)
                End If

            End With
        Catch ex As Exception
            MsgBox("Xuất GCN gặp lỗi: " + ex.Message)
        End Try

    End Function

    Public Function GhepChuoi23(soStr As String, ngayStr As String, ctyStr As String, ctyEnStr As String) As String
        Dim resultLines As New List(Of String)()

        Dim soArr = If(soStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ngayArr = If(ngayStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ctyArr = If(ctyStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ctyEnArr = If(ctyEnStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)

        Dim n As Integer = Math.Max(Math.Max(soArr.Length, ngayArr.Length), Math.Max(ctyArr.Length, ctyEnArr.Length))

        ' Group theo công ty
        Dim dict As New Dictionary(Of String, List(Of Tuple(Of String, String)))()

        For i As Integer = 0 To n - 1
            Dim s As String = If(i < soArr.Length, soArr(i), soArr.LastOrDefault()).Trim()
            Dim nd As String = If(i < ngayArr.Length, ngayArr(i), ngayArr.LastOrDefault()).Trim()
            Dim c As String = If(i < ctyArr.Length, ctyArr(i), ctyArr.LastOrDefault()).Trim()
            Dim ce As String = If(i < ctyEnArr.Length, ctyEnArr(i), ctyEnArr.LastOrDefault()).Trim()

            If String.IsNullOrEmpty(c) AndAlso String.IsNullOrEmpty(ce) Then Continue For
            If String.IsNullOrEmpty(nd) Then nd = DateTime.Today.ToString("yyyy-MM-dd")

            Dim key As String = c & "|" & ce
            If Not dict.ContainsKey(key) Then dict(key) = New List(Of Tuple(Of String, String))()

            dict(key).Add(Tuple.Create(s, nd))
        Next

        ' Xử lý từng công ty
        For Each kvp In dict
            Dim compTokens = kvp.Key.Split(New Char() {"|"c}, 2)
            Dim compVN As String = compTokens(0)
            Dim compEN As String = If(compTokens.Length > 1, compTokens(1), "")

            ' Sort theo ngày
            kvp.Value.Sort(Function(a, b)
                               Dim da, db As DateTime
                               If DateTime.TryParse(a.Item2, da) AndAlso DateTime.TryParse(b.Item2, db) Then
                                   Return da.CompareTo(db)
                               Else
                                   Return String.Compare(a.Item2, b.Item2)
                               End If
                           End Function)

            ' 🔥 FIX: Group theo DateTime (không dùng string nữa)
            Dim groupByDate As New Dictionary(Of DateTime, List(Of String))()

            For Each item In kvp.Value
                Dim s = item.Item1
                Dim nd = item.Item2

                Dim dt As DateTime
                If Not DateTime.TryParse(nd, dt) Then
                    dt = DateTime.Today
                End If

                ' Chuẩn hóa chỉ lấy ngày (bỏ giờ nếu có)
                dt = dt.Date

                If Not groupByDate.ContainsKey(dt) Then
                    groupByDate(dt) = New List(Of String)()
                End If

                groupByDate(dt).Add(s)
            Next

            Dim soNgayVi As New List(Of String)()
            Dim soNgayEn As New List(Of String)()

            ' Sort lại theo ngày chuẩn
            For Each d In groupByDate.OrderBy(Function(x) x.Key)
                Dim dt As DateTime = d.Key
                Dim listSo = d.Value

                Dim ngayvn As String = dt.ToString("dd/MM/yyyy")
                Dim ngayen As String = dt.ToString("MMM dd, yyyy", System.Globalization.CultureInfo.InvariantCulture)

                Dim soGhepVi As String
                Dim soGhepEn As String

                If listSo.Count = 1 Then
                    soGhepVi = listSo(0)
                    soGhepEn = listSo(0)
                ElseIf listSo.Count = 2 Then
                    soGhepVi = listSo(0) & " và " & listSo(1)
                    soGhepEn = listSo(0) & " and " & listSo(1)
                Else
                    soGhepVi = String.Join(", ", listSo.Take(listSo.Count - 1)) & " và " & listSo.Last()
                    soGhepEn = String.Join(", ", listSo.Take(listSo.Count - 1)) & " and " & listSo.Last()
                End If

                soNgayVi.Add($"{soGhepVi} ngày {ngayvn}")
                soNgayEn.Add($"{soGhepEn} dated {ngayen}")
            Next

            Dim textVi As String = String.Join("; ", soNgayVi) & " của " & compVN
            Dim textEn As String = String.Join("; ", soNgayEn) & " by " & compEN

            resultLines.Add("-!*- " & textVi & " / *en*" & textEn & "*en#")
        Next

        Dim kq As String
        If resultLines.Count > 1 Then
            kq = "Kết quả đo kiểm số / *en*Test Report No*en#.:" & vbCrLf &
             String.Join(Environment.NewLine, resultLines).Replace("-!*-", "-")
        ElseIf resultLines.Count = 1 Then
            kq = "Kết quả đo kiểm số / *en*Test Report No*en#.:" &
             resultLines(0).Replace("-!*-", "")
        Else
            kq = ""
        End If

        Return kq
    End Function

    Public Function GhepChuoi(soStr As String, ngayStr As String, ctyStr As String, ctyEnStr As String) As String
        Dim resultLines As New List(Of String)()

        Dim soArr = If(soStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ngayArr = If(ngayStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ctyArr = If(ctyStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ctyEnArr = If(ctyEnStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)

        Dim n As Integer = Math.Max(Math.Max(soArr.Length, ngayArr.Length), Math.Max(ctyArr.Length, ctyEnArr.Length))

        Dim dict As New Dictionary(Of String, List(Of Tuple(Of String, String)))()

        For i As Integer = 0 To n - 1
            Dim s As String = If(i < soArr.Length, soArr(i), soArr.LastOrDefault()).Trim()
            Dim nd As String = If(i < ngayArr.Length, ngayArr(i), ngayArr.LastOrDefault()).Trim()
            nd = Regex.Replace(nd, "\p{Cf}", "")
            Dim c As String = If(i < ctyArr.Length, ctyArr(i), ctyArr.LastOrDefault()).Trim()
            Dim ce As String = If(i < ctyEnArr.Length, ctyEnArr(i), ctyEnArr.LastOrDefault()).Trim()

            If String.IsNullOrEmpty(c) AndAlso String.IsNullOrEmpty(ce) Then Continue For
            If String.IsNullOrEmpty(nd) Then nd = DateTime.Today.ToString("yyyy-MM-dd")

            Dim key As String = c & "|" & ce
            If Not dict.ContainsKey(key) Then dict(key) = New List(Of Tuple(Of String, String))()

            dict(key).Add(Tuple.Create(s, nd))
        Next

        For Each kvp In dict
            Dim compTokens = kvp.Key.Split(New Char() {"|"c}, 2)
            Dim compVN As String = compTokens(0)
            Dim compEN As String = If(compTokens.Length > 1, compTokens(1), "")

            kvp.Value.Sort(Function(a, b)
                               Dim da, db As DateTime
                               If DateTime.TryParse(a.Item2, da) AndAlso DateTime.TryParse(b.Item2, db) Then
                                   Return da.CompareTo(db)
                               Else
                                   Return String.Compare(a.Item2, b.Item2)
                               End If
                           End Function)

            Dim groupByDate As New Dictionary(Of String, List(Of String))()

            For Each item In kvp.Value
                Dim s = item.Item1
                Dim nd = item.Item2

                If Not groupByDate.ContainsKey(nd) Then
                    groupByDate(nd) = New List(Of String)()
                End If
                groupByDate(nd).Add(s)
            Next

            Dim soNgayVi As New List(Of String)()
            Dim soNgayEn As New List(Of String)()

            For Each d In groupByDate
                Dim nd As String = d.Key
                Dim listSo = d.Value

                Dim ngayvn As String = nd
                Dim ngayen As String = nd

                If IsDate(nd) Then
                    Dim dt As DateTime = Convert.ToDateTime(nd)
                    ngayvn = dt.ToString("dd/MM/yyyy")
                    ngayen = dt.ToString("MMM dd, yyyy", System.Globalization.CultureInfo.InvariantCulture)
                End If

                Dim soGhepVi As String
                Dim soGhepEn As String

                ' 🚀 Chỉ sửa phần này theo đúng yêu cầu của bạn
                If listSo.Count = 1 Then
                    soGhepVi = listSo(0)
                    soGhepEn = listSo(0)
                ElseIf listSo.Count = 2 Then
                    soGhepVi = listSo(0) & " và " & listSo(1)
                    soGhepEn = listSo(0) & " and " & listSo(1)
                Else
                    soGhepVi = String.Join(", ", listSo.Take(listSo.Count - 1)) & " và " & listSo.Last()
                    soGhepEn = String.Join(", ", listSo.Take(listSo.Count - 1)) & " and " & listSo.Last()
                End If

                soNgayVi.Add($"{soGhepVi} ngày {ngayvn}")
                soNgayEn.Add($"{soGhepEn} dated {ngayen}")
            Next

            Dim textVi As String = String.Join("; ", soNgayVi) & " của " & compVN
            Dim textEn As String = String.Join("; ", soNgayEn) & " by " & compEN

            resultLines.Add("-!*- " & textVi & " / *en*" & textEn & "*en#")
        Next

        Dim kq As String
        If resultLines.Count > 1 Then
            kq = "Kết quả đo kiểm số / *en*Test Report No*en#.: " & vbCrLf &
             String.Join(Environment.NewLine, resultLines).Replace("-!*-", "-")
        ElseIf resultLines.Count = 1 Then
            kq = "Kết quả đo kiểm số / *en*Test Report No*en#.:" &
             resultLines(0).Replace("-!*-", "")
        Else
            kq = ""
        End If

        Return kq
    End Function

    Public Function GhepChuoiHoaDon(soStr As String, ngayStr As String) As String
        Dim soArr = If(soStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ngayArr = If(ngayStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)

        Dim n As Integer = Math.Max(soArr.Length, ngayArr.Length)
        If n = 0 OrElse (soArr.Length = 1 AndAlso String.IsNullOrWhiteSpace(soArr(0)) AndAlso ngayArr.Length = 1 AndAlso String.IsNullOrWhiteSpace(ngayArr(0))) Then
            Return String.Empty
        End If

        ' Danh sách lưu trữ cặp (Số, Ngày)
        Dim rawList As New List(Of Tuple(Of String, String))()

        For i As Integer = 0 To n - 1
            Dim s As String = If(i < soArr.Length, soArr(i), soArr.LastOrDefault()).Trim()
            Dim nd As String = If(i < ngayArr.Length, ngayArr(i), ngayArr.LastOrDefault()).Trim()
            nd = Regex.Replace(nd, "\p{Cf}", "")

            If String.IsNullOrEmpty(s) AndAlso String.IsNullOrEmpty(nd) Then Continue For
            If String.IsNullOrEmpty(nd) Then nd = DateTime.Today.ToString("yyyy-MM-dd")

            rawList.Add(Tuple.Create(s, nd))
        Next

        If rawList.Count = 0 Then Return String.Empty

        ' Sắp xếp tăng dần theo ngày
        rawList.Sort(Function(a, b)
                         Dim da, db As DateTime
                         If DateTime.TryParse(a.Item2, da) AndAlso DateTime.TryParse(b.Item2, db) Then
                             Return da.CompareTo(db)
                         Else
                             Return String.Compare(a.Item2, b.Item2)
                         End If
                     End Function)

        ' Gom nhóm số theo ngày
        Dim groupByDate As New Dictionary(Of String, List(Of String))()
        For Each item In rawList
            Dim s = item.Item1
            Dim nd = item.Item2

            If Not groupByDate.ContainsKey(nd) Then
                groupByDate(nd) = New List(Of String)()
            End If
            groupByDate(nd).Add(s)
        Next

        Dim soNgayVi As New List(Of String)()
        Dim soNgayEn As New List(Of String)()

        For Each d In groupByDate
            Dim nd As String = d.Key
            Dim listSo = d.Value

            Dim ngayvn As String = nd
            Dim ngayen As String = nd

            If IsDate(nd) Then
                Dim dt As DateTime = Convert.ToDateTime(nd)
                ngayvn = dt.ToString("dd/MM/yyyy")
                ngayen = dt.ToString("MMM dd, yyyy", System.Globalization.CultureInfo.InvariantCulture)
            End If

            Dim soGhepVi As String
            Dim soGhepEn As String

            ' Ghép danh sách số
            If listSo.Count = 1 Then
                soGhepVi = listSo(0)
                soGhepEn = listSo(0)
            ElseIf listSo.Count = 2 Then
                soGhepVi = listSo(0) & " và " & listSo(1)
                soGhepEn = listSo(0) & " and " & listSo(1)
            Else
                soGhepVi = String.Join(", ", listSo.Take(listSo.Count - 1)) & " và " & listSo.Last()
                soGhepEn = String.Join(", ", listSo.Take(listSo.Count - 1)) & " and " & listSo.Last()
            End If

            soNgayVi.Add($"{soGhepVi} ngày {ngayvn}")
            soNgayEn.Add($"{soGhepEn} dated {ngayen}")
        Next

        Dim textVi As String = String.Join("; ", soNgayVi)
        Dim textEn As String = String.Join("; ", soNgayEn)

        Return "Kết quả đo kiểm số / *en*Test Report No*en#.: " & textVi & " / *en*" & textEn & "*en#"
    End Function

    Private Function CleanInput(s As String) As String
        If s Is Nothing Then Return String.Empty
        Dim t As String = s.Trim()
        ' loại BOM/zero-width and LTR/RTL marks nếu có
        t = t.Replace(ChrW(&HFEFF), "")
        t = t.Replace(ChrW(&H200B), "")
        t = t.Replace(ChrW(&H200E), "")
        t = t.Replace(ChrW(&H200F), "")
        t = t.Replace(ChrW(&H2060), "")
        ' loại các control chars
        t = Regex.Replace(t, "\p{C}", "")
        Return t.Trim()
    End Function

    ' Hàm debug: trả chuỗi chứa cả kết quả thực tế và báo cáo map nội bộ
    Public Function GhepChuoi_Debug(soStr As String, ngayStr As String, ctyStr As String, ctyEnStr As String) As String
        Dim builder As New StringBuilder()

        Dim soArr = If(soStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ngayArr = If(ngayStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ctyArr = If(ctyStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ctyEnArr = If(ctyEnStr, String.Empty).Split(New String() {"#*"}, StringSplitOptions.None)

        Dim n As Integer = Math.Min(Math.Min(soArr.Length, ngayArr.Length), Math.Min(ctyArr.Length, ctyEnArr.Length))
        builder.AppendLine("DEBUG REPORT")
        builder.AppendLine("Input lengths: so=" & soArr.Length & ", ngay=" & ngayArr.Length & ", cty=" & ctyArr.Length & ", ctyEn=" & ctyEnArr.Length)

        Dim dictCompanyDay As New Dictionary(Of String, List(Of String))()
        Dim dictCompanyDaysOrder As New Dictionary(Of String, List(Of String))()

        For i As Integer = 0 To n - 1
            Dim s As String = CleanInput(soArr(i))
            Dim nd As String = CleanInput(ngayArr(i))
            Dim c As String = CleanInput(ctyArr(i))
            Dim ce As String = CleanInput(ctyEnArr(i))

            builder.AppendLine($"ROW {i}: rawSo='{soArr(i)}' cleanSo='{s}' | rawNgay='{ngayArr(i)}' cleanNgay='{nd}' | rawCty='{ctyArr(i)}' cleanCty='{c}' | rawCtyEn='{ctyEnArr(i)}' cleanCtyEn='{ce}'")

            If String.IsNullOrWhiteSpace(s) AndAlso String.IsNullOrWhiteSpace(nd) AndAlso String.IsNullOrWhiteSpace(c) AndAlso String.IsNullOrWhiteSpace(ce) Then
                builder.AppendLine("  -> skipped (all empty)")
                Continue For
            End If

            Dim companyKey As String = c & "|" & ce
            Dim companyDayKey As String = companyKey & "|" & nd

            If Not dictCompanyDay.ContainsKey(companyDayKey) Then
                dictCompanyDay.Add(companyDayKey, New List(Of String)())
                If Not dictCompanyDaysOrder.ContainsKey(companyKey) Then
                    dictCompanyDaysOrder.Add(companyKey, New List(Of String)())
                End If
                dictCompanyDaysOrder(companyKey).Add(companyDayKey)
                builder.AppendLine("  -> new key: " & companyDayKey)
            End If

            If Not String.IsNullOrWhiteSpace(s) Then
                dictCompanyDay(companyDayKey).Add(s)
                builder.AppendLine("  -> added number '" & s & "' to key")
            Else
                builder.AppendLine("  -> number empty, not added")
            End If
        Next

        builder.AppendLine()
        builder.AppendLine("=== MAP CONTENTS ===")
        For Each ck In dictCompanyDaysOrder.Keys
            builder.AppendLine("CompanyKey: " & ck)
            For Each dayKey In dictCompanyDaysOrder(ck)
                builder.AppendLine("  DayKey: " & dayKey & " -> Count = " & dictCompanyDay(dayKey).Count)
                builder.AppendLine("    Values: " & String.Join(" | ", dictCompanyDay(dayKey)))
            Next
        Next

        ' Build final result (the same logic as final function)
        Dim resultLines As New List(Of String)()
        For Each companyKey In dictCompanyDaysOrder.Keys
            Dim partsVi As New List(Of String)()
            Dim partsEn As New List(Of String)()
            For Each companyDayKey In dictCompanyDaysOrder(companyKey)
                Dim tokens = companyDayKey.Split(New Char() {"|"c}, 3)
                Dim c As String = tokens(0)
                Dim ce As String = tokens(1)
                Dim nd As String = If(tokens.Length >= 3, tokens(2), String.Empty)

                Dim soList As List(Of String) = dictCompanyDay(companyDayKey)
                Dim soTextVi As String = String.Empty
                Dim soTextEn As String = String.Empty
                If soList IsNot Nothing AndAlso soList.Count > 0 Then
                    If soList.Count = 1 Then
                        soTextVi = soList(0)
                        soTextEn = soList(0)
                    Else
                        soTextVi = String.Join(" và ", soList)
                        soTextEn = String.Join(" and ", soList)
                    End If
                End If

                Dim ngayvn As String = nd
                Dim ngayen As String = nd
                If IsDate(nd) Then
                    Dim d As DateTime = Convert.ToDateTime(nd)
                    ngayvn = String.Format("{0:dd/MM/yyyy}", d)
                    ngayen = d.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture)
                End If

                Dim partVi As String = If(String.IsNullOrWhiteSpace(soTextVi), $"ngày {ngayvn}", $"{soTextVi} ngày {ngayvn}")
                Dim partEn As String = If(String.IsNullOrWhiteSpace(soTextEn), $"dated {ngayen}", $"{soTextEn} dated {ngayen}")

                partsVi.Add(partVi)
                partsEn.Add(partEn)
            Next

            Dim compTokens = companyKey.Split(New Char() {"|"c}, 2)
            Dim compVN As String = compTokens(0)
            Dim compEN As String = If(compTokens.Length > 1, compTokens(1), String.Empty)

            Dim textVi As String = String.Join(" và ", partsVi)
            If Not String.IsNullOrWhiteSpace(compVN) Then textVi &= " của " & compVN

            Dim textEn As String = String.Join(" and ", partsEn)
            If Not String.IsNullOrWhiteSpace(compEN) Then textEn &= " by " & compEN

            resultLines.Add("-!*- " & textVi & " / *en*" & textEn & "*en#")
        Next

        builder.AppendLine()
        builder.AppendLine("=== FINAL OUTPUT ===")
        If resultLines.Count > 1 Then
            Dim kq = String.Join(Environment.NewLine, resultLines)
            Dim header = $"Kết quả đo kiểm số / *en*Test Report No*en#.: {vbCrLf}"
            builder.AppendLine(header & kq.Replace("-!*-", "-"))
        ElseIf resultLines.Count = 1 Then
            builder.AppendLine("Kết quả: " & resultLines(0).Replace("-!*-", ""))
        Else
            builder.AppendLine("Kết quả: (empty)")
        End If

        Return builder.ToString()
    End Function

    Public Function GhepChuoi2(soStr As String, ngayStr As String, ctyStr As String, ctyEnStr As String) As String
        Dim result As New List(Of String)

        ' Tách dữ liệu
        Dim soArr = soStr.Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ngayArr = ngayStr.Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ctyArr = ctyStr.Split(New String() {"#*"}, StringSplitOptions.None)
        Dim ctyEnArr = ctyEnStr.Split(New String() {"#*"}, StringSplitOptions.None)

        ' Gom thành list object đơn giản
        Dim records As New List(Of Dictionary(Of String, String))
        For i = 0 To soArr.Length - 1
            Dim item As New Dictionary(Of String, String)
            item("So") = soArr(i)
            item("Ngay") = ngayArr(i)
            item("CongTy") = ctyArr(i)
            item("CongTyEn") = ctyEnArr(i)
            records.Add(item)
        Next

        ' Nhóm theo công ty (VN + EN) -> ngày
        Dim query = From r In records
                    Group r By CongTy = r("CongTy"), CongTyEn = r("CongTyEn") Into g1 = Group
                    Select New With {
                    .CongTy = CongTy,
                    .CongTyEn = CongTyEn,
                    .NgayGroups = From r2 In g1
                                  Group r2 By Ngay = r2("Ngay") Into g2 = Group
                                  Select New With {
                                      .Ngay = Ngay,
                                      .SoList = g2.Select(Function(x) x("So")).ToList()
                                  }
                }

        ' Xuất câu chữ
        For Each cty In query
            Dim ngayTextsVi As New List(Of String)
            Dim ngayTextsEn As New List(Of String)

            For Each ng In cty.NgayGroups
                Dim soTextVi As String
                Dim soTextEn As String

                If ng.SoList.Count > 1 Then
                    soTextVi = String.Join(" và ", ng.SoList)
                    soTextEn = String.Join(" and ", ng.SoList)
                Else
                    soTextVi = ng.SoList(0)
                    soTextEn = ng.SoList(0)
                End If

                Dim ngayvn As String = ng.Ngay
                Dim ngayen As String = ng.Ngay
                If IsDate(ng.Ngay) Then
                    Dim ngay12 As DateTime = Convert.ToDateTime(ng.Ngay)
                    ngayvn = $"{ngay12:dd/MM/yyyy}"
                    ngayen = Convert.ToDateTime(ngay12).ToString("MMM dd, yyyy", New CultureInfo("en-US"))
                End If

                ngayTextsVi.Add(soTextVi & " ngày " & ngayvn)
                ngayTextsEn.Add(soTextEn & " dated " & ngayen)
            Next

            Dim ctyTextVi As String = String.Join(" và ", ngayTextsVi) & " của " & cty.CongTy
            Dim ctyTextEn As String = String.Join(" and ", ngayTextsEn) & " by " & cty.CongTyEn

            ' Ghép 1 dòng: Tiếng Việt / Tiếng Anh
            result.Add($"-!*- {ctyTextVi} / *en*{ctyTextEn}*en#")
        Next
        Dim kq As String
        If result.Count > 1 Then
            ' Ghép các công ty bằng xuống dòng
            kq = String.Join(Environment.NewLine, result)
            kq = $"Kết quả đo kiểm số / *en*Test Report No*en#.: {vbCrLf}{kq.Replace("-!*-", "-")}"
        Else
            kq = $"Kết quả đo kiểm số / *en*Test Report No*en#.:{result(0).Replace("-!*-", "")}"
        End If

        Return kq
    End Function

    Private Sub ChenChiSo(ByVal OldWord As String, ByVal SoCanChen As String, ByVal IsSuperscript As Boolean)
        For Each element In document.GetChildElements(True, ElementType.Paragraph)
            Dim paragraph = DirectCast(element, Paragraph)

            For i As Integer = 0 To paragraph.Inlines.Count - 1
                Dim run = TryCast(paragraph.Inlines(i), Run)
                If run IsNot Nothing AndAlso run.Text.Contains(OldWord) Then

                    Dim index = run.Text.IndexOf(OldWord)
                    Dim insertPos = index + OldWord.Length

                    Dim before = run.Text.Substring(0, insertPos)
                    Dim after = run.Text.Substring(insertPos)

                    ' Xóa run cũ
                    paragraph.Inlines.RemoveAt(i)

                    ' Thêm phần trước (giữ format cũ)
                    Dim runBefore As New Run(document, before)
                    runBefore.CharacterFormat = run.CharacterFormat.Clone()
                    paragraph.Inlines.Insert(i, runBefore)
                    i += 1

                    ' Thêm số mũ / chỉ số (giữ format cũ)
                    Dim newRun As New Run(document, SoCanChen)
                    newRun.CharacterFormat = run.CharacterFormat.Clone()
                    If IsSuperscript Then
                        newRun.CharacterFormat.Superscript = True
                    Else
                        newRun.CharacterFormat.Subscript = True
                    End If
                    paragraph.Inlines.Insert(i, newRun)
                    i += 1

                    ' Thêm phần sau (nếu còn, giữ format cũ)
                    If after <> "" Then
                        Dim runAfter As New Run(document, after)
                        runAfter.CharacterFormat = run.CharacterFormat.Clone()
                        paragraph.Inlines.Insert(i, runAfter)
                    End If

                    Exit Sub
                End If
            Next
        Next
    End Sub

    Private Sub ReplaceOrdinalSuperscript()

        For Each element In document.GetChildElements(True, ElementType.Paragraph)
            Dim paragraph = DirectCast(element, Paragraph)

            Dim i As Integer = 0
            While i < paragraph.Inlines.Count

                Dim run = TryCast(paragraph.Inlines(i), Run)
                If run Is Nothing Then
                    i += 1
                    Continue While
                End If

                Dim text As String = run.Text
                Dim idx As Integer = 0
                Dim replaced As Boolean = False

                While idx < text.Length - 2   ' cần ít nhất ^ + 2 ký tự

                    ' kiểm tra có dấu ^
                    If text(idx) = "^"c Then

                        Dim suffix As String = text.Substring(idx + 1, 2).ToLower()

                        If suffix = "st" OrElse suffix = "nd" OrElse suffix = "rd" OrElse suffix = "th" Then

                            ' tìm phần số đứng trước ^
                            Dim startNum As Integer = idx - 1
                            While startNum >= 0 AndAlso Char.IsDigit(text(startNum))
                                startNum -= 1
                            End While
                            startNum += 1

                            If startNum < idx Then
                                Dim numberPart As String = text.Substring(startNum, idx - startNum)

                                ' cắt text (loại bỏ dấu ^)
                                Dim before As String = text.Substring(0, startNum) & numberPart
                                Dim after As String = text.Substring(idx + 3)

                                ' xóa run cũ
                                paragraph.Inlines.RemoveAt(i)

                                ' run trước + số
                                Dim runBefore As New Run(document, before)
                                runBefore.CharacterFormat = run.CharacterFormat.Clone()
                                paragraph.Inlines.Insert(i, runBefore)
                                i += 1

                                ' run hậu tố mũ (st/nd/rd/th)
                                Dim runSup As New Run(document, suffix)
                                runSup.CharacterFormat = run.CharacterFormat.Clone()
                                runSup.CharacterFormat.Superscript = True
                                paragraph.Inlines.Insert(i, runSup)
                                i += 1

                                ' run sau
                                If after <> "" Then
                                    Dim runAfter As New Run(document, after)
                                    runAfter.CharacterFormat = run.CharacterFormat.Clone()
                                    paragraph.Inlines.Insert(i, runAfter)
                                End If

                                replaced = True
                                Exit While
                            End If
                        End If
                    End If

                    idx += 1
                End While

                If Not replaced Then
                    i += 1
                End If

            End While
        Next

    End Sub

    Private Sub ReplaceOrdinalSuperscript1()

        For Each element In document.GetChildElements(True, ElementType.Paragraph)
            Dim paragraph = DirectCast(element, Paragraph)

            Dim i As Integer = 0
            While i < paragraph.Inlines.Count

                Dim run = TryCast(paragraph.Inlines(i), Run)
                If run Is Nothing Then
                    i += 1
                    Continue While
                End If

                Dim text As String = run.Text
                Dim idx As Integer = 0
                Dim replaced As Boolean = False

                While idx < text.Length

                    ' Tìm vị trí kết thúc st/nd/rd/th
                    Dim suffix As String = ""
                    If idx + 1 < text.Length Then
                        suffix = text.Substring(idx, Math.Min(2, text.Length - idx)).ToLower()
                    End If

                    If suffix = "st" OrElse suffix = "nd" OrElse suffix = "rd" OrElse suffix = "th" Then

                        ' Tìm phần số đứng trước
                        Dim startNum As Integer = idx - 1
                        While startNum >= 0 AndAlso Char.IsDigit(text(startNum))
                            startNum -= 1
                        End While
                        startNum += 1

                        If startNum < idx Then
                            Dim numberPart As String = text.Substring(startNum, idx - startNum)

                            ' Cắt text
                            Dim before As String = text.Substring(0, startNum) & numberPart
                            Dim after As String = text.Substring(idx + 2)

                            ' Xóa run cũ
                            paragraph.Inlines.RemoveAt(i)

                            ' Run trước + số
                            Dim runBefore As New Run(document, before)
                            runBefore.CharacterFormat = run.CharacterFormat.Clone()
                            paragraph.Inlines.Insert(i, runBefore)
                            i += 1

                            ' Run hậu tố mũ
                            Dim runSup As New Run(document, suffix)
                            runSup.CharacterFormat = run.CharacterFormat.Clone()
                            runSup.CharacterFormat.Superscript = True
                            paragraph.Inlines.Insert(i, runSup)
                            i += 1

                            ' Run sau
                            If after <> "" Then
                                Dim runAfter As New Run(document, after)
                                runAfter.CharacterFormat = run.CharacterFormat.Clone()
                                paragraph.Inlines.Insert(i, runAfter)
                            End If

                            replaced = True
                            Exit While
                        End If
                    End If

                    idx += 1
                End While

                If Not replaced Then
                    i += 1
                End If

            End While
        Next

    End Sub


    Private Sub btDel_Click(sender As Object, e As EventArgs) Handles btDel.Click
        btExportGcn.Enabled = False
        btDel.Enabled = False
        If byGcn.Checked = True Then
            If MsgBox($"Xác nhận xóa dòng có số GCN là '{lblsogcn.Text}'", vbYesNo) = vbYes Then
                MyUpdateData($"DELETE FROM {BangCnhq} WHERE so_gcn='{lblsogcn.Text}' AND nguoi_xu_ly='{hoten}'")
                frmMain.tmLoad.Enabled = True
            End If
        Else
            If MsgBox($"Xác nhận xóa dòng có số hồ sơ là '{lblsohoso.Text}'", vbYesNo) = vbYes Then
                MyUpdateData($"DELETE FROM {BangCnhq} WHERE so_ho_so='{lblsohoso.Text}' AND nguoi_xu_ly='{hoten}'")
                frmMain.tmLoad.Enabled = True
            End If
        End If

        Me.Close()
    End Sub

    Private Sub byGcn_CheckedChanged(sender As Object, e As EventArgs) Handles byGcn.CheckedChanged
        btDel.Text = $"Xóa GCN số: {sogcn}"
    End Sub

    Private Sub byHs_CheckedChanged(sender As Object, e As EventArgs) Handles byHs.CheckedChanged
        btDel.Text = $"Xóa hồ sơ số: {sohoso}"
    End Sub

    Private Sub btExportTbp_Click(sender As Object, e As EventArgs)
        Dim frm = New frmTbp
        frm.ShowDialog()
    End Sub
End Class