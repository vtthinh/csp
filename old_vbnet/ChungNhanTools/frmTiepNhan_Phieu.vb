
Imports System.IO
Imports GemBox.Document

Public Class frmTiepNhan_Phieu
    Public duoitbp As String
    Dim dt As DataTable

    Private Sub frmTiepNhan_Phieu_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        GC1.Text = "Số hồ sơ: " + sohoso
        Dim stringHS As String = "Văn bản đề nghị chứng nhận hợp quy,Giấy tờ về tư cách pháp nhân,Tài liệu kỹ thuật,Kết quả đo kiểm,Quy trình sản xuất,Quy trình bảo đảm chất lượng,Chứng chỉ hệ thống quản lý chất lượng,Tài liệu khác"
        Dim stringHSs As String() = Split(stringHS, ",")
        Dim sql As String = $"SELECT so_ho_so,ngay_tiep_nhan,email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,
        don_vi_de_nghi_cnhq_vn,phuong_thuc_chung_nhan,nguon_goc_nhap_khau_sxtn,nguoi_lien_he,ten_san_pham_vn,nguoi_tiep_nhan,
        group_concat(ky_hieu separator '; ') ky_hieu,hsgom,ghichu,qrcode FROM tblcnhq WHERE so_ho_so = '{sohoso}' GROUP BY so_ho_so,ten_san_pham_vn"
        dt = MyLoadDataTable(sql)
        'Debug.Print(sql)
        ckcHSGom.Items.AddRange(stringHSs)
        If dt.Rows.Count > 0 Then
            Dim hsgoms As String() = Split(dt.Rows(0).Item("hsgom").ToString, ",")
            For i As Integer = 0 To hsgoms.Length - 1
                If ckcHSGom.Items.Contains(hsgoms(i).Trim) Then
                    ckcHSGom.Items(i).CheckState = CheckState.Checked
                End If
            Next
            txtGhiChu.Text = dt.Rows(0).Item("ghichu").ToString

            Dim qrpath As String = $"{RootFolder}\QRCode"
            If Not IO.Directory.Exists(qrpath) Then IO.Directory.CreateDirectory(qrpath)
            qrpath += $"\QR-HS-{ToSafeFileName(sohoso)}.png"

            If FileExists(qrpath) = False Then
                qrpath = CreateQRCodeTron(dt.Rows(0).Item("qrcode").ToString, ToSafeFileName(sohoso))
            End If

            If qrpath <> "" Then
                QrCode.Image = Image.FromFile(qrpath)
            End If
        End If
    End Sub

    Private Sub btExportPhieuNhan_Click(sender As Object, e As EventArgs) Handles btExportPhieuNhan.Click
        Dim PnFolder As String = $"{RootFolder}\Phiếu nhận"
        FolderBrowserDialog.SelectedPath = GetFromReg("pnfolder")
        If FolderBrowserDialog.ShowDialog = DialogResult.OK Then
            PnFolder = FolderBrowserDialog.SelectedPath
            SaveToReg("pnfolder", FolderBrowserDialog.SelectedPath)
        Else
            Exit Sub
        End If

        btExportPhieuNhan.Enabled = False

        CreateFolder(PnFolder)

        Dim sql As String = $"SELECT so_ho_so,ngay_tiep_nhan,email_nhan_hoa_don,ten_don_vi_bao_phi,ma_so_dn_bao_phi,dia_chi_dkkd_don_vi_bao_phi,
        don_vi_de_nghi_cnhq_vn,phuong_thuc_chung_nhan,nguon_goc_nhap_khau_sxtn,nguoi_lien_he,tra_kq_tai,hinh_thuc_tra,loaihinh_dn_cnhq,
        group_concat(DISTINCT ten_san_pham_vn ORDER BY ten_san_pham_vn SEPARATOR '; ') ten_san_pham_vn,nguoi_tiep_nhan,hinhthuc,
        group_concat(ky_hieu separator '; ') ky_hieu,hsgom,ghichu,hinh_thuc_nop_hs FROM tblcnhq WHERE so_ho_so = '{sohoso}' GROUP BY so_ho_so"
        dt = MyLoadDataTable(sql)

        Dim so_ho_so As String = dt.Rows(0).Item("so_ho_so").ToString
        Dim ngay_tiep_nhan As String = dt.Rows(0).Item("ngay_tiep_nhan").ToString
        Dim email_nhan_hoa_don As String = dt.Rows(0).Item("email_nhan_hoa_don").ToString
        Dim ten_don_vi_bao_phi As String = dt.Rows(0).Item("ten_don_vi_bao_phi").ToString
        Dim don_vi_de_nghi_cnhq_vn As String = dt.Rows(0).Item("don_vi_de_nghi_cnhq_vn").ToString
        Dim phuong_thuc_chung_nhan As String = dt.Rows(0).Item("phuong_thuc_chung_nhan").ToString
        Dim nguon_goc_nhap_khau_sxtn As String = dt.Rows(0).Item("nguon_goc_nhap_khau_sxtn").ToString
        Dim nguoi_lien_he As String = dt.Rows(0).Item("nguoi_lien_he").ToString
        Dim ten_san_pham_vn As String = dt.Rows(0).Item("ten_san_pham_vn").ToString.Replace(".THIẾT", "THIẾT")
        Dim ky_hieu As String = dt.Rows(0).Item("ky_hieu").ToString
        Dim nguoi_tiep_nhan As String = dt.Rows(0).Item("nguoi_tiep_nhan").ToString
        Dim hinh_thuc_nop_hs As String = dt.Rows(0).Item("hinh_thuc_nop_hs").ToString
        Dim hinhthuc As String = dt.Rows(0).Item("hinhthuc").ToString
        Dim tra_kq_tai As String = dt.Rows(0).Item("tra_kq_tai").ToString
        Dim hinh_thuc_tra As String = dt.Rows(0).Item("hinh_thuc_tra").ToString
        Dim loaihinh_dn_cnhq As String = dt.Rows(0).Item("loaihinh_dn_cnhq").ToString

        Dim pre_sobgs As String() = Split(so_ho_so, "/")
        Dim pre_sobg As String

        If pre_sobgs.Length = 3 Then
            pre_sobg = $"{pre_sobgs(0)}/{pre_sobgs(1)}/"
        Else
            MsgBox($"Số tiếp nhận ({so_ho_so}) không đúng cấu trúc!", vbInformation)
            Exit Sub
        End If

        Select Case phongban.ToLower
            Case "chi nhánh miền nam"
                duoitbp = pre_sobg + "BG-CNMN"
            Case "chi nhánh miền trung"
                duoitbp = pre_sobg + "BG-CNMT"
            Case Else
                duoitbp = pre_sobg + "BG-MC"
        End Select

        Dim ngaynhan As Date = Now
        If IsDate(ngay_tiep_nhan) = True Then
            ngaynhan = Convert.ToDateTime(ngay_tiep_nhan)
        End If

        Dim ngaytn As String = $"{tinh}, ngày {ngaynhan.Day:00} tháng {ngaynhan.Month:00} năm {ngaynhan:yyyy}"
        Dim tbpFilePath As String = $"{PnFolder}\PN-HS-{pre_sobgs(1)}-{pre_sobgs(0)}.docx"
        document = DocumentModel.Load(tempBm4)
        document.Content.Replace("#ngaytn", ngaytn)
        document.Content.Replace("#sohs", so_ho_so)
        document.Content.Replace("#dvdn", don_vi_de_nghi_cnhq_vn)
        document.Content.Replace("#dvhd", ten_don_vi_bao_phi)
        document.Content.Replace("#tensp", ten_san_pham_vn)
        document.Content.Replace("#kyhieu", ky_hieu)
        document.Content.Replace("#nguongoc", $"{nguon_goc_nhap_khau_sxtn}")
        document.Content.Replace("#ptcn", phuong_thuc_chung_nhan)
        If hinh_thuc_nop_hs = "Nộp HS qua bưu điện" Then
            document.Content.Replace("#hinh_thuc_nop_hs", "Nộp hồ sơ qua bưu điện")
        Else
            document.Content.Replace("#hinh_thuc_nop_hs", "")
        End If

        document.Content.Replace("#nguoitn", hoten)
        document.Content.Replace("#nguoinop", nguoi_lien_he)
        Dim hsgom As String = ""

        For i As Integer = 0 To ckcHSGom.ItemCount - 1
            If ckcHSGom.Items(i).CheckState = CheckState.Checked Then
                document.Content.Replace($"#hsgom{i + 1}", $"{ChrW(&H2611)} {ckcHSGom.Items(i)}")
                If hsgom = "" Then
                    hsgom = ckcHSGom.Items(i).ToString
                Else
                    hsgom += "," + ckcHSGom.Items(i).ToString
                End If
            Else
                document.Content.Replace($"#hsgom{i + 1}", $"{ChrW(&H2610)} {ckcHSGom.Items(i)}")
            End If
        Next
        MyUpdateData($"UPDATE tblcnhq SET hsgom='{hsgom}', ghichu='{txtGhiChu.Text}' WHERE so_ho_so='{so_ho_so}'")

        If FileExists(tbpFilePath) = True Then
            Try
                Kill(tbpFilePath)
            Catch ex As Exception
                MsgBox("Bạn đang mở file cũ, hãy đóng file cũ lại rồi nhấn OK để tiếp tục!", vbInformation)
            End Try

        End If
        Select Case hinhthuc
            Case "Combo toàn phần"
                document.Content.Replace("#yes", ChrW(&H2611))
                document.Content.Replace("#no", ChrW(&H2610))
            Case Else
                document.Content.Replace("#no", ChrW(&H2611))
                document.Content.Replace("#yes", ChrW(&H2610))
        End Select

        Select Case hinh_thuc_tra
            Case "Trả trực tiếp"
                document.Content.Replace("#tt", ChrW(&H2611))
                document.Content.Replace("#cpn", ChrW(&H2610))
            Case "Trả Chuyển phát nhanh"
                document.Content.Replace("#cpn", ChrW(&H2611))
                document.Content.Replace("#tt", ChrW(&H2610))
            Case Else
                document.Content.Replace("#cpn", ChrW(&H2610))
                document.Content.Replace("#tt", ChrW(&H2610))
        End Select

        Select Case loaihinh_dn_cnhq
            Case "Chứng nhận mới"
                document.Content.Replace("#lh1", ChrW(&H2611))
                document.Content.Replace("#lh2", ChrW(&H2610))
                document.Content.Replace("#lh3", ChrW(&H2610))
            Case "Chứng nhận mở rộng"
                document.Content.Replace("#lh1", ChrW(&H2610))
                document.Content.Replace("#lh2", ChrW(&H2611))
                document.Content.Replace("#lh3", ChrW(&H2610))
            Case "Chứng nhận lại"
                document.Content.Replace("#lh1", ChrW(&H2610))
                document.Content.Replace("#lh2", ChrW(&H2610))
                document.Content.Replace("#lh3", ChrW(&H2611))
            Case Else
                document.Content.Replace("#lh1", ChrW(&H2610))
                document.Content.Replace("#lh2", ChrW(&H2610))
                document.Content.Replace("#lh3", ChrW(&H2610))
        End Select

        Select Case tra_kq_tai
            Case "Trả KQ tại MB"
                document.Content.Replace("#mb", ChrW(&H2611))
                document.Content.Replace("#mn", ChrW(&H2610))
                document.Content.Replace("#mt", ChrW(&H2610))
            Case "Trả KQ tại MN"
                document.Content.Replace("#mb", ChrW(&H2610))
                document.Content.Replace("#mn", ChrW(&H2611))
                document.Content.Replace("#mt", ChrW(&H2610))
            Case "Trả KQ tại MT"
                document.Content.Replace("#mb", ChrW(&H2610))
                document.Content.Replace("#mn", ChrW(&H2610))
                document.Content.Replace("#mt", ChrW(&H2611))
            Case Else
                document.Content.Replace("#mb", ChrW(&H2610))
                document.Content.Replace("#mn", ChrW(&H2610))
                document.Content.Replace("#mt", ChrW(&H2610))
        End Select

        document.Content.Replace("#ghichu", txtGhiChu.Text.Trim)
        Dim qrpath As String = $"{RootFolder}\QRCode"
        If Not IO.Directory.Exists(qrpath) Then IO.Directory.CreateDirectory(qrpath)
        qrpath += $"\QR-HS-{ToSafeFileName(sohoso)}.png"
        Dim qrcodepath As String = qrpath
        If FileExists(qrpath) = False Then
            qrcodepath = CreateQRCodeTron(MD5Hash(so_ho_so + nguoi_tiep_nhan), ToSafeFileName(so_ho_so))
        End If

        If qrcodepath <> "" Then
            Dim pictures = document.GetChildElements(True).OfType(Of Picture)().ToList()

            If pictures.Count = 0 Then Exit Sub

            Dim pic = pictures(0)

            pic.PictureStream = New MemoryStream(File.ReadAllBytes(qrcodepath))
        End If

        document.Save(tbpFilePath)

        Me.Close()
        OpenFolder(PnFolder)
    End Sub
End Class