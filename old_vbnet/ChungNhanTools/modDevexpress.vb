
Imports DevExpress.XtraEditors
Imports DevExpress.XtraEditors.Repository

Module modDevexpress
    Public Function TaoVaLuuQR(noiDung As String, duongDanLogo As String, Optional kichThuoc As Integer = 400, Optional tiLeLogo As Double = 0.2) As String

        Dim savePath As String = "D:\QRCode\qr.png"
        Dim folderPath As String = "D:\QRCode"

        ' Tạo thư mục nếu chưa có
        If Not IO.Directory.Exists(folderPath) Then
            IO.Directory.CreateDirectory(folderPath)
        End If

        ' Tạo QR Generator
        Dim qrGen As New DevExpress.XtraPrinting.BarCode.QRCodeGenerator()
        qrGen.ErrorCorrectionLevel = DevExpress.XtraPrinting.BarCode.QRCodeErrorCorrectionLevel.H

        Dim qr As New DevExpress.XtraEditors.BarCodeControl()
        qr.Symbology = qrGen
        qr.Text = noiDung
        qr.Width = kichThuoc
        qr.Height = kichThuoc
        qr.ShowText = False


        ' Tạo Bitmap
        Dim bmp As New Bitmap(kichThuoc, kichThuoc)
        qr.DrawToBitmap(bmp, New Rectangle(0, 0, kichThuoc, kichThuoc))
        Dim qrImage As Image = bmp

        ' Nếu có logo thì chèn vào giữa
        If Not String.IsNullOrEmpty(duongDanLogo) AndAlso IO.File.Exists(duongDanLogo) Then

            Dim logo As Image = Image.FromFile(duongDanLogo)

            Using g As Graphics = Graphics.FromImage(qrImage)

                Dim logoSize As Integer = CInt(qrImage.Width * tiLeLogo)
                Dim x As Integer = (qrImage.Width - logoSize) \ 2
                Dim y As Integer = (qrImage.Height - logoSize) \ 2

                g.FillRectangle(Brushes.White, x - 8, y - 8, logoSize + 16, logoSize + 16)
                g.DrawImage(logo, x, y, logoSize, logoSize)

            End Using

            logo.Dispose()

        End If

        ' Lưu file PNG
        qrImage.Save(savePath, System.Drawing.Imaging.ImageFormat.Png)

        qrImage.Dispose()
        qr.Dispose()

        Return savePath

    End Function

    Public Sub FormatBarItem(ByVal barId As DevExpress.XtraBars.BarStaticItem)
        With barId
            .ItemAppearance.Normal.Font = New Font("Tahoma", 10, FontStyle.Bold)
            .ItemAppearance.Normal.ForeColor = Color.Blue
            .ItemAppearance.Normal.Options.UseFont = True
            .ItemAppearance.Normal.Options.UseForeColor = True
        End With
    End Sub

    Public Function AddRepoCombo(ByVal GiaTri As String(), Optional ByVal TextEditStyle As Controls.TextEditStyles = Controls.TextEditStyles.DisableTextEditor) As RepositoryItemComboBox
        Dim repoCombo As New RepositoryItemComboBox()
        For Each row As String In GiaTri
            repoCombo.Items.Add(row.ToString())
        Next

        repoCombo.TextEditStyle = TextEditStyle ' DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        repoCombo.DropDownRows = 20
        Return repoCombo
    End Function

    Public Function AddRepoCombo(ByVal SqlSelectOneCol As String, ByVal ColName As String, Optional ByVal TextEditStyle As Controls.TextEditStyles = Controls.TextEditStyles.DisableTextEditor) As RepositoryItemComboBox
        Dim dt As DataTable = MyLoadDataTable(SqlSelectOneCol)
        Dim repoCombo As New RepositoryItemComboBox()
        For Each row As DataRow In dt.Rows
            repoCombo.Items.Add(row(ColName).ToString())
        Next

        repoCombo.TextEditStyle = TextEditStyle ' DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        repoCombo.DropDownRows = 20
        Return repoCombo
    End Function

    Public Function AddRepoComboChecked(ByVal SqlSelectOneCol As String, ByVal ColName As String, Optional ByVal SeparatorChar As Char = ","c, Optional ByVal checked As CheckState = CheckState.Unchecked) As RepositoryItemCheckedComboBoxEdit
        Dim dt As DataTable = MyLoadDataTable(SqlSelectOneCol)
        Dim repoCombo As New RepositoryItemCheckedComboBoxEdit()
        For Each row As DataRow In dt.Rows
            repoCombo.Items.Add(row(ColName).ToString())
            repoCombo.Items(repoCombo.Items.Count - 1).CheckState = checked
        Next
        repoCombo.SeparatorChar = SeparatorChar
        repoCombo.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        repoCombo.DropDownRows = 20
        Return repoCombo
    End Function

    Public Function AddRepoSearchLookUpEdit(ByVal SqlSelect As String, ByVal ColName As String) As RepositoryItemSearchLookUpEdit
        Dim dt As DataTable = MyLoadDataTable(SqlSelect)
        Dim repoSearchLookUpEdit As New RepositoryItemSearchLookUpEdit()
        With repoSearchLookUpEdit
            .DataSource = dt
            .ValueMember = ColName
            .DisplayMember = ColName
            .TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard
            .View.OptionsView.ShowColumnHeaders = True
            .PopupFilterMode = PopupFilterMode.Contains
            .ImmediatePopup = True
            .NullText = ""
        End With
        Return repoSearchLookUpEdit
    End Function

    Public Sub AddRepoMemo(ByVal GridCon As DevExpress.XtraGrid.GridControl, ByVal Grid As DevExpress.XtraGrid.Views.Grid.GridView, ByVal Col As Integer)
        Dim repoMemo As New RepositoryItemMemoEdit With {
            .WordWrap = True,
            .AcceptsReturn = True,
            .ScrollBars = ScrollBars.Vertical,
            .AllowHtmlDraw = DevExpress.Utils.DefaultBoolean.True
        }
        GridCon.RepositoryItems.Add(repoMemo)
        With Grid
            .Columns(Col).ColumnEdit = repoMemo
            .Columns(Col).AppearanceCell.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center
            .OptionsView.RowAutoHeight = True
        End With
    End Sub

    Public Sub AddRepoMemo(ByVal GridCon As DevExpress.XtraGrid.GridControl, ByVal Grid As DevExpress.XtraGrid.Views.Grid.GridView, ByVal Col As String)
        Dim repoMemo As New RepositoryItemMemoEdit With {
                    .WordWrap = True, .AcceptsReturn = True, .ScrollBars = ScrollBars.Vertical, .AllowHtmlDraw = DevExpress.Utils.DefaultBoolean.True
                }
        GridCon.RepositoryItems.Add(repoMemo)
        With Grid
            .Columns(Col).ColumnEdit = repoMemo
            .Columns(Col).AppearanceCell.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center
            .OptionsView.RowAutoHeight = True
        End With
    End Sub

    Public Sub AddRepoDate(ByVal GridCon As DevExpress.XtraGrid.GridControl, ByVal Grid As DevExpress.XtraGrid.Views.Grid.GridView, ByVal Col As Integer)
        Dim repoDate As New DevExpress.XtraEditors.Repository.RepositoryItemDateEdit()

        With repoDate
            .AllowNullInput = DevExpress.Utils.DefaultBoolean.True
            .NullText = ""
            .Mask.UseMaskAsDisplayFormat = True
        End With

        GridCon.RepositoryItems.Add(repoDate)
        Grid.Columns(Col).ColumnEdit = repoDate

    End Sub

    Public Sub FormatGrid(GridView As DevExpress.XtraGrid.Views.Grid.GridView, Optional ByVal Editable As Boolean = False, Optional ByVal OptionsFind As Boolean = True)
        With GridView
            .OptionsBehavior.Editable = Editable
            .OptionsSelection.EnableAppearanceFocusedCell = True
            .Appearance.FocusedRow.BackColor = Color.LightCyan
            .FocusRectStyle = DevExpress.XtraGrid.Views.Grid.DrawFocusRectStyle.CellFocus
            .OptionsFind.AlwaysVisible = OptionsFind
            .OptionsFind.FindMode = FindMode.Always
            .OptionsFind.FindNullPrompt = "Nhập từ khóa để tìm kiếm"
            .Appearance.HeaderPanel.Options.UseFont = True
            .Appearance.HeaderPanel.Font = New Font(.Appearance.HeaderPanel.Font, FontStyle.Bold)
            .Appearance.HeaderPanel.Options.UseForeColor = True
            .Appearance.HeaderPanel.ForeColor = Color.Black
            '.OptionsView.EnableAppearanceEvenRow = True
            '.OptionsView.EnableAppearanceOddRow = False
            .RowHeight = 25
        End With
    End Sub

    Public Sub FormatSearchLookUpEdit(ByVal GridLookUpEdit As SearchLookUpEdit, ByVal DataTable As DataTable, ByVal ValueMember As String, ByVal DisplayMember As String)
        With GridLookUpEdit
            .Properties.DataSource = DataTable
            .Properties.ValueMember = ValueMember
            .Properties.DisplayMember = DisplayMember
            .Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard
            .Properties.View.OptionsView.ShowColumnHeaders = True
            .Properties.PopupFilterMode = PopupFilterMode.Contains
            .Properties.ImmediatePopup = True
            .Properties.NullText = ""
        End With
    End Sub
End Module
