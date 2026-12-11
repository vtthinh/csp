<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmExportGcn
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
        Me.GroupControl3 = New DevExpress.XtraEditors.GroupControl()
        Me.CkcInDauHq = New DevExpress.XtraEditors.CheckEdit()
        Me.btDel = New System.Windows.Forms.Button()
        Me.lblsogcn = New DevExpress.XtraEditors.LabelControl()
        Me.lblsohoso = New DevExpress.XtraEditors.LabelControl()
        Me.byGcn = New System.Windows.Forms.RadioButton()
        Me.byHs = New System.Windows.Forms.RadioButton()
        Me.btExportGcn = New System.Windows.Forms.Button()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.FolderBrowserDialog = New System.Windows.Forms.FolderBrowserDialog()
        CType(Me.GroupControl3, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl3.SuspendLayout()
        CType(Me.CkcInDauHq.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GroupControl3
        '
        Me.GroupControl3.Controls.Add(Me.CkcInDauHq)
        Me.GroupControl3.Controls.Add(Me.btDel)
        Me.GroupControl3.Controls.Add(Me.lblsogcn)
        Me.GroupControl3.Controls.Add(Me.lblsohoso)
        Me.GroupControl3.Controls.Add(Me.byGcn)
        Me.GroupControl3.Controls.Add(Me.byHs)
        Me.GroupControl3.Controls.Add(Me.btExportGcn)
        Me.GroupControl3.Location = New System.Drawing.Point(12, 12)
        Me.GroupControl3.Name = "GroupControl3"
        Me.GroupControl3.Size = New System.Drawing.Size(313, 167)
        Me.GroupControl3.TabIndex = 26
        Me.GroupControl3.Text = "Xuất theo số hồ sơ hoặc theo số GCN"
        '
        'CkcInDauHq
        '
        Me.CkcInDauHq.Enabled = False
        Me.CkcInDauHq.Location = New System.Drawing.Point(17, 88)
        Me.CkcInDauHq.Name = "CkcInDauHq"
        Me.CkcInDauHq.Properties.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.CkcInDauHq.Properties.Appearance.Options.UseForeColor = True
        Me.CkcInDauHq.Properties.Caption = "In dấu hợp quy"
        Me.CkcInDauHq.Size = New System.Drawing.Size(101, 20)
        Me.CkcInDauHq.TabIndex = 30
        '
        'btDel
        '
        Me.btDel.ForeColor = System.Drawing.Color.Red
        Me.btDel.Location = New System.Drawing.Point(161, 114)
        Me.btDel.Name = "btDel"
        Me.btDel.Size = New System.Drawing.Size(138, 39)
        Me.btDel.TabIndex = 27
        Me.btDel.Text = "Xóa Giấy chứng nhận"
        Me.btDel.UseVisualStyleBackColor = True
        '
        'lblsogcn
        '
        Me.lblsogcn.Location = New System.Drawing.Point(119, 61)
        Me.lblsogcn.Name = "lblsogcn"
        Me.lblsogcn.Size = New System.Drawing.Size(66, 13)
        Me.lblsogcn.TabIndex = 26
        Me.lblsogcn.Text = "LabelControl4"
        '
        'lblsohoso
        '
        Me.lblsohoso.Location = New System.Drawing.Point(119, 39)
        Me.lblsohoso.Name = "lblsohoso"
        Me.lblsohoso.Size = New System.Drawing.Size(66, 13)
        Me.lblsohoso.TabIndex = 25
        Me.lblsohoso.Text = "LabelControl1"
        '
        'byGcn
        '
        Me.byGcn.AutoSize = True
        Me.byGcn.Checked = True
        Me.byGcn.Location = New System.Drawing.Point(17, 59)
        Me.byGcn.Name = "byGcn"
        Me.byGcn.Size = New System.Drawing.Size(91, 17)
        Me.byGcn.TabIndex = 24
        Me.byGcn.TabStop = True
        Me.byGcn.Text = "Theo số GCN:"
        Me.byGcn.UseVisualStyleBackColor = True
        '
        'byHs
        '
        Me.byHs.AutoSize = True
        Me.byHs.Location = New System.Drawing.Point(17, 35)
        Me.byHs.Name = "byHs"
        Me.byHs.Size = New System.Drawing.Size(96, 17)
        Me.byHs.TabIndex = 23
        Me.byHs.Text = "Theo số hồ sơ:"
        Me.byHs.UseVisualStyleBackColor = True
        '
        'btExportGcn
        '
        Me.btExportGcn.Location = New System.Drawing.Point(17, 114)
        Me.btExportGcn.Name = "btExportGcn"
        Me.btExportGcn.Size = New System.Drawing.Size(138, 39)
        Me.btExportGcn.TabIndex = 22
        Me.btExportGcn.Text = "Xuất Giấy chứng nhận"
        Me.btExportGcn.UseVisualStyleBackColor = True
        '
        'GridControl1
        '
        Me.GridControl1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GridControl1.Location = New System.Drawing.Point(12, 294)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(314, 0)
        Me.GridControl1.TabIndex = 29
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'FolderBrowserDialog
        '
        Me.FolderBrowserDialog.RootFolder = System.Environment.SpecialFolder.MyComputer
        '
        'frmExportGcn
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(338, 195)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.GroupControl3)
        Me.MaximizeBox = False
        Me.Name = "frmExportGcn"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Xuất Giấy chứng nhận"
        CType(Me.GroupControl3, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl3.ResumeLayout(False)
        Me.GroupControl3.PerformLayout()
        CType(Me.CkcInDauHq.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents GroupControl3 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents btExportGcn As Button
    Friend WithEvents lblsogcn As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblsohoso As DevExpress.XtraEditors.LabelControl
    Friend WithEvents byGcn As RadioButton
    Friend WithEvents byHs As RadioButton
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents btDel As Button
    Friend WithEvents FolderBrowserDialog As FolderBrowserDialog
    Friend WithEvents CkcInDauHq As DevExpress.XtraEditors.CheckEdit
End Class
