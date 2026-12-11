<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmHangSanXuat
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmHangSanXuat))
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.btSave1 = New DevExpress.XtraEditors.SimpleButton()
        Me.btAdd1 = New DevExpress.XtraEditors.SimpleButton()
        Me.btEdit1 = New DevExpress.XtraEditors.SimpleButton()
        Me.btDel1 = New DevExpress.XtraEditors.SimpleButton()
        Me.GroupControl2 = New DevExpress.XtraEditors.GroupControl()
        Me.RadioButton2 = New System.Windows.Forms.RadioButton()
        Me.RadioButton1 = New System.Windows.Forms.RadioButton()
        Me.btChon = New DevExpress.XtraEditors.SimpleButton()
        Me.btExit = New DevExpress.XtraEditors.SimpleButton()
        Me.btCancel1 = New DevExpress.XtraEditors.SimpleButton()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl2.SuspendLayout()
        Me.SuspendLayout()
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsFind.AlwaysVisible = True
        Me.GridView1.OptionsFind.FindDelay = 500
        Me.GridView1.OptionsFind.FindMode = DevExpress.XtraEditors.FindMode.Always
        Me.GridView1.OptionsFind.ShowCloseButton = False
        Me.GridView1.OptionsFind.ShowFindButton = False
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'GridControl1
        '
        Me.GridControl1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GridControl1.Location = New System.Drawing.Point(12, 75)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(1032, 514)
        Me.GridControl1.TabIndex = 76
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'btSave1
        '
        Me.btSave1.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btSave1.Enabled = False
        Me.btSave1.ImageOptions.Image = CType(resources.GetObject("btSave1.ImageOptions.Image"), System.Drawing.Image)
        Me.btSave1.Location = New System.Drawing.Point(270, 14)
        Me.btSave1.Name = "btSave1"
        Me.btSave1.Size = New System.Drawing.Size(80, 38)
        Me.btSave1.TabIndex = 12
        Me.btSave1.Text = "&Save"
        '
        'btAdd1
        '
        Me.btAdd1.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btAdd1.ImageOptions.Image = CType(resources.GetObject("btAdd1.ImageOptions.Image"), System.Drawing.Image)
        Me.btAdd1.Location = New System.Drawing.Point(12, 14)
        Me.btAdd1.Name = "btAdd1"
        Me.btAdd1.Size = New System.Drawing.Size(80, 38)
        Me.btAdd1.TabIndex = 9
        Me.btAdd1.Text = "Add"
        '
        'btEdit1
        '
        Me.btEdit1.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btEdit1.Enabled = False
        Me.btEdit1.ImageOptions.Image = CType(resources.GetObject("btEdit1.ImageOptions.Image"), System.Drawing.Image)
        Me.btEdit1.Location = New System.Drawing.Point(98, 14)
        Me.btEdit1.Name = "btEdit1"
        Me.btEdit1.Size = New System.Drawing.Size(80, 38)
        Me.btEdit1.TabIndex = 10
        Me.btEdit1.Text = "Edit"
        '
        'btDel1
        '
        Me.btDel1.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btDel1.Enabled = False
        Me.btDel1.ImageOptions.Image = CType(resources.GetObject("btDel1.ImageOptions.Image"), System.Drawing.Image)
        Me.btDel1.Location = New System.Drawing.Point(184, 14)
        Me.btDel1.Name = "btDel1"
        Me.btDel1.Size = New System.Drawing.Size(80, 38)
        Me.btDel1.TabIndex = 11
        Me.btDel1.Text = "Delete"
        '
        'GroupControl2
        '
        Me.GroupControl2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupControl2.Controls.Add(Me.RadioButton2)
        Me.GroupControl2.Controls.Add(Me.RadioButton1)
        Me.GroupControl2.Controls.Add(Me.btChon)
        Me.GroupControl2.Controls.Add(Me.btExit)
        Me.GroupControl2.Controls.Add(Me.btCancel1)
        Me.GroupControl2.Controls.Add(Me.btSave1)
        Me.GroupControl2.Controls.Add(Me.btAdd1)
        Me.GroupControl2.Controls.Add(Me.btEdit1)
        Me.GroupControl2.Controls.Add(Me.btDel1)
        Me.GroupControl2.Location = New System.Drawing.Point(12, 4)
        Me.GroupControl2.Name = "GroupControl2"
        Me.GroupControl2.ShowCaption = False
        Me.GroupControl2.Size = New System.Drawing.Size(1033, 65)
        Me.GroupControl2.TabIndex = 75
        Me.GroupControl2.Text = "GroupControl2"
        '
        'RadioButton2
        '
        Me.RadioButton2.AutoSize = True
        Me.RadioButton2.Location = New System.Drawing.Point(614, 34)
        Me.RadioButton2.Name = "RadioButton2"
        Me.RadioButton2.Size = New System.Drawing.Size(90, 17)
        Me.RadioButton2.TabIndex = 27
        Me.RadioButton2.Text = "RadioButton2"
        Me.RadioButton2.UseVisualStyleBackColor = True
        '
        'RadioButton1
        '
        Me.RadioButton1.AutoSize = True
        Me.RadioButton1.Checked = True
        Me.RadioButton1.Location = New System.Drawing.Point(614, 14)
        Me.RadioButton1.Name = "RadioButton1"
        Me.RadioButton1.Size = New System.Drawing.Size(90, 17)
        Me.RadioButton1.TabIndex = 26
        Me.RadioButton1.TabStop = True
        Me.RadioButton1.Text = "RadioButton1"
        Me.RadioButton1.UseVisualStyleBackColor = True
        '
        'btChon
        '
        Me.btChon.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btChon.ImageOptions.Image = CType(resources.GetObject("btChon.ImageOptions.Image"), System.Drawing.Image)
        Me.btChon.Location = New System.Drawing.Point(528, 14)
        Me.btChon.Name = "btChon"
        Me.btChon.Size = New System.Drawing.Size(80, 38)
        Me.btChon.TabIndex = 15
        Me.btChon.Text = "Select"
        '
        'btExit
        '
        Me.btExit.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btExit.ImageOptions.Image = CType(resources.GetObject("btExit.ImageOptions.Image"), System.Drawing.Image)
        Me.btExit.Location = New System.Drawing.Point(442, 14)
        Me.btExit.Name = "btExit"
        Me.btExit.Size = New System.Drawing.Size(80, 38)
        Me.btExit.TabIndex = 14
        Me.btExit.Text = "Exit"
        '
        'btCancel1
        '
        Me.btCancel1.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btCancel1.Enabled = False
        Me.btCancel1.ImageOptions.Image = CType(resources.GetObject("btCancel1.ImageOptions.Image"), System.Drawing.Image)
        Me.btCancel1.Location = New System.Drawing.Point(356, 14)
        Me.btCancel1.Name = "btCancel1"
        Me.btCancel1.Size = New System.Drawing.Size(80, 38)
        Me.btCancel1.TabIndex = 13
        Me.btCancel1.Text = "Cancel"
        '
        'LabelControl2
        '
        Me.LabelControl2.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.LabelControl2.Appearance.Font = New System.Drawing.Font("Times New Roman", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.LabelControl2.Appearance.ForeColor = System.Drawing.Color.FromArgb(CType(CType(255, Byte), Integer), CType(CType(128, Byte), Integer), CType(CType(0, Byte), Integer))
        Me.LabelControl2.Appearance.Options.UseFont = True
        Me.LabelControl2.Appearance.Options.UseForeColor = True
        Me.LabelControl2.ImeMode = System.Windows.Forms.ImeMode.[On]
        Me.LabelControl2.Location = New System.Drawing.Point(454, 87)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(553, 19)
        Me.LabelControl2.TabIndex = 10
        Me.LabelControl2.Text = "Nếu tên hãng sản xuất chỉ có Tiếng Anh thì ghi ở ô Tiếng Việt, ô Tiếng Anh để trố" &
    "ng"
        '
        'frmHangSanXuat
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1056, 601)
        Me.Controls.Add(Me.LabelControl2)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.GroupControl2)
        Me.MaximizeBox = False
        Me.Name = "frmHangSanXuat"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Quản lý hãng sản xuất"
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GroupControl2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl2.ResumeLayout(False)
        Me.GroupControl2.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents btSave1 As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btAdd1 As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btEdit1 As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btDel1 As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents GroupControl2 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btExit As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btCancel1 As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btChon As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents RadioButton2 As RadioButton
    Friend WithEvents RadioButton1 As RadioButton
End Class
