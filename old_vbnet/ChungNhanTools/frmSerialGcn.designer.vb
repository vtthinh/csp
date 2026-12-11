<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmSerialGcn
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
        Me.components = New System.ComponentModel.Container()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmSerialGcn))
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.btDel1 = New DevExpress.XtraEditors.SimpleButton()
        Me.GC1 = New DevExpress.XtraEditors.GroupControl()
        Me.btTaoSerial = New DevExpress.XtraEditors.SimpleButton()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.TextEdit3 = New DevExpress.XtraEditors.TextEdit()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.TextEdit2 = New DevExpress.XtraEditors.TextEdit()
        Me.TextEdit1 = New DevExpress.XtraEditors.TextEdit()
        Me.TimerLoad = New System.Windows.Forms.Timer(Me.components)
        Me.GroupControl2 = New DevExpress.XtraEditors.GroupControl()
        Me.cbGcn = New DevExpress.XtraEditors.SearchLookUpEdit()
        Me.SearchLookUpEdit1View = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.LabelControl4 = New DevExpress.XtraEditors.LabelControl()
        Me.txtSerial = New DevExpress.XtraEditors.TextEdit()
        Me.btUpdateSerial = New DevExpress.XtraEditors.SimpleButton()
        Me.LabelControl6 = New DevExpress.XtraEditors.LabelControl()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GC1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GC1.SuspendLayout()
        CType(Me.TextEdit3.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.TextEdit2.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.TextEdit1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl2.SuspendLayout()
        CType(Me.cbGcn.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.SearchLookUpEdit1View, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.txtSerial.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsFind.FindDelay = 500
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'GridControl1
        '
        Me.GridControl1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GridControl1.Location = New System.Drawing.Point(12, 109)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(421, 287)
        Me.GridControl1.TabIndex = 76
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'btDel1
        '
        Me.btDel1.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btDel1.ImageOptions.Image = CType(resources.GetObject("btDel1.ImageOptions.Image"), System.Drawing.Image)
        Me.btDel1.Location = New System.Drawing.Point(237, 44)
        Me.btDel1.Name = "btDel1"
        Me.btDel1.Size = New System.Drawing.Size(154, 36)
        Me.btDel1.TabIndex = 11
        Me.btDel1.Text = "Xóa Serial chưa sử dụng"
        '
        'GC1
        '
        Me.GC1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GC1.Controls.Add(Me.btTaoSerial)
        Me.GC1.Controls.Add(Me.LabelControl3)
        Me.GC1.Controls.Add(Me.TextEdit3)
        Me.GC1.Controls.Add(Me.LabelControl2)
        Me.GC1.Controls.Add(Me.LabelControl1)
        Me.GC1.Controls.Add(Me.btDel1)
        Me.GC1.Controls.Add(Me.TextEdit2)
        Me.GC1.Controls.Add(Me.TextEdit1)
        Me.GC1.Location = New System.Drawing.Point(12, 402)
        Me.GC1.Name = "GC1"
        Me.GC1.ShowCaption = False
        Me.GC1.Size = New System.Drawing.Size(421, 99)
        Me.GC1.TabIndex = 76
        Me.GC1.Text = "GroupControl1"
        '
        'btTaoSerial
        '
        Me.btTaoSerial.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btTaoSerial.ImageOptions.Image = CType(resources.GetObject("btTaoSerial.ImageOptions.Image"), System.Drawing.Image)
        Me.btTaoSerial.Location = New System.Drawing.Point(82, 44)
        Me.btTaoSerial.Name = "btTaoSerial"
        Me.btTaoSerial.Size = New System.Drawing.Size(149, 36)
        Me.btTaoSerial.TabIndex = 15
        Me.btTaoSerial.Text = "Tạo số Serial phôi GCN"
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(270, 21)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(42, 13)
        Me.LabelControl3.TabIndex = 5
        Me.LabelControl3.Text = "Số lượng"
        '
        'TextEdit3
        '
        Me.TextEdit3.EditValue = "1000"
        Me.TextEdit3.Location = New System.Drawing.Point(318, 18)
        Me.TextEdit3.Name = "TextEdit3"
        Me.TextEdit3.Size = New System.Drawing.Size(73, 20)
        Me.TextEdit3.TabIndex = 4
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(134, 21)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(58, 13)
        Me.LabelControl2.TabIndex = 3
        Me.LabelControl2.Text = "Số tiếp theo"
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(12, 21)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(64, 13)
        Me.LabelControl1.TabIndex = 2
        Me.LabelControl1.Text = "Chuỗi cố định"
        '
        'TextEdit2
        '
        Me.TextEdit2.EditValue = "1"
        Me.TextEdit2.Location = New System.Drawing.Point(198, 18)
        Me.TextEdit2.Name = "TextEdit2"
        Me.TextEdit2.Size = New System.Drawing.Size(66, 20)
        Me.TextEdit2.TabIndex = 1
        '
        'TextEdit1
        '
        Me.TextEdit1.EditValue = "24L1-D"
        Me.TextEdit1.Location = New System.Drawing.Point(82, 18)
        Me.TextEdit1.Name = "TextEdit1"
        Me.TextEdit1.Size = New System.Drawing.Size(46, 20)
        Me.TextEdit1.TabIndex = 0
        '
        'TimerLoad
        '
        Me.TimerLoad.Enabled = True
        '
        'GroupControl2
        '
        Me.GroupControl2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupControl2.Controls.Add(Me.cbGcn)
        Me.GroupControl2.Controls.Add(Me.LabelControl4)
        Me.GroupControl2.Controls.Add(Me.txtSerial)
        Me.GroupControl2.Controls.Add(Me.btUpdateSerial)
        Me.GroupControl2.Controls.Add(Me.LabelControl6)
        Me.GroupControl2.Location = New System.Drawing.Point(12, 7)
        Me.GroupControl2.Name = "GroupControl2"
        Me.GroupControl2.ShowCaption = False
        Me.GroupControl2.Size = New System.Drawing.Size(421, 96)
        Me.GroupControl2.TabIndex = 0
        Me.GroupControl2.Text = "GroupControl2"
        '
        'cbGcn
        '
        Me.cbGcn.Location = New System.Drawing.Point(77, 19)
        Me.cbGcn.Name = "cbGcn"
        Me.cbGcn.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbGcn.Properties.PopupView = Me.SearchLookUpEdit1View
        Me.cbGcn.Size = New System.Drawing.Size(154, 20)
        Me.cbGcn.TabIndex = 4
        '
        'SearchLookUpEdit1View
        '
        Me.SearchLookUpEdit1View.FocusRectStyle = DevExpress.XtraGrid.Views.Grid.DrawFocusRectStyle.RowFocus
        Me.SearchLookUpEdit1View.Name = "SearchLookUpEdit1View"
        Me.SearchLookUpEdit1View.OptionsSelection.EnableAppearanceFocusedCell = False
        Me.SearchLookUpEdit1View.OptionsView.ShowGroupPanel = False
        '
        'LabelControl4
        '
        Me.LabelControl4.Location = New System.Drawing.Point(237, 22)
        Me.LabelControl4.Name = "LabelControl4"
        Me.LabelControl4.Size = New System.Drawing.Size(26, 13)
        Me.LabelControl4.TabIndex = 3
        Me.LabelControl4.Text = "Serial"
        '
        'txtSerial
        '
        Me.txtSerial.Enabled = False
        Me.txtSerial.Location = New System.Drawing.Point(266, 19)
        Me.txtSerial.Name = "txtSerial"
        Me.txtSerial.Size = New System.Drawing.Size(139, 20)
        Me.txtSerial.TabIndex = 1
        '
        'btUpdateSerial
        '
        Me.btUpdateSerial.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btUpdateSerial.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.btUpdateSerial.Appearance.Options.UseFont = True
        Me.btUpdateSerial.Appearance.Options.UseForeColor = True
        Me.btUpdateSerial.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btUpdateSerial.Enabled = False
        Me.btUpdateSerial.ImageOptions.Image = CType(resources.GetObject("btUpdateSerial.ImageOptions.Image"), System.Drawing.Image)
        Me.btUpdateSerial.Location = New System.Drawing.Point(8, 45)
        Me.btUpdateSerial.Name = "btUpdateSerial"
        Me.btUpdateSerial.Size = New System.Drawing.Size(397, 35)
        Me.btUpdateSerial.TabIndex = 2
        Me.btUpdateSerial.Text = "Cập nhật Serial phôi GCN"
        '
        'LabelControl6
        '
        Me.LabelControl6.Location = New System.Drawing.Point(8, 22)
        Me.LabelControl6.Name = "LabelControl6"
        Me.LabelControl6.Size = New System.Drawing.Size(63, 13)
        Me.LabelControl6.TabIndex = 2
        Me.LabelControl6.Text = "Chọn số GCN"
        '
        'frmSerialGcn
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(445, 513)
        Me.Controls.Add(Me.GroupControl2)
        Me.Controls.Add(Me.GC1)
        Me.Controls.Add(Me.GridControl1)
        Me.MaximizeBox = False
        Me.Name = "frmSerialGcn"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Quản lý Serial phôi GCN"
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GC1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GC1.ResumeLayout(False)
        Me.GC1.PerformLayout()
        CType(Me.TextEdit3.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.TextEdit2.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.TextEdit1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl2.ResumeLayout(False)
        Me.GroupControl2.PerformLayout()
        CType(Me.cbGcn.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.SearchLookUpEdit1View, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.txtSerial.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents btDel1 As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents GC1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents TextEdit1 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents TextEdit3 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents TextEdit2 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btTaoSerial As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents TimerLoad As Timer
    Friend WithEvents GroupControl2 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents btUpdateSerial As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents LabelControl6 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtSerial As DevExpress.XtraEditors.TextEdit
    Friend WithEvents LabelControl4 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbGcn As DevExpress.XtraEditors.SearchLookUpEdit
    Friend WithEvents SearchLookUpEdit1View As DevExpress.XtraGrid.Views.Grid.GridView
End Class
