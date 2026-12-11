<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmPhanQuyenGv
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmPhanQuyenGv))
        Me.cbQuyenGv = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl9 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl6 = New DevExpress.XtraEditors.LabelControl()
        Me.txthoten = New DevExpress.XtraEditors.TextEdit()
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.ckcSendEmail = New DevExpress.XtraEditors.CheckEdit()
        Me.cmdLuu = New DevExpress.XtraEditors.SimpleButton()
        Me.TimerLoad = New System.Windows.Forms.Timer(Me.components)
        Me.cbQuyenPd = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl12 = New DevExpress.XtraEditors.LabelControl()
        Me.lblid = New DevExpress.XtraEditors.LabelControl()
        CType(Me.cbQuyenGv.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.txthoten.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.ckcSendEmail.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbQuyenPd.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'cbQuyenGv
        '
        Me.cbQuyenGv.Location = New System.Drawing.Point(258, 12)
        Me.cbQuyenGv.Name = "cbQuyenGv"
        Me.cbQuyenGv.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbQuyenGv.Properties.Items.AddRange(New Object() {"True", "False"})
        Me.cbQuyenGv.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbQuyenGv.Size = New System.Drawing.Size(51, 20)
        Me.cbQuyenGv.TabIndex = 20
        '
        'LabelControl9
        '
        Me.LabelControl9.Location = New System.Drawing.Point(175, 15)
        Me.LabelControl9.Name = "LabelControl9"
        Me.LabelControl9.Size = New System.Drawing.Size(77, 13)
        Me.LabelControl9.TabIndex = 19
        Me.LabelControl9.Text = "Quyền giao việc"
        '
        'LabelControl6
        '
        Me.LabelControl6.Location = New System.Drawing.Point(15, 15)
        Me.LabelControl6.Name = "LabelControl6"
        Me.LabelControl6.Size = New System.Drawing.Size(47, 13)
        Me.LabelControl6.TabIndex = 18
        Me.LabelControl6.Text = "Họ và tên"
        '
        'txthoten
        '
        Me.txthoten.Enabled = False
        Me.txthoten.EnterMoveNextControl = True
        Me.txthoten.Location = New System.Drawing.Point(68, 12)
        Me.txthoten.Name = "txthoten"
        Me.txthoten.Size = New System.Drawing.Size(101, 20)
        Me.txthoten.TabIndex = 17
        '
        'GridControl1
        '
        Me.GridControl1.Location = New System.Drawing.Point(15, 75)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(441, 214)
        Me.GridControl1.TabIndex = 21
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'ckcSendEmail
        '
        Me.ckcSendEmail.Location = New System.Drawing.Point(15, 43)
        Me.ckcSendEmail.Name = "ckcSendEmail"
        Me.ckcSendEmail.Properties.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.ckcSendEmail.Properties.Appearance.Options.UseForeColor = True
        Me.ckcSendEmail.Properties.Caption = "Đồng thời gửi email cho người được trao/thu hồi quyền"
        Me.ckcSendEmail.Size = New System.Drawing.Size(288, 20)
        Me.ckcSendEmail.TabIndex = 22
        '
        'cmdLuu
        '
        Me.cmdLuu.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.cmdLuu.ImageOptions.Image = CType(resources.GetObject("cmdLuu.ImageOptions.Image"), System.Drawing.Image)
        Me.cmdLuu.Location = New System.Drawing.Point(320, 38)
        Me.cmdLuu.Name = "cmdLuu"
        Me.cmdLuu.Size = New System.Drawing.Size(136, 29)
        Me.cmdLuu.TabIndex = 23
        Me.cmdLuu.Text = "Cập nhật quyền"
        '
        'TimerLoad
        '
        Me.TimerLoad.Enabled = True
        '
        'cbQuyenPd
        '
        Me.cbQuyenPd.Location = New System.Drawing.Point(405, 12)
        Me.cbQuyenPd.Name = "cbQuyenPd"
        Me.cbQuyenPd.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbQuyenPd.Properties.Items.AddRange(New Object() {"True", "False"})
        Me.cbQuyenPd.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbQuyenPd.Size = New System.Drawing.Size(51, 20)
        Me.cbQuyenPd.TabIndex = 31
        '
        'LabelControl12
        '
        Me.LabelControl12.Location = New System.Drawing.Point(315, 15)
        Me.LabelControl12.Name = "LabelControl12"
        Me.LabelControl12.Size = New System.Drawing.Size(84, 13)
        Me.LabelControl12.TabIndex = 30
        Me.LabelControl12.Text = "Quyền phê duyệt"
        '
        'lblid
        '
        Me.lblid.Location = New System.Drawing.Point(68, 156)
        Me.lblid.Name = "lblid"
        Me.lblid.Size = New System.Drawing.Size(47, 13)
        Me.lblid.TabIndex = 32
        Me.lblid.Text = "Họ và tên"
        '
        'frmPhanQuyenGv
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(473, 310)
        Me.Controls.Add(Me.cbQuyenPd)
        Me.Controls.Add(Me.LabelControl12)
        Me.Controls.Add(Me.cmdLuu)
        Me.Controls.Add(Me.ckcSendEmail)
        Me.Controls.Add(Me.GridControl1)
        Me.Controls.Add(Me.cbQuyenGv)
        Me.Controls.Add(Me.LabelControl9)
        Me.Controls.Add(Me.LabelControl6)
        Me.Controls.Add(Me.txthoten)
        Me.Controls.Add(Me.lblid)
        Me.MaximizeBox = False
        Me.Name = "frmPhanQuyenGv"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Phân quyền"
        CType(Me.cbQuyenGv.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.txthoten.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.ckcSendEmail.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbQuyenPd.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents cbQuyenGv As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl9 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl6 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txthoten As DevExpress.XtraEditors.TextEdit
    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents ckcSendEmail As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents cmdLuu As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents TimerLoad As Timer
    Friend WithEvents cbQuyenPd As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl12 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblid As DevExpress.XtraEditors.LabelControl
End Class
