<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmTbp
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
        Me.components = New System.ComponentModel.Container()
        Me.GroupControl3 = New DevExpress.XtraEditors.GroupControl()
        Me.cbTn = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.dateNgayTbp = New DevExpress.XtraEditors.DateEdit()
        Me.LabelControl5 = New DevExpress.XtraEditors.LabelControl()
        Me.btExportTbp2 = New System.Windows.Forms.Button()
        Me.btExportTbp1 = New System.Windows.Forms.Button()
        Me.SaveFileDialog = New System.Windows.Forms.SaveFileDialog()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.TimerLoad = New System.Windows.Forms.Timer(Me.components)
        Me.FolderBrowserDialog = New System.Windows.Forms.FolderBrowserDialog()
        Me.btTinhTbp = New System.Windows.Forms.Button()
        CType(Me.GroupControl3, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl3.SuspendLayout()
        CType(Me.cbTn.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dateNgayTbp.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dateNgayTbp.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GroupControl3
        '
        Me.GroupControl3.Controls.Add(Me.cbTn)
        Me.GroupControl3.Controls.Add(Me.LabelControl1)
        Me.GroupControl3.Controls.Add(Me.dateNgayTbp)
        Me.GroupControl3.Controls.Add(Me.LabelControl5)
        Me.GroupControl3.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.GroupControl3.Location = New System.Drawing.Point(12, 12)
        Me.GroupControl3.Name = "GroupControl3"
        Me.GroupControl3.Size = New System.Drawing.Size(818, 59)
        Me.GroupControl3.TabIndex = 25
        '
        'cbTn
        '
        Me.cbTn.Location = New System.Drawing.Point(65, 23)
        Me.cbTn.Name = "cbTn"
        Me.cbTn.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbTn.Size = New System.Drawing.Size(100, 20)
        Me.cbTn.TabIndex = 27
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(18, 26)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(41, 13)
        Me.LabelControl1.TabIndex = 26
        Me.LabelControl1.Text = "Số hồ sơ"
        '
        'dateNgayTbp
        '
        Me.dateNgayTbp.EditValue = Nothing
        Me.dateNgayTbp.Location = New System.Drawing.Point(240, 23)
        Me.dateNgayTbp.Name = "dateNgayTbp"
        Me.dateNgayTbp.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.dateNgayTbp.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.dateNgayTbp.Properties.MaskSettings.Set("mask", "d")
        Me.dateNgayTbp.Size = New System.Drawing.Size(100, 20)
        Me.dateNgayTbp.TabIndex = 25
        '
        'LabelControl5
        '
        Me.LabelControl5.Location = New System.Drawing.Point(171, 26)
        Me.LabelControl5.Name = "LabelControl5"
        Me.LabelControl5.Size = New System.Drawing.Size(64, 13)
        Me.LabelControl5.TabIndex = 2
        Me.LabelControl5.Text = "Ngày gửi TBP"
        '
        'btExportTbp2
        '
        Me.btExportTbp2.Location = New System.Drawing.Point(318, 77)
        Me.btExportTbp2.Name = "btExportTbp2"
        Me.btExportTbp2.Size = New System.Drawing.Size(169, 39)
        Me.btExportTbp2.TabIndex = 28
        Me.btExportTbp2.Text = "Xuất thông báo phí bổ sung"
        Me.btExportTbp2.UseVisualStyleBackColor = True
        '
        'btExportTbp1
        '
        Me.btExportTbp1.Location = New System.Drawing.Point(165, 77)
        Me.btExportTbp1.Name = "btExportTbp1"
        Me.btExportTbp1.Size = New System.Drawing.Size(147, 39)
        Me.btExportTbp1.TabIndex = 22
        Me.btExportTbp1.Text = "Xuất thông báo phí"
        Me.btExportTbp1.UseVisualStyleBackColor = True
        '
        'SaveFileDialog
        '
        Me.SaveFileDialog.FileName = "TN"
        Me.SaveFileDialog.Filter = "Microsoft Word (*.docx)|*.docx"
        '
        'GridControl1
        '
        Me.GridControl1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GridControl1.Location = New System.Drawing.Point(12, 122)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(818, 381)
        Me.GridControl1.TabIndex = 26
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'TimerLoad
        '
        Me.TimerLoad.Enabled = True
        '
        'FolderBrowserDialog
        '
        Me.FolderBrowserDialog.RootFolder = System.Environment.SpecialFolder.MyComputer
        '
        'btTinhTbp
        '
        Me.btTinhTbp.Location = New System.Drawing.Point(12, 77)
        Me.btTinhTbp.Name = "btTinhTbp"
        Me.btTinhTbp.Size = New System.Drawing.Size(147, 39)
        Me.btTinhTbp.TabIndex = 29
        Me.btTinhTbp.Text = "Tính thông báo phí"
        Me.btTinhTbp.UseVisualStyleBackColor = True
        '
        'frmTbp
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(842, 515)
        Me.Controls.Add(Me.btExportTbp2)
        Me.Controls.Add(Me.btTinhTbp)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.GroupControl3)
        Me.Controls.Add(Me.btExportTbp1)
        Me.MaximizeBox = False
        Me.Name = "frmTbp"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Xuất thông báo phí"
        CType(Me.GroupControl3, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl3.ResumeLayout(False)
        Me.GroupControl3.PerformLayout()
        CType(Me.cbTn.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dateNgayTbp.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dateNgayTbp.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents GroupControl3 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents dateNgayTbp As DevExpress.XtraEditors.DateEdit
    Friend WithEvents btExportTbp1 As Button
    Friend WithEvents LabelControl5 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents SaveFileDialog As SaveFileDialog
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbTn As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents TimerLoad As Timer
    Friend WithEvents FolderBrowserDialog As FolderBrowserDialog
    Friend WithEvents btExportTbp2 As Button
    Friend WithEvents btTinhTbp As Button
End Class
