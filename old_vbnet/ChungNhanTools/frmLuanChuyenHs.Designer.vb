<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmLuanChuyenHs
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
        Me.cbDv = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.GroupControl1 = New DevExpress.XtraEditors.GroupControl()
        Me.txtYKien = New System.Windows.Forms.RichTextBox()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.txtSoHs = New DevExpress.XtraEditors.TextEdit()
        Me.LabelControl4 = New DevExpress.XtraEditors.LabelControl()
        Me.txtLyDo = New System.Windows.Forms.RichTextBox()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.btChuyen = New ChungNhanTools.MaterialButton()
        Me.btReject = New ChungNhanTools.MaterialButton()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        CType(Me.cbDv.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GroupControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl1.SuspendLayout()
        CType(Me.txtSoHs.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'cbDv
        '
        Me.cbDv.Location = New System.Drawing.Point(137, 106)
        Me.cbDv.Name = "cbDv"
        Me.cbDv.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbDv.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbDv.Size = New System.Drawing.Size(434, 20)
        Me.cbDv.TabIndex = 2
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(18, 109)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(90, 13)
        Me.LabelControl2.TabIndex = 3
        Me.LabelControl2.Text = "Chuyển đến đơn vị"
        '
        'GroupControl1
        '
        Me.GroupControl1.Controls.Add(Me.txtYKien)
        Me.GroupControl1.Controls.Add(Me.LabelControl1)
        Me.GroupControl1.Controls.Add(Me.txtSoHs)
        Me.GroupControl1.Controls.Add(Me.LabelControl4)
        Me.GroupControl1.Controls.Add(Me.txtLyDo)
        Me.GroupControl1.Controls.Add(Me.LabelControl3)
        Me.GroupControl1.Controls.Add(Me.LabelControl2)
        Me.GroupControl1.Controls.Add(Me.cbDv)
        Me.GroupControl1.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.GroupControl1.Location = New System.Drawing.Point(12, 12)
        Me.GroupControl1.Name = "GroupControl1"
        Me.GroupControl1.ShowCaption = False
        Me.GroupControl1.Size = New System.Drawing.Size(588, 206)
        Me.GroupControl1.TabIndex = 4
        Me.GroupControl1.Text = "GroupControl1"
        '
        'txtYKien
        '
        Me.txtYKien.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        Me.txtYKien.Location = New System.Drawing.Point(137, 132)
        Me.txtYKien.Name = "txtYKien"
        Me.txtYKien.Size = New System.Drawing.Size(434, 58)
        Me.txtYKien.TabIndex = 8
        Me.txtYKien.Text = ""
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(18, 151)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(65, 13)
        Me.LabelControl1.TabIndex = 9
        Me.LabelControl1.Text = "Ý kiến chỉ đạo"
        '
        'txtSoHs
        '
        Me.txtSoHs.Enabled = False
        Me.txtSoHs.Location = New System.Drawing.Point(137, 14)
        Me.txtSoHs.Name = "txtSoHs"
        Me.txtSoHs.Size = New System.Drawing.Size(434, 20)
        Me.txtSoHs.TabIndex = 7
        '
        'LabelControl4
        '
        Me.LabelControl4.Location = New System.Drawing.Point(18, 17)
        Me.LabelControl4.Name = "LabelControl4"
        Me.LabelControl4.Size = New System.Drawing.Size(99, 13)
        Me.LabelControl4.TabIndex = 6
        Me.LabelControl4.Text = "Số hồ sơ cần chuyển"
        '
        'txtLyDo
        '
        Me.txtLyDo.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        Me.txtLyDo.Enabled = False
        Me.txtLyDo.Location = New System.Drawing.Point(137, 40)
        Me.txtLyDo.Name = "txtLyDo"
        Me.txtLyDo.Size = New System.Drawing.Size(434, 60)
        Me.txtLyDo.TabIndex = 0
        Me.txtLyDo.Text = ""
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(18, 59)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(87, 13)
        Me.LabelControl3.TabIndex = 4
        Me.LabelControl3.Text = "Lý do luân chuyển"
        '
        'btChuyen
        '
        Me.btChuyen.BorderColor = System.Drawing.Color.Transparent
        Me.btChuyen.BorderRadius = 18
        Me.btChuyen.ButtonColor = System.Drawing.Color.FromArgb(CType(CType(33, Byte), Integer), CType(CType(150, Byte), Integer), CType(CType(243, Byte), Integer))
        Me.btChuyen.ClickColor = System.Drawing.Color.FromArgb(CType(CType(25, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(210, Byte), Integer))
        Me.btChuyen.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btChuyen.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.btChuyen.HoverColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(136, Byte), Integer), CType(CType(229, Byte), Integer))
        Me.btChuyen.Icon = Nothing
        Me.btChuyen.IconSize = New System.Drawing.Size(20, 20)
        Me.btChuyen.Location = New System.Drawing.Point(321, 227)
        Me.btChuyen.Name = "btChuyen"
        Me.btChuyen.Size = New System.Drawing.Size(146, 39)
        Me.btChuyen.TabIndex = 5
        Me.btChuyen.Text = "Đồng ý"
        Me.btChuyen.TextColor = System.Drawing.Color.White
        '
        'btReject
        '
        Me.btReject.BorderColor = System.Drawing.Color.Transparent
        Me.btReject.BorderRadius = 18
        Me.btReject.ButtonColor = System.Drawing.Color.Red
        Me.btReject.ClickColor = System.Drawing.Color.FromArgb(CType(CType(25, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(210, Byte), Integer))
        Me.btReject.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btReject.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.btReject.HoverColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(136, Byte), Integer), CType(CType(229, Byte), Integer))
        Me.btReject.Icon = Nothing
        Me.btReject.IconSize = New System.Drawing.Size(20, 20)
        Me.btReject.Location = New System.Drawing.Point(149, 227)
        Me.btReject.Name = "btReject"
        Me.btReject.Size = New System.Drawing.Size(146, 39)
        Me.btReject.TabIndex = 6
        Me.btReject.Text = "Không đồng ý"
        Me.btReject.TextColor = System.Drawing.Color.White
        '
        'GridControl1
        '
        Me.GridControl1.Location = New System.Drawing.Point(12, 272)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(588, 149)
        Me.GridControl1.TabIndex = 7
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'frmLuanChuyenHs
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(612, 436)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.btReject)
        Me.Controls.Add(Me.btChuyen)
        Me.Controls.Add(Me.GroupControl1)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmLuanChuyenHs"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Luân chuyển hồ sơ"
        CType(Me.cbDv.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GroupControl1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl1.ResumeLayout(False)
        Me.GroupControl1.PerformLayout()
        CType(Me.txtSoHs.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub
    Friend WithEvents cbDv As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents GroupControl1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents txtLyDo As RichTextBox
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btChuyen As MaterialButton
    Friend WithEvents txtSoHs As DevExpress.XtraEditors.TextEdit
    Friend WithEvents LabelControl4 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtYKien As RichTextBox
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btReject As MaterialButton
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
End Class
