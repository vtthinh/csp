<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmBaogia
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
        Me.cbTn = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.dateNgayTbg = New DevExpress.XtraEditors.DateEdit()
        Me.btExportTbg = New System.Windows.Forms.Button()
        Me.LabelControl5 = New DevExpress.XtraEditors.LabelControl()
        Me.SaveFileDialog = New System.Windows.Forms.SaveFileDialog()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.TimerLoad = New System.Windows.Forms.Timer(Me.components)
        Me.FolderBrowserDialog = New System.Windows.Forms.FolderBrowserDialog()
        CType(Me.cbTn.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dateNgayTbg.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dateNgayTbg.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'cbTn
        '
        Me.cbTn.Location = New System.Drawing.Point(99, 12)
        Me.cbTn.Name = "cbTn"
        Me.cbTn.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbTn.Size = New System.Drawing.Size(100, 20)
        Me.cbTn.TabIndex = 27
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(30, 15)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(41, 13)
        Me.LabelControl1.TabIndex = 26
        Me.LabelControl1.Text = "Số hồ sơ"
        '
        'dateNgayTbg
        '
        Me.dateNgayTbg.EditValue = Nothing
        Me.dateNgayTbg.Location = New System.Drawing.Point(99, 38)
        Me.dateNgayTbg.Name = "dateNgayTbg"
        Me.dateNgayTbg.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.dateNgayTbg.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.dateNgayTbg.Properties.MaskSettings.Set("mask", "d")
        Me.dateNgayTbg.Size = New System.Drawing.Size(100, 20)
        Me.dateNgayTbg.TabIndex = 25
        '
        'btExportTbg
        '
        Me.btExportTbg.Location = New System.Drawing.Point(205, 15)
        Me.btExportTbg.Name = "btExportTbg"
        Me.btExportTbg.Size = New System.Drawing.Size(100, 39)
        Me.btExportTbg.TabIndex = 22
        Me.btExportTbg.Text = "Xuất báo giá"
        Me.btExportTbg.UseVisualStyleBackColor = True
        '
        'LabelControl5
        '
        Me.LabelControl5.Location = New System.Drawing.Point(30, 41)
        Me.LabelControl5.Name = "LabelControl5"
        Me.LabelControl5.Size = New System.Drawing.Size(63, 13)
        Me.LabelControl5.TabIndex = 2
        Me.LabelControl5.Text = "Ngày báo giá"
        '
        'SaveFileDialog
        '
        Me.SaveFileDialog.FileName = "TN"
        Me.SaveFileDialog.Filter = "Microsoft Word (*.docx)|*.docx"
        '
        'GridControl1
        '
        Me.GridControl1.Location = New System.Drawing.Point(12, 151)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(661, 318)
        Me.GridControl1.TabIndex = 26
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        '
        'TimerLoad
        '
        '
        'FolderBrowserDialog
        '
        Me.FolderBrowserDialog.RootFolder = System.Environment.SpecialFolder.MyComputer
        '
        'frmBaogia
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(333, 93)
        Me.Controls.Add(Me.btExportTbg)
        Me.Controls.Add(Me.cbTn)
        Me.Controls.Add(Me.LabelControl1)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.dateNgayTbg)
        Me.Controls.Add(Me.LabelControl5)
        Me.MaximizeBox = False
        Me.Name = "frmBaogia"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Xuất báo giá"
        CType(Me.cbTn.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dateNgayTbg.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dateNgayTbg.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents GroupControl3 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents dateNgayTbg As DevExpress.XtraEditors.DateEdit
    Friend WithEvents btExportTbg As Button
    Friend WithEvents LabelControl5 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents SaveFileDialog As SaveFileDialog
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbTn As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents TimerLoad As Timer
    Friend WithEvents FolderBrowserDialog As FolderBrowserDialog
End Class
