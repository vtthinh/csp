<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmChuyenTDNB
    Inherits DevExpress.XtraEditors.XtraForm

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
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
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmChuyenTDNB))
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.TableLayout = New System.Windows.Forms.TableLayoutPanel()
        Me.Gr1 = New DevExpress.XtraEditors.GroupControl()
        Me.GroupControl2 = New DevExpress.XtraEditors.GroupControl()
        Me.cbemailntd = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.cbemailnxl = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl4 = New DevExpress.XtraEditors.LabelControl()
        Me.cbNguoithamdinh = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.cbNguoixuly = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl5 = New DevExpress.XtraEditors.LabelControl()
        Me.ckcSendEmail = New DevExpress.XtraEditors.CheckEdit()
        Me.lblCombo = New DevExpress.XtraEditors.LabelControl()
        Me.btChuyenPDNB = New DevExpress.XtraEditors.SimpleButton()
        Me.TxtYKienNxl = New System.Windows.Forms.RichTextBox()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.TableLayout.SuspendLayout()
        CType(Me.Gr1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.Gr1.SuspendLayout()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl2.SuspendLayout()
        CType(Me.cbemailntd.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbemailnxl.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbNguoithamdinh.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbNguoixuly.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.ckcSendEmail.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GridControl1
        '
        Me.GridControl1.Location = New System.Drawing.Point(3, 122)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(889, 277)
        Me.GridControl1.TabIndex = 0
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'TableLayout
        '
        Me.TableLayout.ColumnCount = 1
        Me.TableLayout.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.TableLayout.Controls.Add(Me.Gr1, 0, 0)
        Me.TableLayout.Controls.Add(Me.GridControl1, 0, 2)
        Me.TableLayout.Controls.Add(Me.TxtYKienNxl, 0, 3)
        Me.TableLayout.Dock = System.Windows.Forms.DockStyle.Fill
        Me.TableLayout.Location = New System.Drawing.Point(0, 0)
        Me.TableLayout.Name = "TableLayout"
        Me.TableLayout.RowCount = 4
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 129.0!))
        Me.TableLayout.Size = New System.Drawing.Size(895, 710)
        Me.TableLayout.TabIndex = 3
        '
        'Gr1
        '
        Me.Gr1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.Gr1.Controls.Add(Me.GroupControl2)
        Me.Gr1.Controls.Add(Me.ckcSendEmail)
        Me.Gr1.Controls.Add(Me.lblCombo)
        Me.Gr1.Controls.Add(Me.btChuyenPDNB)
        Me.Gr1.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.Gr1.Location = New System.Drawing.Point(3, 3)
        Me.Gr1.Name = "Gr1"
        Me.Gr1.Size = New System.Drawing.Size(889, 113)
        Me.Gr1.TabIndex = 3
        '
        'GroupControl2
        '
        Me.GroupControl2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupControl2.Controls.Add(Me.cbemailntd)
        Me.GroupControl2.Controls.Add(Me.LabelControl1)
        Me.GroupControl2.Controls.Add(Me.LabelControl3)
        Me.GroupControl2.Controls.Add(Me.cbemailnxl)
        Me.GroupControl2.Controls.Add(Me.LabelControl4)
        Me.GroupControl2.Controls.Add(Me.cbNguoithamdinh)
        Me.GroupControl2.Controls.Add(Me.cbNguoixuly)
        Me.GroupControl2.Controls.Add(Me.LabelControl5)
        Me.GroupControl2.Enabled = False
        Me.GroupControl2.Location = New System.Drawing.Point(405, 22)
        Me.GroupControl2.Name = "GroupControl2"
        Me.GroupControl2.ShowCaption = False
        Me.GroupControl2.Size = New System.Drawing.Size(475, 77)
        Me.GroupControl2.TabIndex = 43
        Me.GroupControl2.Text = "Thông báo phí"
        '
        'cbemailntd
        '
        Me.cbemailntd.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cbemailntd.Location = New System.Drawing.Point(351, 42)
        Me.cbemailntd.Name = "cbemailntd"
        Me.cbemailntd.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbemailntd.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbemailntd.Size = New System.Drawing.Size(112, 20)
        Me.cbemailntd.TabIndex = 36
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(240, 45)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(105, 13)
        Me.LabelControl1.TabIndex = 38
        Me.LabelControl1.Text = "Email Người thẩm định"
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(240, 19)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(82, 13)
        Me.LabelControl3.TabIndex = 39
        Me.LabelControl3.Text = "Email Người xử lý"
        '
        'cbemailnxl
        '
        Me.cbemailnxl.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cbemailnxl.Location = New System.Drawing.Point(351, 16)
        Me.cbemailnxl.Name = "cbemailnxl"
        Me.cbemailnxl.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbemailnxl.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbemailnxl.Size = New System.Drawing.Size(112, 20)
        Me.cbemailnxl.TabIndex = 37
        '
        'LabelControl4
        '
        Me.LabelControl4.Location = New System.Drawing.Point(17, 45)
        Me.LabelControl4.Name = "LabelControl4"
        Me.LabelControl4.Size = New System.Drawing.Size(78, 13)
        Me.LabelControl4.TabIndex = 35
        Me.LabelControl4.Text = "Người thẩm định"
        '
        'cbNguoithamdinh
        '
        Me.cbNguoithamdinh.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cbNguoithamdinh.Location = New System.Drawing.Point(104, 42)
        Me.cbNguoithamdinh.Name = "cbNguoithamdinh"
        Me.cbNguoithamdinh.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbNguoithamdinh.Size = New System.Drawing.Size(130, 20)
        Me.cbNguoithamdinh.TabIndex = 34
        '
        'cbNguoixuly
        '
        Me.cbNguoixuly.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cbNguoixuly.Location = New System.Drawing.Point(104, 16)
        Me.cbNguoixuly.Name = "cbNguoixuly"
        Me.cbNguoixuly.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbNguoixuly.Size = New System.Drawing.Size(130, 20)
        Me.cbNguoixuly.TabIndex = 29
        '
        'LabelControl5
        '
        Me.LabelControl5.Location = New System.Drawing.Point(17, 19)
        Me.LabelControl5.Name = "LabelControl5"
        Me.LabelControl5.Size = New System.Drawing.Size(55, 13)
        Me.LabelControl5.TabIndex = 27
        Me.LabelControl5.Text = "Người xử lý"
        '
        'ckcSendEmail
        '
        Me.ckcSendEmail.Location = New System.Drawing.Point(9, 26)
        Me.ckcSendEmail.Name = "ckcSendEmail"
        Me.ckcSendEmail.Properties.Caption = "Gửi email khi chuyển"
        Me.ckcSendEmail.Size = New System.Drawing.Size(169, 20)
        Me.ckcSendEmail.TabIndex = 42
        '
        'lblCombo
        '
        Me.lblCombo.Appearance.Font = New System.Drawing.Font("Tahoma", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblCombo.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.lblCombo.Appearance.Options.UseFont = True
        Me.lblCombo.Appearance.Options.UseForeColor = True
        Me.lblCombo.Location = New System.Drawing.Point(200, 69)
        Me.lblCombo.Name = "lblCombo"
        Me.lblCombo.Size = New System.Drawing.Size(7, 19)
        Me.lblCombo.TabIndex = 27
        Me.lblCombo.Text = "-"
        '
        'btChuyenPDNB
        '
        Me.btChuyenPDNB.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btChuyenPDNB.ImageOptions.Image = CType(resources.GetObject("btChuyenPDNB.ImageOptions.Image"), System.Drawing.Image)
        Me.btChuyenPDNB.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btChuyenPDNB.Location = New System.Drawing.Point(9, 60)
        Me.btChuyenPDNB.Name = "btChuyenPDNB"
        Me.btChuyenPDNB.Size = New System.Drawing.Size(169, 39)
        Me.btChuyenPDNB.TabIndex = 25
        Me.btChuyenPDNB.Text = "Chuyển thẩm định nội bộ"
        '
        'TxtYKienNxl
        '
        Me.TxtYKienNxl.Dock = System.Windows.Forms.DockStyle.Fill
        Me.TxtYKienNxl.Location = New System.Drawing.Point(3, 405)
        Me.TxtYKienNxl.Name = "TxtYKienNxl"
        Me.TxtYKienNxl.Size = New System.Drawing.Size(889, 302)
        Me.TxtYKienNxl.TabIndex = 4
        Me.TxtYKienNxl.Text = "Đã xử lý xong, chuyển thẩm định nội bộ"
        '
        'frmChuyenTDNB
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(895, 710)
        Me.Controls.Add(Me.TableLayout)
        Me.MaximizeBox = False
        Me.Name = "frmChuyenTDNB"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Chuyển thẩm định nội bộ"
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.TableLayout.ResumeLayout(False)
        CType(Me.Gr1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.Gr1.ResumeLayout(False)
        Me.Gr1.PerformLayout()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl2.ResumeLayout(False)
        Me.GroupControl2.PerformLayout()
        CType(Me.cbemailntd.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbemailnxl.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbNguoithamdinh.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbNguoixuly.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.ckcSendEmail.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents TableLayout As TableLayoutPanel
    Friend WithEvents Gr1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents btChuyenPDNB As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblCombo As DevExpress.XtraEditors.LabelControl
    Friend WithEvents ckcSendEmail As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents GroupControl2 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents cbemailntd As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbemailnxl As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl4 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbNguoithamdinh As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents cbNguoixuly As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl5 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents TxtYKienNxl As RichTextBox
End Class
