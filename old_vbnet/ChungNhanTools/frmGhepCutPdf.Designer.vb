<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmGhepCutPdf
    Inherits DevExpress.XtraEditors.XtraForm

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.txtFolder = New System.Windows.Forms.TextBox()
        Me.lstLog = New System.Windows.Forms.ListBox()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.btnChonFile = New ChungNhanTools.MaterialButton()
        Me.btnTach = New ChungNhanTools.MaterialButton()
        Me.btnGhep = New ChungNhanTools.MaterialButton()
        Me.btnSelectFolder = New ChungNhanTools.MaterialButton()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.SuspendLayout()
        '
        'txtFolder
        '
        Me.txtFolder.Location = New System.Drawing.Point(12, 163)
        Me.txtFolder.Name = "txtFolder"
        Me.txtFolder.ReadOnly = True
        Me.txtFolder.Size = New System.Drawing.Size(810, 21)
        Me.txtFolder.TabIndex = 2
        '
        'lstLog
        '
        Me.lstLog.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lstLog.FormattingEnabled = True
        Me.lstLog.Location = New System.Drawing.Point(12, 190)
        Me.lstLog.Name = "lstLog"
        Me.lstLog.Size = New System.Drawing.Size(810, 381)
        Me.lstLog.TabIndex = 3
        '
        'LabelControl1
        '
        Me.LabelControl1.Appearance.Font = New System.Drawing.Font("Times New Roman", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelControl1.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.LabelControl1.Appearance.Options.UseFont = True
        Me.LabelControl1.Appearance.Options.UseForeColor = True
        Me.LabelControl1.Location = New System.Drawing.Point(12, 12)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(724, 22)
        Me.LabelControl1.TabIndex = 6
        Me.LabelControl1.Text = "1. Ghép tất cả các file Pdf thành 1, thêm trang đầu liệt kê tên các file và thư m" &
    "ục chứa nó"
        '
        'LabelControl2
        '
        Me.LabelControl2.Appearance.Font = New System.Drawing.Font("Times New Roman", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelControl2.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.LabelControl2.Appearance.Options.UseFont = True
        Me.LabelControl2.Appearance.Options.UseForeColor = True
        Me.LabelControl2.Location = New System.Drawing.Point(12, 40)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(574, 22)
        Me.LabelControl2.TabIndex = 7
        Me.LabelControl2.Text = "2. Tách file đã ghép trước đó thành các file ban đầu (mất ký số nếu có)"
        '
        'btnChonFile
        '
        Me.btnChonFile.BorderColor = System.Drawing.Color.Transparent
        Me.btnChonFile.BorderRadius = 15
        Me.btnChonFile.ButtonColor = System.Drawing.Color.Silver
        Me.btnChonFile.ClickColor = System.Drawing.Color.FromArgb(CType(CType(25, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(210, Byte), Integer))
        Me.btnChonFile.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnChonFile.Font = New System.Drawing.Font("Segoe UI", 10.0!, System.Drawing.FontStyle.Bold)
        Me.btnChonFile.HoverColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(136, Byte), Integer), CType(CType(229, Byte), Integer))
        Me.btnChonFile.Icon = Nothing
        Me.btnChonFile.IconSize = New System.Drawing.Size(25, 25)
        Me.btnChonFile.Location = New System.Drawing.Point(496, 117)
        Me.btnChonFile.Name = "btnChonFile"
        Me.btnChonFile.Size = New System.Drawing.Size(160, 40)
        Me.btnChonFile.TabIndex = 5
        Me.btnChonFile.Text = "Chọn tệp cần tách"
        Me.btnChonFile.TextColor = System.Drawing.Color.Black
        '
        'btnTach
        '
        Me.btnTach.BorderColor = System.Drawing.Color.Transparent
        Me.btnTach.BorderRadius = 15
        Me.btnTach.ButtonColor = System.Drawing.Color.Silver
        Me.btnTach.ClickColor = System.Drawing.Color.FromArgb(CType(CType(25, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(210, Byte), Integer))
        Me.btnTach.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnTach.Font = New System.Drawing.Font("Segoe UI", 10.0!, System.Drawing.FontStyle.Bold)
        Me.btnTach.HoverColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(136, Byte), Integer), CType(CType(229, Byte), Integer))
        Me.btnTach.Icon = Nothing
        Me.btnTach.IconSize = New System.Drawing.Size(25, 25)
        Me.btnTach.Location = New System.Drawing.Point(662, 117)
        Me.btnTach.Name = "btnTach"
        Me.btnTach.Size = New System.Drawing.Size(160, 40)
        Me.btnTach.TabIndex = 4
        Me.btnTach.Text = "Tách hồ sơ"
        Me.btnTach.TextColor = System.Drawing.Color.Black
        '
        'btnGhep
        '
        Me.btnGhep.BorderColor = System.Drawing.Color.Transparent
        Me.btnGhep.BorderRadius = 15
        Me.btnGhep.ButtonColor = System.Drawing.Color.Silver
        Me.btnGhep.ClickColor = System.Drawing.Color.FromArgb(CType(CType(25, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(210, Byte), Integer))
        Me.btnGhep.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnGhep.Font = New System.Drawing.Font("Segoe UI", 10.0!, System.Drawing.FontStyle.Bold)
        Me.btnGhep.HoverColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(136, Byte), Integer), CType(CType(229, Byte), Integer))
        Me.btnGhep.Icon = Nothing
        Me.btnGhep.IconSize = New System.Drawing.Size(25, 25)
        Me.btnGhep.Location = New System.Drawing.Point(178, 117)
        Me.btnGhep.Name = "btnGhep"
        Me.btnGhep.Size = New System.Drawing.Size(160, 40)
        Me.btnGhep.TabIndex = 1
        Me.btnGhep.Text = "Ghép hồ sơ"
        Me.btnGhep.TextColor = System.Drawing.Color.Black
        '
        'btnSelectFolder
        '
        Me.btnSelectFolder.BorderColor = System.Drawing.Color.Transparent
        Me.btnSelectFolder.BorderRadius = 15
        Me.btnSelectFolder.ButtonColor = System.Drawing.Color.Silver
        Me.btnSelectFolder.ClickColor = System.Drawing.Color.FromArgb(CType(CType(25, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(210, Byte), Integer))
        Me.btnSelectFolder.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnSelectFolder.Font = New System.Drawing.Font("Segoe UI", 10.0!, System.Drawing.FontStyle.Bold)
        Me.btnSelectFolder.HoverColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(136, Byte), Integer), CType(CType(229, Byte), Integer))
        Me.btnSelectFolder.Icon = Nothing
        Me.btnSelectFolder.IconSize = New System.Drawing.Size(25, 25)
        Me.btnSelectFolder.Location = New System.Drawing.Point(12, 117)
        Me.btnSelectFolder.Name = "btnSelectFolder"
        Me.btnSelectFolder.Size = New System.Drawing.Size(160, 40)
        Me.btnSelectFolder.TabIndex = 0
        Me.btnSelectFolder.Text = "Chọn thư mục hồ sơ"
        Me.btnSelectFolder.TextColor = System.Drawing.Color.Black
        '
        'LabelControl3
        '
        Me.LabelControl3.Appearance.Font = New System.Drawing.Font("Times New Roman", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelControl3.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.LabelControl3.Appearance.Options.UseFont = True
        Me.LabelControl3.Appearance.Options.UseForeColor = True
        Me.LabelControl3.Location = New System.Drawing.Point(12, 68)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(330, 22)
        Me.LabelControl3.TabIndex = 8
        Me.LabelControl3.Text = "3. Ghép và tách Pdf theo cả thư mục con"
        '
        'frmGhepCutPdf
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(834, 597)
        Me.Controls.Add(Me.LabelControl3)
        Me.Controls.Add(Me.LabelControl2)
        Me.Controls.Add(Me.LabelControl1)
        Me.Controls.Add(Me.btnChonFile)
        Me.Controls.Add(Me.btnTach)
        Me.Controls.Add(Me.lstLog)
        Me.Controls.Add(Me.txtFolder)
        Me.Controls.Add(Me.btnGhep)
        Me.Controls.Add(Me.btnSelectFolder)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmGhepCutPdf"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Ghép hoặc Tách hồ sơ"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents btnSelectFolder As MaterialButton
    Friend WithEvents btnGhep As MaterialButton
    Friend WithEvents txtFolder As TextBox
    Friend WithEvents lstLog As ListBox
    Friend WithEvents btnTach As MaterialButton
    Friend WithEvents btnChonFile As MaterialButton
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
End Class
