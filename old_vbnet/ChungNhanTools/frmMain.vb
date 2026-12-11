
Imports System.Threading.Tasks
Imports DevExpress.XtraEditors.Repository
Imports DevExpress.XtraGrid.Views.Grid

Public Class frmMain
    Private RowClicked As Integer = 0
    Private LastSoHs As String
    Private limit As Integer = 300
    Private LastId2 As Integer = 0
    Private dkloc1 As String = "ngay_cap_gcn IS NULL"
    Private dkloc2 As String = "so_ho_so IS NOT NULL"
    Private ShowOldVersion As Boolean

    Private Sub mnuCanbo_Click(sender As Object, e As EventArgs) Handles mnuCanbo.Click
        Dim frm = New frmCanbo
        frm.ShowDialog()
    End Sub

    Private Sub mnuKh_Click(sender As Object, e As EventArgs) Handles mnuKh.Click
        Dim frm = New frmDn
        frm.ShowDialog()
    End Sub

    Private Sub frmMain_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        GridControl1.Dock = DockStyle.Fill 'Bị tràn lên cả Layout
        ShowOldVersion = Convert.ToBoolean(IIf(GetFromReg("oldversion") = "", False, GetFromReg("oldversion")))
        If ShowOldVersion = True Then
            SplitContainerControl1.PanelVisibility = DevExpress.XtraEditors.SplitPanelVisibility.Both
        Else
            SplitContainerControl1.PanelVisibility = DevExpress.XtraEditors.SplitPanelVisibility.Panel1
        End If

        FormatGrid(GridView1)
        FormatGrid(GridView2)

        ApplyVietnamCulture()
        serial = GetBIOSSerialNumber()
        mnuversion.Text = "Phiên bản " + Application.ProductVersion
        frmLogin.ShowDialog()

    End Sub

    Private Sub frmMain_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed
        If NeedUpdate = True Then
            Dim FileBak As String = $"{Application.StartupPath}\ChungNhanTools {Application.ProductVersion}.bak"
            Dim FileUpd As String = $"{Application.StartupPath}\NewUpdate\ChungNhanTools.exe"
            Dim FileExe As String = $"{Application.StartupPath}\ChungNhanTools.exe"
            If FileExists(FileBak) = True Then Kill(FileBak)

            Rename(FileExe, FileBak)

            FileCopy(FileUpd, FileExe)

            MsgBox($"Đã tải thành công. Chương trình sẽ tự khởi động lại!", vbInformation)

            OpenFile(FileExe)

        End If

        If email <> "" AndAlso LoginSuccess = True Then
            savelog("Tắt ứng dụng")
        End If
    End Sub

    Private Sub tmLoad_Tick(sender As Object, e As EventArgs) Handles tmLoad.Tick
        tmLoad.Enabled = False
        NeedReload = False
        Cursor = Cursors.WaitCursor
        Application.DoEvents()
        mnuUser.Text = hoten.ToUpper
        If level < 2 Then
            'BtLayMauPt7.Visible = True
        Else
            'BtLayMauPt7.Visible = False
        End If
        'CreateQRCodeTron("https://drive.google.com/drive/folders/1-3qFJ0z32jhzreloW2NnLblulroTroth?usp=sharing", "Tai_lieu_hoi_nghi_2026")

        btDel.Visible = quyentn
        bt1ThemSp.Visible = quyentn
        BtSetCombo.Visible = quyentn
        bt5GiaoXuLy.Visible = quyengv
        btLuanChuyen.Visible = quyengv
        btDaNopPhi.Visible = quyenkt
        btTiepNhan.Visible = quyentn
        btDNGiaHanXL.Visible = quyenxl
        btGiaHanXL.Visible = quyenlc
        BtSetCombo.Visible = quyentn

        If hoten.ToLower = "vũ trọng thinh" Then
            mnuUploadFileMau.Visible = True
            mnuSql2Excel.Visible = True
            mnuUploadFileUpdate.Visible = True
            mnuExcelToSql.Visible = True
        Else
            mnuUploadFileMau.Visible = False
            mnuSql2Excel.Visible = False
            mnuUploadFileUpdate.Visible = False
            mnuExcelToSql.Visible = False
        End If

        If level = 0 Then
            mnuChangeAdmin.Visible = True
            mnuCanbo.Visible = True
        Else
            mnuChangeAdmin.Visible = False
            mnuCanbo.Visible = False
        End If

        MyUpdateData("UPDATE tblcnhq SET so_gcn = CONCAT('T', CASE WHEN LENGTH(id) < 4 THEN LPAD(id, 4, '0') ELSE id END, 'DDMMYYSPPPTL') WHERE so_gcn IS NULL")
        If level <> 0 Then
            dkloc2 = $"(nguoi_xu_ly='{hoten}' OR nguoi_tham_dinh='{hoten}')"
        Else
            dkloc2 = $"id IS NOT NULL"
        End If

        Dim ListTrangThai As String = "'Hoàn thành','Không cấp GCN','HS cũ','Kết thúc xử lý','Hủy'"
        If OptAll.Checked = True Then
            If abc = "" Then
                If quyengv = False AndAlso quyentn = False Then
                    dkloc1 = $"((nguoi_xu_ly='{hoten}' AND {TrangthaiNXL}) OR (nguoi_tham_dinh='{hoten}' AND {TrangthaiNTD}))  OR nguoi_tiep_nhan='{hoten}' OR trang_thai IN ({ListTrangThai})"
                Else
                    dkloc1 = $"ma_i='{ma_i}' OR RIGHT(so_ho_so,2)='{mien}' OR nguoi_tiep_nhan='{hoten}'"
                End If
            Else
                dkloc1 = $"ma_i IN({abc}) OR RIGHT(so_ho_so,2)='{mien}' OR nguoi_tiep_nhan='{hoten}'"
            End If
            If quyentdtt = True Then
                dkloc1 = $"ma_i IS NOT NULL"
            End If
        Else
            If abc = "" Then
                If quyengv = False AndAlso quyentn = False Then
                    dkloc1 = $"((nguoi_xu_ly='{hoten}' AND {TrangthaiNXL}) OR (nguoi_tham_dinh='{hoten}' AND {TrangthaiNTD})) AND trang_thai NOT IN ({ListTrangThai})"
                Else
                    dkloc1 = $"trang_thai NOT IN ({ListTrangThai}) AND (ma_i='{ma_i}' OR RIGHT(so_ho_so,2)='{mien}' OR nguoi_tiep_nhan='{hoten}')"
                End If
            Else
                dkloc1 = $"trang_thai NOT IN ({ListTrangThai}) AND (ma_i IN({abc}) OR RIGHT(so_ho_so,2)='{mien}' OR nguoi_tiep_nhan='{hoten}')"
            End If
            If quyentdtt = True Then
                dkloc1 = $"trang_thai NOT IN ({ListTrangThai}) AND ma_i IS NOT NULL"
            End If
        End If
        Dim OrderBy As String = "t.updated"
        If quyentdtt = False Then
            OrderBy = "YEAR(t.ngay_tiep_nhan) DESC,t.so_ho_so DESC,t.trang_thai"
        End If
        Dim sql1 As String = $"
        SELECT 
            CONCAT_WS('\n', 
                CONCAT('+ Số hồ sơ:             ','<b>',t.so_ho_so,'</b>'), 
                CONCAT('+ Ngày đăng ký:    ',t.ngay_tiep_nhan), 
                CONCAT('+ Ngày tiếp nhận:  ',t.ngay_tiep_nhan_2), 
                CONCAT('+ Ngày giao xử lý: ',t.ngaygiaoxuly), 
                CONCAT('+ Ngày gửi TDTT: ',t.time_gui_tdtt), 
                CONCAT('+ Ngày hết hạn:    ','<b>',t.deadline,'</b>'), 
                CONCAT('+ Ngày cấp GCN:    ',t.ngay_cap_gcn) 
            ) AS 'Thông tin hồ sơ',

            t.so_ho_so AS 'Số hồ sơ',
            t.ngay_tiep_nhan AS 'Ngày tiếp nhận',
            CONCAT_WS('\n', 
                CONCAT('+ NTN: ',t.nguoi_tiep_nhan), 
                CONCAT('+ NPC: ',t.nguoigiao)
            ) AS 'Người tiếp nhận, phân công',
            t.nguoi_xu_ly AS 'Người xử lý',
            t.nguoi_tham_dinh AS 'Người thẩm định',
            t.don_vi_de_nghi_cnhq_vn AS 'Đơn vị đề nghị chứng nhận hợp quy',
            t.phuong_thuc_chung_nhan AS 'PT',
            t.ngaygiaoxuly AS 'Ngày giao xử lý',
            t.deadline AS 'Ngày hết hạn',
            t.trang_thai AS 'Trạng thái hồ sơ',
            CASE WHEN t.deadline_new IS NOT NULL THEN 'Gia hạn xử lý' ELSE '' END AS 'Trạng thái gia hạn',
            t.SoSP AS 'Số SP',

            (
                SELECT GROUP_CONCAT(DISTINCT k.sothongbaonoptien SEPARATOR '\n')
                FROM tblbaophi k WHERE k.idpheduyet = t.idpheduyet AND RIGHT(k.sothongbaonoptien,2)<>'DT'
            ) AS 'Số thông báo phí',

            t.SoGCN AS 'Số giấy chứng nhận',

            t.truongdoan,
            t.thanhvien,
            t.gcnthaythe,
            t.dadoc,
            t.last_edit,
            t.ngay_cap_gcn,
            t.so_serial_phoi_gcn AS 'Số Serial phôi GCN',
            (
                SELECT GROUP_CONCAT(
                    CONCAT(
                        '+ Thời gian: ', DATE_FORMAT(lc.created,'%d/%m/%Y %H:%i'), '\n',
                        '+ Chuyển từ: ', lc.chuyen_tu, '\n',
                        '+ Chuyển đến: ', lc.chuyen_den, '\n',
                        '+ Phê duyệt: ', lc.lddv
                    )
                    ORDER BY lc.created
                    SEPARATOR '\n\n'
                )
                FROM tblluanchuyen lc
                WHERE lc.so_ho_so = t.so_ho_so
            ) AS 'Hồ sơ luân chuyển',t.`Hình thức Combo`,t.idpheduyet,t.cap_gcn,t.cap_tbp,DATE_FORMAT(t.updated,'%d/%m/%Y %H:%i') AS 'Thời gian cập nhật'

        FROM
        (
            SELECT
                so_ho_so,
                trang_thai,

                MAX(ngay_tiep_nhan) AS ngay_tiep_nhan,
                MAX(ngay_tiep_nhan_2) AS ngay_tiep_nhan_2,
                MAX(nguoi_tiep_nhan) AS nguoi_tiep_nhan,
                MAX(nguoigiao) AS nguoigiao,
                MAX(nguoi_xu_ly) AS nguoi_xu_ly,
                MAX(nguoi_tham_dinh) AS nguoi_tham_dinh,

                MAX(don_vi_de_nghi_cnhq_vn) AS don_vi_de_nghi_cnhq_vn,
                MAX(phuong_thuc_chung_nhan) AS phuong_thuc_chung_nhan,

                MAX(ngaygiaoxuly) AS ngaygiaoxuly,
                MAX(time_gui_tdtt) AS time_gui_tdtt,
                MAX(deadline) AS deadline,

                COUNT(*) AS SoSP,

                GROUP_CONCAT(
                    DISTINCT so_thong_bao_nop_tien
                    SEPARATOR '\n'
                ) AS SoThongBaoPhi,

                GROUP_CONCAT(
                    so_gcn
                    SEPARATOR '\n'
                ) AS SoGCN,

                MAX(truongdoan) AS truongdoan,
                MAX(thanhvien) AS thanhvien,
                MAX(gcnthaythe) AS gcnthaythe,
                MAX(dadoc) AS dadoc,
                MAX(last_edit) AS last_edit,
                MAX(ngay_cap_gcn) AS ngay_cap_gcn,
                MAX(hinhthuc) AS 'Hình thức Combo',
                MAX(deadline_new) AS 'deadline_new',
                MAX(so_serial_phoi_gcn) AS so_serial_phoi_gcn,idpheduyet,cap_gcn,cap_tbp,updated

            FROM tblcnhq

            WHERE {dkloc1}

            GROUP BY so_ho_so,trang_thai,idpheduyet

        ) t
        ORDER BY {OrderBy}"

        Dim dt1 As DataTable = MyLoadDataTable(sql1)
        If dt1.Rows.Count > 0 Then
            LastSoHs = dt1.Rows(0).Item(0).ToString
        Else
            LastSoHs = ""
        End If
        'Debug.Print(sql1)
        GridControl1.DataSource = dt1
        bindControl(lblsohs1, dt1, "Số hồ sơ")
        bindControl(lblTrangThai, dt1, "Trạng thái hồ sơ")
        bindControl(lblPt, dt1, "PT")
        bindControl(lblNxl, dt1, "Người xử lý")
        bindControl(lblNtd, dt1, "Người thẩm định")
        bindControl(lblTd, dt1, "truongdoan")
        bindControl(lblTv, dt1, "thanhvien")
        bindControl(lblGCNThayThe, dt1, "gcnthaythe")
        bindControl(lblLastEdit, dt1, "last_edit")
        bindControl(LblDaGiaHan, dt1, "Trạng thái gia hạn")
        bindControl(lblidpheduyet, dt1, "idpheduyet")
        Dim ListRepoMemo As String() = {"Thông tin hồ sơ", "Người tiếp nhận, phân công", "Đơn vị đề nghị chứng nhận hợp quy", "Số thông báo phí", "Số giấy chứng nhận", "Hồ sơ luân chuyển", "Hình thức Combo"}
        For i As Integer = 0 To ListRepoMemo.Length - 1
            AddRepoMemo(GridControl1, GridView1, ListRepoMemo(i))
        Next
        For i As Integer = 0 To dt1.Columns.Count - 1
            If dt1.Columns(i).DataType.ToString = "System.DateTime" Then
                GridView1.Columns(i).Width = 100
                GridView1.Columns(i).OptionsColumn.FixedWidth = True
                GridView1.Columns(i).AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
                AddRepoDate(GridControl1, GridView1, i)
            End If
        Next
        With GridView1
            .Columns("Số hồ sơ").Visible = False
            .Columns("Ngày tiếp nhận").Visible = False
            .Columns("Ngày giao xử lý").Visible = False
            .Columns("Ngày hết hạn").Visible = False
            .Columns("Người tiếp nhận, phân công").Width = 170 : .Columns("Người tiếp nhận, phân công").OptionsColumn.FixedWidth = True
            .Columns("idpheduyet").Visible = False
            .Columns("Số Serial phôi GCN").Visible = False
            .Columns("Trạng thái gia hạn").Visible = False
            .Columns("Thông tin hồ sơ").Width = 250 : .Columns("Thông tin hồ sơ").OptionsColumn.FixedWidth = True
            '.Columns("Thông tin cán bộ xử lý").Width = 280 : .Columns("Thông tin cán bộ xử lý").OptionsColumn.FixedWidth = True
            '.Columns("Người xử lý").Width = 120 : .Columns("Người xử lý").OptionsColumn.FixedWidth = True
            .Columns("Số giấy chứng nhận").Width = 130 : .Columns("Số giấy chứng nhận").OptionsColumn.FixedWidth = True
            .Columns("PT").Width = 30 : .Columns("PT").OptionsColumn.FixedWidth = True
            .Columns("PT").AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
            .Columns("truongdoan").Visible = False
            .Columns("thanhvien").Visible = False
            .Columns("gcnthaythe").Visible = False
            .Columns("ngay_cap_gcn").Visible = False

            .Columns("dadoc").Visible = False
            .Columns("last_edit").Visible = False
            .Columns("Số SP").Width = 40 : .Columns("Số SP").OptionsColumn.FixedWidth = True
            .Columns("Số SP").AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center
            .Columns("Hồ sơ luân chuyển").Width = 250 : .Columns("Hồ sơ luân chuyển").OptionsColumn.FixedWidth = True
            .Columns("cap_gcn").Visible = False
            .Columns("cap_tbp").Visible = False
            .Columns("Thời gian cập nhật").Visible = False
        End With

        If ShowOldVersion = True Then
            Dim sql2 As String = $"SELECT * FROM tbltn WHERE {dkloc2} ORDER BY id desc"
            Debug.Print(sql2)
            Dim dt2 As DataTable = MyLoadDataTable(sql2)
            GridControl2.DataSource = dt2
            bindControl(lblid2, dt2, "id")
            bindControl(lblsohs2, dt2, "so_ho_so")
            bindControl(lblSoGcn2, dt2, "so_gcn")
            bindControl(lblngaycapgcn, dt2, "ngay_cap_gcn", True)
            bindControl(lblghichuhlgcn, dt2, "ghi_chu_ve_hieu_luc_gcn")
        End If

        Dim sqlMenu As String = $"SELECT trang_thai,COUNT(DISTINCT so_ho_so) AS so_ho_so FROM `tblcnhq` WHERE {dkloc1} GROUP by trang_thai"
        Dim dths As DataTable
        sqlMenu = $"SELECT trang_thai,COUNT(DISTINCT so_ho_so) AS so_ho_so FROM tblcnhq WHERE {dkloc1} GROUP by trang_thai
            UNION ALL SELECT 'Hồ sơ luân chuyển' AS trang_thai,COUNT(DISTINCT so_ho_so) AS so_ho_so FROM tblcnhq 
            WHERE so_ho_so IN(SELECT so_ho_so FROM tblluanchuyen) AND ({dkloc1})"
        If quyenpd = True OrElse quyengv = True Then
            'If abc = "" Then abc = $"'{ma_i}'"
        End If
        'Debug.Print(sqlMenu)
        dths = MyLoadDataTable(sqlMenu)
        With mnuXLHS
            .Elements.Clear()
            For hs As Integer = 0 To dths.Rows.Count - 1
                Dim element As New DevExpress.XtraBars.Navigation.AccordionControlElement()
                element.Text = $"{dths.Rows(hs).Item(0)} (<color=red>{dths.Rows(hs).Item(1)}</color>)"
                element.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item ' hoặc Group
                element.Tag = dths.Rows(hs).Item(0).ToString
                .Elements.Add(element)
            Next
        End With

        If Application.ProductVersion >= "3.3" Then
            CheckTemps()
        End If

        Cursor = Cursors.Arrow
    End Sub

    Private Function CreateButtonGrid(ByVal caption As String) As RepositoryItemButtonEdit
        Dim repoBtn As New RepositoryItemButtonEdit()
        repoBtn.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.HideTextEditor
        repoBtn.Buttons.Clear()
        repoBtn.Buttons.Add(New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Glyph))
        repoBtn.Buttons(0).Caption = caption
        repoBtn.Buttons(0).Kind = DevExpress.XtraEditors.Controls.ButtonPredefines.Glyph
        Return repoBtn
    End Function

    Private Sub ExportGcnCell(sender As Object, e As DevExpress.XtraEditors.Controls.ButtonPressedEventArgs)
        Dim view = GridView2
        Dim rowHandle = view.FocusedRowHandle

        If rowHandle >= 0 Then
            Dim id As String = view.GetRowCellValue(rowHandle, "id").ToString
            'Dim unused = ExportGcnAsync(id)
        End If
    End Sub

    Private Sub XoaGcnCell(sender As Object, e As DevExpress.XtraEditors.Controls.ButtonPressedEventArgs)
        Dim view = GridView2
        Dim rowHandle = view.FocusedRowHandle

        If rowHandle >= 0 Then
            Dim id As String = view.GetRowCellValue(rowHandle, "id").ToString
            If MsgBox($"Xác nhận xóa dòng có id là {id}", vbYesNo) = vbYes Then
                MyUpdateData($"DELETE FROM {BangCnhq} WHERE id={id}")
                tmLoad.Enabled = True
            End If

        End If
    End Sub

    Private Sub mnuImport_Click(sender As Object, e As EventArgs) Handles mnuImport.Click
        Cursor = Cursors.WaitCursor
        ImportExcelToTempTable()
        Dim sql As String = $"DELETE FROM tbltn WHERE so_gcn IN (SELECT `Số GCN` FROM Tam_{macb} WHERE `Người xử lý`='{hoten}'); INSERT INTO tbltn SELECT NULL,Tam_{macb}.* FROM Tam_{macb} WHERE `Người xử lý`='{hoten}'"
        MyUpdateData(sql)
        Debug.Print(sql)
        tmLoad.Enabled = True
        Cursor = Cursors.Arrow
    End Sub

    Private Sub mnuLogout_Click(sender As Object, e As EventArgs) Handles mnuLogout.Click
        Dim frm = New frmLogin
        frm.ShowDialog()
    End Sub

    Private Sub mnuChangePass_Click(sender As Object, e As EventArgs) Handles mnuChangePass.Click
        Dim frm = New frmChangePass
        frm.ShowDialog()
    End Sub

    Private Sub mnuNhatkyhethong_Click(sender As Object, e As EventArgs) Handles mnuNhatkyhethong.Click
        Dim frm = New frmlog
        frm.Show()
    End Sub

    Private Sub mnuChangeAdmin_Click(sender As Object, e As EventArgs) Handles mnuChangeAdmin.Click
        Dim frm = New frmChangeAdmin
        frm.ShowDialog()
    End Sub

    Private Sub mnuGuide_Click(sender As Object, e As EventArgs) Handles mnuGuide.Click
        OpenFile("Guide.docx")
    End Sub

    Private Sub AccordionControlElement5_Click(sender As Object, e As EventArgs) Handles mnuQcvn.Click
        Dim frm = New frmQcvn1
        frm.ShowDialog()
    End Sub

    Private Sub AccordionControlElement3_Click(sender As Object, e As EventArgs) Handles mnuThemTN.Click
        Select Case quyentn
            Case True
                Them = True
                Dim frm = New frmTiepNhan
                frm.ShowDialog()
                tmLoad.Enabled = NeedReload
            Case Else
                MsgBox("Tài khoản của bạn chưa được cấp quyền sử dụng tính năng này!", vbInformation)
                Exit Sub
        End Select
    End Sub
    Private Sub mnuversion_Click(sender As Object, e As EventArgs) Handles mnuversion.Click
        CheckVersion(True)
    End Sub

    Private Sub mnuTemp_Click(sender As Object, e As EventArgs) Handles mnuTemp.Click
        If SaveFileDialog.ShowDialog = DialogResult.OK Then
            Dim temp As String = SaveFileDialog.FileName
            Dim sql As String = $"SELECT * FROM version_tn"
            Dim dtupdate As DataTable = MyLoadDataTable(sql)
            DLTemp(dtupdate.Rows(0).Item("temp"), temp)
        End If
    End Sub

    Private Sub mnuTbp_Click(sender As Object, e As EventArgs) Handles mnuSettings.Click
        Dim frm = New frmCauHinh
        frm.ShowDialog()
    End Sub

    Private Sub GridControl2_Click(sender As Object, e As EventArgs) Handles GridControl2.Click
        BangCnhq = "tbltn"
    End Sub

    Private Sub GridView2_DoubleClick(sender As Object, e As EventArgs) Handles GridView2.DoubleClick
        Dim frm = New frmExportGcn("")
        frm.ShowDialog()
    End Sub

    Private Sub btTbp2_Click(sender As Object, e As EventArgs) Handles btTbp2.Click
        Dim frm = New frmTbp
        frm.ShowDialog()
    End Sub

    Private Sub lblsohs2_Click(sender As Object, e As EventArgs) Handles lblsohs2.Click

    End Sub

    Private Sub lblsohs2_TextChanged(sender As Object, e As EventArgs) Handles lblsohs2.TextChanged
        sohoso = lblsohs2.Text
        btTbp2.Text = $"Thông báo phí {sohoso}"
        btGcn.Text = $"Giấy chứng nhận {sohoso}"
    End Sub

    Private Sub lblSoGcn2_TextChanged(sender As Object, e As EventArgs) Handles lblSoGcn2.TextChanged
        sogcn = lblSoGcn2.Text
    End Sub

    Private Sub lblngaycapgcn_Click(sender As Object, e As EventArgs) Handles lblngaycapgcn.Click

    End Sub

    Private Sub lblngaycapgcn_TextChanged(sender As Object, e As EventArgs) Handles lblngaycapgcn.TextChanged
        stringngaycapgcn = lblngaycapgcn.Text
    End Sub

    Private Sub btGcn_Click(sender As Object, e As EventArgs) Handles btGcn.Click
        Dim frm = New frmExportGcn("")
        frm.ShowDialog()
    End Sub

    Private Sub GridView2_Click(sender As Object, e As EventArgs) Handles GridView2.Click

    End Sub

    Private Sub GridView2_RowClick(sender As Object, e As RowClickEventArgs) Handles GridView2.RowClick
        RowClicked = e.RowHandle
    End Sub

    Private Sub bt1ThemSp_Click(sender As Object, e As EventArgs) Handles bt1ThemSp.Click
        sohoso = lblsohs1.Text
        Them = False
        Dim frm = New frmTiepNhan
        frm.ShowDialog()
    End Sub

    Private Sub btDel_Click(sender As Object, e As EventArgs) Handles btDel.Click
        If MsgBox($"Xác nhận xóa hồ sơ {lblsohs1.Text}, việc này không thể lấy lại?", MsgBoxStyle.YesNo) = MsgBoxResult.Yes Then
            Dim sql As String = $"DELETE FROM tblcnhq WHERE so_ho_so='{lblsohs1.Text}'"
            MyUpdateData(sql)
            tmLoad.Enabled = True
        End If
    End Sub

    Private Sub bt3BaoGia_Click(sender As Object, e As EventArgs) Handles bt3BaoGia.Click
        GcnThayThe = lblGCNThayThe.Text
        sohoso = lblsohs1.Text
        'Dim frm = New frmBaoPhi
        'frm.StartPosition = FormStartPosition.CenterParent
        'frm.ShowDialog(Me)
        Dim frm = New frmBaogia
        frm.ShowDialog()
    End Sub

    Private Sub btPhieuTn_Click(sender As Object, e As EventArgs) Handles bt2PhieuTn.Click
        sohoso = lblsohs1.Text
        Dim frm = New frmTiepNhan_Phieu
        frm.ShowDialog()
        tmLoad.Enabled = NeedReload
    End Sub

    Private Sub btGiaoXuLy_Click(sender As Object, e As EventArgs) Handles bt5GiaoXuLy.Click
        nguoixuly = lblNxl.Text
        nguoithamdinh = lblNtd.Text
        If quyengv = False Then
            MsgBox("Bạn chưa được cấp quyền phân công xử lý!", vbInformation)
            Exit Sub
        End If
        If nguoixuly <> "" Or nguoithamdinh <> "" Then
            If MsgBox($"Hồ sơ ({sohoso}) này đã giao xử lý/người thẩm định rồi, bạn có chắc muốn thay đổi không?", vbYesNo) = MsgBoxResult.No Then
                Exit Sub
            End If
        End If
        Select Case lblTrangThai.Text
            Case "Đăng ký mới", "Hoàn thành"
                MsgBox($"Hồ sơ {lblTrangThai.Text}, không thể phân công!", vbInformation)
            Case Else

                Dim frm = New frmGiaoXuLy
                frm.ShowDialog()
        End Select

    End Sub

    Private Sub mnuSql2Excel_Click(sender As Object, e As EventArgs) Handles mnuSql2Excel.Click
        Dim frm = New frmExport
        frm.ShowDialog()
    End Sub

    Private Sub mnuTenSp_Click(sender As Object, e As EventArgs) Handles mnuTenSp.Click

        Dim frm = New frmTenSanPham
        frm.ShowDialog()
    End Sub

    Private Sub mnuExport2Pcn_Click(sender As Object, e As EventArgs) Handles mnuExport2Pcn.Click
        Dim frm = New frmExportToPcn
        frm.ShowDialog()
    End Sub

    Private Sub btUpdateHs_Click(sender As Object, e As EventArgs) Handles bt6UpdateHs.Click
        BangCnhq = "tblcnhq"
        sohoso = lblsohs1.Text
        nguoixuly = lblNxl.Text
        nguoithamdinh = lblNtd.Text
        trang_thai_hs = lblTrangThai.Text

        If nguoixuly = hoten Then
            Select Case lblTrangThai.Text
                Case "Chờ xử lý", "Không nhất trí", "Không phê duyệt", "Thẩm định chưa nhất trí"
                    MyUpdateData($"UPDATE tblcnhq SET trang_thai='Đang xử lý',dadoc = 1 WHERE so_ho_so='{sohoso}' AND trang_thai IN('Chờ xử lý','Không nhất trí','Không phê duyệt','Thẩm định chưa nhất trí')")
                    trang_thai_hs = "Đang xử lý"
                Case Else

            End Select
        End If
        If nguoithamdinh = hoten Then
            If lblTrangThai.Text = "Chờ thẩm định" Then
                MyUpdateData($"UPDATE tblcnhq SET trang_thai='Đang thẩm định',dadoc = 1 WHERE so_ho_so='{sohoso}' AND trang_thai='Chờ thẩm định'")
                trang_thai_hs = "Đang thẩm định"
            ElseIf lblTrangThai.Text = "Chờ xử lý" Then
                'Không thay đổi
            Else
                MyUpdateData($"UPDATE tblcnhq SET dadoc = 1 WHERE so_ho_so='{sohoso}' AND dadoc = 0 AND trang_thai<>'Chờ phê duyệt'")
            End If
        End If
        If quyengv = True Then
            If lblTrangThai.Text = "Chờ phê duyệt" Then
                MyUpdateData($"UPDATE tblcnhq SET dadoc = 1 WHERE so_ho_so='{sohoso}' AND trang_thai='Chờ phê duyệt'")
            End If
        End If
        If quyentdtt = True Then
            If lblTrangThai.Text = "Chờ thẩm định tập trung" Then
                MyUpdateData($"UPDATE tblcnhq SET trang_thai='Đang thẩm định tập trung',dadoc = 1 WHERE so_ho_so='{sohoso}' AND trang_thai='Chờ thẩm định tập trung'")
                trang_thai_hs = "Đang thẩm định tập trung"
            End If
        End If
        Dim frm = New frmTiepNhanEdit1
        frm.Show(Me)
        tmLoad.Enabled = NeedReload
    End Sub

    Private Sub btDoanDg_Click(sender As Object, e As EventArgs) Handles bt4DoanDg.Click
        sohoso = lblsohs1.Text
        phuongthuc = lblPt.Text
        BangCnhq = "tblcnhq"
        Dim frm = New frmDoanDg
        frm.ShowDialog()
    End Sub

    Private Sub mnuHangSx_Click(sender As Object, e As EventArgs) Handles mnuHangSx.Click
        UpdateHsx = False
        Dim frm = New frmHangSanXuat
        frm.ShowDialog()
    End Sub

    Private Sub mnuDvdk_Click(sender As Object, e As EventArgs) Handles mnuDvdk.Click
        Dim frm = New frmDvdk
        frm.ShowDialog()
    End Sub

    Private Sub GridControl1_Click(sender As Object, e As EventArgs) Handles GridControl1.Click
        BangCnhq = "tblcnhq"
    End Sub

    Private Sub GridControl1_DoubleClick(sender As Object, e As EventArgs) Handles GridControl1.DoubleClick
        btUpdateHs_Click(Nothing, Nothing)
    End Sub

    Private Sub GridView1_RowCellStyle(sender As Object, e As RowCellStyleEventArgs) Handles GridView1.RowCellStyle

        If e.RowHandle < 0 Then Exit Sub

        Dim view As GridView = CType(sender, GridView)
        Dim dadoc As Boolean = Convert.ToBoolean(view.GetRowCellValue(e.RowHandle, "dadoc"))
        Dim cap_gcn As Boolean = Convert.ToBoolean(view.GetRowCellValue(e.RowHandle, "cap_gcn"))
        Dim cap_tbp As Boolean = Convert.ToBoolean(view.GetRowCellValue(e.RowHandle, "cap_tbp"))

        Dim TTHS As Object = view.GetRowCellValue(e.RowHandle, "Trạng thái hồ sơ")

        If TTHS Is DBNull.Value OrElse TTHS Is Nothing Then

        Else
            If e.Column.FieldName = "Số giấy chứng nhận" Then
                Select Case cap_gcn
                    Case False
                        e.Appearance.BackColor = Color.Yellow
                End Select
            End If
            If e.Column.FieldName = "Số thông báo phí" Then
                Select Case cap_tbp
                    Case False
                        e.Appearance.BackColor = Color.Yellow
                End Select
            End If

            If e.Column.FieldName = "Hình thức Combo" Then
                Dim combo As String = view.GetRowCellValue(e.RowHandle, "Hình thức Combo").ToString
                Select Case combo.ToLower
                    Case "không combo"
                        'e.Appearance.BackColor = Color.GreenYellow
                    Case "combo 1 phần"
                        e.Appearance.BackColor = Color.Orange
                    Case "combo toàn phần"
                        e.Appearance.BackColor = Color.GreenYellow
                End Select
            End If
            If e.Column.FieldName = "Trạng thái hồ sơ" Then
                Dim hanxulyObj As Object = view.GetRowCellValue(e.RowHandle, "Ngày hết hạn")
                Dim ngaycapgcnObj As Object = view.GetRowCellValue(e.RowHandle, "ngay_cap_gcn")
                If dadoc = False Then
                    e.Appearance.Font = New Font(e.Appearance.Font, FontStyle.Bold)
                End If

                ' Có GCN → xanh
                If ngaycapgcnObj IsNot DBNull.Value AndAlso ngaycapgcnObj IsNot Nothing Then
                    e.Appearance.BackColor = Color.LightGreen
                    Exit Sub
                End If

                If hanxulyObj Is DBNull.Value OrElse hanxulyObj Is Nothing Then Exit Sub

                Dim hanxuly As DateTime = Convert.ToDateTime(hanxulyObj)
                Dim soNgay As Integer = (hanxuly.Date - DateTime.Today).Days

                ' Còn 1-2 ngày
                If soNgay >= 1 AndAlso soNgay <= 2 Then
                    e.Appearance.BackColor = Color.Yellow

                    ' Hôm nay hoặc quá hạn
                ElseIf soNgay <= 0 Then
                    e.Appearance.BackColor = Color.Red
                    e.Appearance.ForeColor = Color.White
                End If

                Select Case "A"'TTHS.ToString
                    Case "Chờ phân công"
                        e.Appearance.BackColor = Color.GreenYellow
                    Case "Đang xử lý"
                        e.Appearance.BackColor = Color.LightBlue
                    Case "Đang thẩm định"
                        e.Appearance.BackColor = Color.LightGreen
                    Case "Đã thẩm định", "Thẩm định nhất trí"
                        e.Appearance.BackColor = Color.LightGoldenrodYellow
                    Case "Thẩm định không nhất trí", "Thẩm định chưa nhất trí"
                        e.Appearance.BackColor = Color.OrangeRed
                    Case "Chờ ký duyệt"
                        e.Appearance.BackColor = Color.Azure
                    Case "Phê duyệt", "Đã phê duyệt, cấp GCN", "Đã phê duyệt, không cấp GCN"
                        e.Appearance.BackColor = Color.LightCyan
                    Case "Không phê duyệt"
                        e.Appearance.BackColor = Color.LightPink
                    Case "Chờ nộp phí"
                        e.Appearance.BackColor = Color.YellowGreen
                    Case "Hoàn thành"
                        e.Appearance.BackColor = Color.LightGreen
                    Case "Chờ luân chuyển", "Đang luân chuyển"
                        e.Appearance.BackColor = Color.Chocolate
                End Select
            End If
        End If
    End Sub

    Private Sub mnuImportForm_Click(sender As Object, e As EventArgs) Handles mnuImportForm.Click
        SaveFileDialog.FileName = "Mẫu nhập dữ liệu tiếp nhận CNHQ.xlsx"
        If SaveFileDialog.ShowDialog = DialogResult.OK Then
            Dim temp As String = SaveFileDialog.FileName
            Dim sql As String = $"SELECT tempimport FROM version_tn"
            Dim dtupdate As DataTable = MyLoadDataTable(sql)
            DLTemp(dtupdate.Rows(0).Item("tempimport"), temp)
        End If
    End Sub

    Private Sub btUploadFileMau_Click(sender As Object, e As EventArgs) Handles mnuUploadFileMau.Click
        mnuUploadFileMau.Enabled = False
        Dim Arr As String() = {bm01, khdg1, khdg5, khdg7, pdg1, pdg5, pdg7, qdct, pdghs, temps}
        For i As Integer = 0 To Arr.Length - 1
            If MyUpdateFile(Arr(i), Arr(i).Substring(14).Replace(".docx", "").Replace(".zip", "")) = True Then

            End If
        Next
        mnuUploadFileMau.Enabled = True
        MsgBox("Xong!", vbInformation)
    End Sub

    Private Sub mnuDLTemp_Click(sender As Object, e As EventArgs) Handles mnuDLTemp.Click
        CheckTemps()
        MsgBox("Cập nhật các mẫu thành công!", vbInformation)
    End Sub


    Private Sub RadioButton3_CheckedChanged(sender As Object, e As EventArgs) Handles OptAll.CheckedChanged
        If hoten <> "" Then
            tmLoad.Enabled = True
        End If
    End Sub

    Private Sub RadioButton4_CheckedChanged(sender As Object, e As EventArgs) Handles RadioButton4.CheckedChanged
        If hoten <> "" Then
            If quyengv = False AndAlso quyentn = False Then
                'dkloc1 = $"(nguoi_xu_ly='{hoten}' OR nguoi_tham_dinh='{hoten}') AND ngay_cap_gcn IS NULL AND trang_thai<>'Không cấp GCN'"
            Else
                'dkloc1 = $"ngay_cap_gcn IS NULL AND trang_thai<>'Không cấp GCN'"
            End If
            tmLoad.Enabled = True
        End If
    End Sub

    Private Sub lblTrangThai_Click(sender As Object, e As EventArgs) Handles lblTrangThai.Click

    End Sub

    Private Sub lblTrangThai_TextChanged(sender As Object, e As EventArgs) Handles lblTrangThai.TextChanged
        btLuanChuyen.Enabled = False
        btTiepNhan.Enabled = False
        btDel.Enabled = False
        bt1ThemSp.Enabled = False
        bt4DoanDg.Enabled = False
        bt5GiaoXuLy.Enabled = False
        BtDaTraGcn.Enabled = False

        Select Case lblTrangThai.Text
            Case "Đăng ký mới"
                btDel.Enabled = True
                bt1ThemSp.Enabled = True
                btTiepNhan.Enabled = True
            Case "Chờ phân công"
                btLuanChuyen.Enabled = True
                bt5GiaoXuLy.Enabled = True
                bt4DoanDg.Enabled = True
            Case "Đang xử lý", "Chờ xử lý"
                bt5GiaoXuLy.Enabled = True
                bt4DoanDg.Enabled = True
            Case "Đang thẩm định", "Chờ thẩm định", "Thẩm định nhất trí", "Thẩm định chưa nhất trí"
                bt5GiaoXuLy.Enabled = True
            Case "Đã nộp phí"
                BtDaTraGcn.Enabled = quyentn
            Case "Chờ luân chuyển", "Đang luân chuyển"
                btLuanChuyen.Enabled = True
            Case Else

        End Select
        If hoten = "Vũ Trọng Thinh" Then
            If lblNxl.Text = "Người xử lý" Then
                btDel.Enabled = True
            End If
        End If
    End Sub

    Private Sub btReload_ItemClick(sender As Object, e As DevExpress.XtraBars.ItemClickEventArgs) Handles btReload.ItemClick
        tmLoad.Enabled = True
    End Sub

    Private Sub mnuSerialGcn_Click(sender As Object, e As EventArgs) Handles mnuSerialGcn.Click
        sohoso = lblsohs1.Text
        Dim frm = New frmSerialGcn
        frm.ShowDialog()
    End Sub

    Private Sub btHoanThanh_Click(sender As Object, e As EventArgs) Handles btDaNopPhi.Click
        NeedReload = False
        sohoso = lblsohs1.Text
        nguoixuly = lblNxl.Text
        nguoithamdinh = lblNtd.Text
        Dim frm = New frmHoaDon
        frm.ShowDialog()
        tmLoad.Enabled = NeedReload
    End Sub

    Private Sub AccordionControlElement3_Click_1(sender As Object, e As EventArgs) Handles mnuIso.Click
        Dim frm = New frmChungChi
        frm.ShowDialog()
    End Sub

    Private Sub lblPt_Click(sender As Object, e As EventArgs) Handles lblPt.Click

    End Sub

    Private Sub lblPt_TextChanged(sender As Object, e As EventArgs) Handles lblPt.TextChanged
        phuongthuc = lblPt.Text
        If phuongthuc = "7" Then
            BtLayMauPt7.Enabled = True
            BtPhuLuc2.Enabled = True
        Else
            BtLayMauPt7.Enabled = False
            BtPhuLuc2.Enabled = False
        End If
    End Sub

    Private Sub lblsohs1_Click(sender As Object, e As EventArgs) Handles lblsohs1.Click

    End Sub

    Private Sub lblsohs1_TextChanged(sender As Object, e As EventArgs) Handles lblsohs1.TextChanged
        sohoso = lblsohs1.Text
    End Sub

    Private Sub mnuUploadFileUpdate_Click(sender As Object, e As EventArgs) Handles mnuUploadFileUpdate.Click
        mnuUploadFileUpdate.Enabled = False
        Dim FileNguon As String = $"{Application.StartupPath}\ChungNhanTools.exe"
        If MyUploadUpdateFile(FileNguon, "link") = True Then
            MsgBox("Upload file cập nhật thành công!", vbInformation)
        Else
            MsgBox("Upload file cập nhật không thành công!", vbExclamation)
        End If
        mnuUploadFileUpdate.Enabled = True
    End Sub

    Private Sub mnuReport_Click(sender As Object, e As EventArgs) Handles mnuReport.Click
        Dim frm = New frmReport
        frm.ShowDialog()
    End Sub

    Private Sub btTiepNhan_Click(sender As Object, e As EventArgs) Handles btTiepNhan.Click
        MyUpdateData($"UPDATE tblcnhq SET trang_thai='Chờ phân công',ngay_tiep_nhan_2 = DATE(NOW()) WHERE so_ho_so='{lblsohs1.Text}' AND trang_thai='Đăng ký mới'")
        tmLoad.Enabled = True
    End Sub

    Private Sub mnuSearchHs_Click(sender As Object, e As EventArgs) Handles mnuSearchHs.Click
        Dim frm = New frmTraCuuHs
        frm.Show()
    End Sub

    Private Sub mnuLeTet_Click(sender As Object, e As EventArgs) Handles mnuLeTet.Click
        Dim frm = New frmLeTet
        frm.ShowDialog()
    End Sub

    Private Sub btLuanChuyen_Click(sender As Object, e As EventArgs) Handles btLuanChuyen.Click
        NeedReload = False
        If lblTrangThai.Text = "Chờ luân chuyển" OrElse quyenlc = True Then
            Dim frm = New frmLuanChuyenHs
            frm.ShowDialog()
        Else
            Dim frm = New frmLuanChuyen
            frm.ShowDialog()
        End If
        tmLoad.Enabled = NeedReload
    End Sub

    Private Sub mnuExcelToSql_Click(sender As Object, e As EventArgs) Handles mnuExcelToSql.Click
        ImportExcelToTempTable2()
    End Sub

    Private Sub mnuGhepTachPdf_Click(sender As Object, e As EventArgs) Handles mnuGhepTachPdf.Click
        Dim frm = New frmGhepCutPdf
        frm.ShowDialog()
    End Sub

    Private Sub mnuXLHS_Click(sender As Object, e As EventArgs) Handles mnuXLHS.Click

    End Sub

    ' Handle click
    Private Sub AccordionControl1_ElementClick(sender As Object, e As DevExpress.XtraBars.Navigation.ElementClickEventArgs) Handles AccordionControl1.ElementClick
        If e.Element.Style <> DevExpress.XtraBars.Navigation.ElementStyle.Item Then Exit Sub

        Dim status = e.Element.Tag?.ToString()
        If String.IsNullOrEmpty(status) Then

            GridView1.ActiveFilter.Clear()

        ElseIf status.StartsWith("Hồ sơ luân chuyển") Then

            GridView1.ActiveFilterString = "[Hồ sơ luân chuyển] Is Not Null"

        Else

            GridView1.ActiveFilterString = $"[Trạng thái hồ sơ] = '{status}'"

        End If
    End Sub

    Private Sub AccordionControl1_CustomDrawElement(sender As Object, e As DevExpress.XtraBars.Navigation.CustomDrawElementEventArgs) Handles AccordionControl1.CustomDrawElement

        If e.Element.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item Then
            e.Appearance.BackColor = Color.White
            e.Appearance.ForeColor = Color.Black
            e.Appearance.Options.UseBackColor = True
        End If

    End Sub

    Private Sub GridView1_RowCellClick(sender As Object, e As RowCellClickEventArgs) Handles GridView1.RowCellClick
        sohoso = lblsohs1.Text
        Select Case e.Column.FieldName
            Case "Số giấy chứng nhận"
                Dim frm = New frmPdfViewer
                frm.ShowDialog()
        End Select
    End Sub

    Private Sub BtSetCombo_Click(sender As Object, e As EventArgs) Handles BtSetCombo.Click
        sohoso = lblsohs1.Text
        phuongthuc = lblPt.Text
        BangCnhq = "tblcnhq"
        Dim frm = New frmCombo
        frm.ShowDialog()
    End Sub


    Private Sub BtLayMauPt7_Click(sender As Object, e As EventArgs) Handles BtLayMauPt7.Click
        sohoso = lblsohs1.Text
        phuongthuc = lblPt.Text
        Select Case phuongthuc
            Case "7"
                Dim frm = New frmLaymau
                frm.ShowDialog()
            Case Else

        End Select

    End Sub

    Private LastHour As Integer = -1

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        CheckVersion(False, True)
        If LastHour = Now.Hour Then Exit Sub
        LastHour = Now.Hour

        Select Case Now.Hour
            Case < 5
                LblHello.Text = "Đừng thức khuya quá nhé!"
            Case < 8
                LblHello.Text = "Chúc bạn ngày mới tốt lành!"
            Case < 12
                LblHello.Text = "Chúc bạn buổi sáng tích cực!"
            Case < 17
                LblHello.Text = "Chúc bạn buổi chiều vui vẻ!"
            Case Else
                LblHello.Text = "Đừng làm việc muộn quá nhé!"
        End Select
    End Sub

    Private Sub BtReportHsChuaCapGcn_Click(sender As Object, e As EventArgs) Handles BtReportHsChuaCapGcn.Click
        Dim frm = New FrmReportHsChuaCapGcn
        frm.ShowDialog()
    End Sub

    Private Sub BtPhuLuc2_Click(sender As Object, e As EventArgs) Handles BtPhuLuc2.Click
        BtPhuLuc2.Enabled = False
        sohoso = lblsohs1.Text
        phuongthuc = lblPt.Text
        BangCnhq = "tblcnhq"
        PhuLuc2()
        BtPhuLuc2.Enabled = True
    End Sub

    Private Sub btDNGiaHanXL_Click(sender As Object, e As EventArgs) Handles btDNGiaHanXL.Click
        NeedReload = False
        Dim frm = New frmGiaHanXL
        frm.ShowDialog()
        tmLoad.Enabled = NeedReload
    End Sub

    Private Sub mnuPhanQuyen_Click(sender As Object, e As EventArgs) Handles mnuPhanQuyen.Click
        Dim frm = New frmPhanQuyenGv
        frm.ShowDialog()
    End Sub

    Private Sub btGiaHanXL_Click(sender As Object, e As EventArgs) Handles btGiaHanXL.Click
        NeedReload = False
        Dim frm = New frmGiaHanXL
        frm.ShowDialog()
        tmLoad.Enabled = NeedReload
    End Sub

    Private Sub LblDaGiaHan_Click(sender As Object, e As EventArgs) Handles LblDaGiaHan.Click

    End Sub

    Private Sub LblDaGiaHan_TextChanged(sender As Object, e As EventArgs) Handles LblDaGiaHan.TextChanged
        If LblDaGiaHan.Text = "" Then
            btGiaHanXL.Enabled = False
        Else
            btGiaHanXL.Enabled = True
        End If
    End Sub

    Private Sub lblNxl_Click(sender As Object, e As EventArgs) Handles lblNxl.Click

    End Sub

    Private Sub lblNxl_TextChanged(sender As Object, e As EventArgs) Handles lblNxl.TextChanged
        If hoten = "Vũ Trọng Thinh" Then
            btDel.Enabled = False
            If lblNxl.Text = "Người xử lý" Then
                btDel.Enabled = True
            End If
        End If
    End Sub

    Private Sub BtDXPD_Click(sender As Object, e As EventArgs) Handles BtDXPD.Click
        Dim frm = New frmDXPD
        frm.ShowDialog()
    End Sub

    Private Function LayUpdatedMoiNhat() As DateTime
        Dim sql As String = "SELECT MAX(updated) FROM tblcnhq"
        Return Convert.ToDateTime(MyGetOneValue(sql))
        Return DateTime.MinValue
    End Function

    Private Sub BtDaTraGcn_Click(sender As Object, e As EventArgs) Handles BtDaTraGcn.Click
        If MyCheckDataExists($"SELECT id FROM tblcnhq WHERE so_ho_so='{lblsohs1.Text}' AND trang_thai='Đã nộp phí' AND so_serial_phoi_gcn IS NULL") = False Then
            tmLoad.Enabled = MyUpdateData($"UPDATE tblcnhq SET trang_thai='Đã trả GCN',dadoc = 1 WHERE so_ho_so='{lblsohs1.Text}' AND trang_thai='{lblTrangThai.Text}'")
        Else
            MsgBox($"Kiểm tra lại, hồ sơ ({lblsohs1.Text}) này có GCN chưa được gán serial phôi", vbInformation)
        End If
    End Sub
End Class
