<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class FrmReportHsChuaCapGcn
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(FrmReportHsChuaCapGcn))
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.BtExport = New DevExpress.XtraEditors.SimpleButton()
        Me.CheckedListBoxControl1 = New DevExpress.XtraEditors.CheckedListBoxControl()
        Me.CheckedListBoxControl2 = New DevExpress.XtraEditors.CheckedListBoxControl()
        CType(Me.CheckedListBoxControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.CheckedListBoxControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(12, 26)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(115, 13)
        Me.LabelControl1.TabIndex = 0
        Me.LabelControl1.Text = "Chọn các trường dữ liệu"
        '
        'BtExport
        '
        Me.BtExport.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.BtExport.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.BtExport.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.BtExport.Appearance.Options.UseFont = True
        Me.BtExport.Appearance.Options.UseForeColor = True
        Me.BtExport.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.BtExport.ImageOptions.Image = CType(resources.GetObject("btHoanThanh.ImageOptions.Image"), System.Drawing.Image)
        Me.BtExport.Location = New System.Drawing.Point(264, 459)
        Me.BtExport.Name = "BtExport"
        Me.BtExport.Size = New System.Drawing.Size(134, 41)
        Me.BtExport.TabIndex = 36
        Me.BtExport.Text = "Xuất ra Excel"
        '
        'CheckedListBoxControl1
        '
        Me.CheckedListBoxControl1.Location = New System.Drawing.Point(12, 45)
        Me.CheckedListBoxControl1.Name = "CheckedListBoxControl1"
        Me.CheckedListBoxControl1.Size = New System.Drawing.Size(348, 385)
        Me.CheckedListBoxControl1.TabIndex = 37
        '
        'CheckedListBoxControl2
        '
        Me.CheckedListBoxControl2.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.CheckedListBoxControl2.Location = New System.Drawing.Point(12, 45)
        Me.CheckedListBoxControl2.Name = "CheckedListBoxControl2"
        Me.CheckedListBoxControl2.Size = New System.Drawing.Size(645, 401)
        Me.CheckedListBoxControl2.TabIndex = 38
        '
        'FrmReportHsChuaCapGcn
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(669, 512)
        Me.Controls.Add(Me.CheckedListBoxControl2)
        Me.Controls.Add(Me.CheckedListBoxControl1)
        Me.Controls.Add(Me.BtExport)
        Me.Controls.Add(Me.LabelControl1)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "FrmReportHsChuaCapGcn"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Báo cáo các hồ sơ chưa cấp GCN"
        CType(Me.CheckedListBoxControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.CheckedListBoxControl2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents BtExport As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents CheckedListBoxControl1 As DevExpress.XtraEditors.CheckedListBoxControl
    Friend WithEvents CheckedListBoxControl2 As DevExpress.XtraEditors.CheckedListBoxControl
End Class
