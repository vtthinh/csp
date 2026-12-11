<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class FrmCode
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(FrmCode))
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.TxtMaKhuVuc = New DevExpress.XtraEditors.TextEdit()
        Me.LblNote = New DevExpress.XtraEditors.LabelControl()
        Me.TxtNAME = New DevExpress.XtraEditors.TextEdit()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.btPheDuyet = New DevExpress.XtraEditors.SimpleButton()
        Me.LblTenDn = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.NgayCODE = New DevExpress.XtraEditors.DateEdit()
        Me.LabelControl4 = New DevExpress.XtraEditors.LabelControl()
        Me.BtDelCode = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.TxtMaKhuVuc.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.TxtNAME.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.NgayCODE.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.NgayCODE.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(171, 74)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(28, 13)
        Me.LabelControl1.TabIndex = 0
        Me.LabelControl1.Text = "CODE"
        '
        'TxtMaKhuVuc
        '
        Me.TxtMaKhuVuc.Location = New System.Drawing.Point(205, 71)
        Me.TxtMaKhuVuc.Name = "TxtMaKhuVuc"
        Me.TxtMaKhuVuc.Size = New System.Drawing.Size(177, 20)
        Me.TxtMaKhuVuc.TabIndex = 1
        '
        'LblNote
        '
        Me.LblNote.Location = New System.Drawing.Point(12, 43)
        Me.LblNote.Name = "LblNote"
        Me.LblNote.Size = New System.Drawing.Size(55, 13)
        Me.LblNote.TabIndex = 2
        Me.LblNote.Text = "Mã khu vực"
        '
        'TxtNAME
        '
        Me.TxtNAME.EditValue = "TQC"
        Me.TxtNAME.Enabled = False
        Me.TxtNAME.Location = New System.Drawing.Point(46, 71)
        Me.TxtNAME.Name = "TxtNAME"
        Me.TxtNAME.Size = New System.Drawing.Size(119, 20)
        Me.TxtNAME.TabIndex = 4
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(12, 74)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(28, 13)
        Me.LabelControl2.TabIndex = 3
        Me.LabelControl2.Text = "NAME"
        '
        'btPheDuyet
        '
        Me.btPheDuyet.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btPheDuyet.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btPheDuyet.ImageOptions.Image = CType(resources.GetObject("btPheDuyet.ImageOptions.Image"), System.Drawing.Image)
        Me.btPheDuyet.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btPheDuyet.Location = New System.Drawing.Point(12, 171)
        Me.btPheDuyet.Name = "btPheDuyet"
        Me.btPheDuyet.Size = New System.Drawing.Size(187, 39)
        Me.btPheDuyet.TabIndex = 25
        Me.btPheDuyet.Text = "Cấp CODE và NAME"
        '
        'LblTenDn
        '
        Me.LblTenDn.Appearance.Font = New System.Drawing.Font("Tahoma", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LblTenDn.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.LblTenDn.Appearance.Options.UseFont = True
        Me.LblTenDn.Appearance.Options.UseForeColor = True
        Me.LblTenDn.Location = New System.Drawing.Point(12, 12)
        Me.LblTenDn.Name = "LblTenDn"
        Me.LblTenDn.Size = New System.Drawing.Size(42, 14)
        Me.LblTenDn.TabIndex = 26
        Me.LblTenDn.Text = "Tên DN"
        '
        'LabelControl3
        '
        Me.LabelControl3.Appearance.Font = New System.Drawing.Font("Tahoma", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelControl3.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.LabelControl3.Appearance.Options.UseFont = True
        Me.LabelControl3.Appearance.Options.UseForeColor = True
        Me.LabelControl3.Location = New System.Drawing.Point(12, 137)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(370, 14)
        Me.LabelControl3.TabIndex = 27
        Me.LabelControl3.Text = "Hệ thống tự xác định mã khu vực, lui lòng kiểm tra lại trước khi cấp"
        '
        'NgayCODE
        '
        Me.NgayCODE.EditValue = Nothing
        Me.NgayCODE.Location = New System.Drawing.Point(205, 98)
        Me.NgayCODE.Name = "NgayCODE"
        Me.NgayCODE.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.NgayCODE.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.NgayCODE.Size = New System.Drawing.Size(177, 20)
        Me.NgayCODE.TabIndex = 28
        '
        'LabelControl4
        '
        Me.LabelControl4.Location = New System.Drawing.Point(12, 101)
        Me.LabelControl4.Name = "LabelControl4"
        Me.LabelControl4.Size = New System.Drawing.Size(156, 13)
        Me.LabelControl4.TabIndex = 29
        Me.LabelControl4.Text = "Chính thức sử dụng dấu từ ngày"
        '
        'BtDelCode
        '
        Me.BtDelCode.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.BtDelCode.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.BtDelCode.ImageOptions.Image = CType(resources.GetObject("SimpleButton1.ImageOptions.Image"), System.Drawing.Image)
        Me.BtDelCode.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.BtDelCode.Location = New System.Drawing.Point(205, 171)
        Me.BtDelCode.Name = "BtDelCode"
        Me.BtDelCode.Size = New System.Drawing.Size(177, 39)
        Me.BtDelCode.TabIndex = 30
        Me.BtDelCode.Text = "Xóa CODE và NAME"
        '
        'FrmCode
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(394, 234)
        Me.Controls.Add(Me.BtDelCode)
        Me.Controls.Add(Me.LabelControl4)
        Me.Controls.Add(Me.NgayCODE)
        Me.Controls.Add(Me.LabelControl3)
        Me.Controls.Add(Me.LblTenDn)
        Me.Controls.Add(Me.btPheDuyet)
        Me.Controls.Add(Me.TxtNAME)
        Me.Controls.Add(Me.LabelControl2)
        Me.Controls.Add(Me.LblNote)
        Me.Controls.Add(Me.TxtMaKhuVuc)
        Me.Controls.Add(Me.LabelControl1)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "FrmCode"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Code và Name"
        CType(Me.TxtMaKhuVuc.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.TxtNAME.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.NgayCODE.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.NgayCODE.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents TxtMaKhuVuc As DevExpress.XtraEditors.TextEdit
    Friend WithEvents LblNote As DevExpress.XtraEditors.LabelControl
    Friend WithEvents TxtNAME As DevExpress.XtraEditors.TextEdit
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btPheDuyet As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents LblTenDn As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents NgayCODE As DevExpress.XtraEditors.DateEdit
    Friend WithEvents LabelControl4 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents BtDelCode As DevExpress.XtraEditors.SimpleButton
End Class
