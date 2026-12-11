<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmEmail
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmEmail))
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl4 = New DevExpress.XtraEditors.LabelControl()
        Me.txtEmail = New DevExpress.XtraEditors.TextEdit()
        Me.txtPassword = New DevExpress.XtraEditors.TextEdit()
        Me.btSave = New System.Windows.Forms.Button()
        Me.CheckEdit1 = New DevExpress.XtraEditors.CheckEdit()
        Me.LabelControl5 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl6 = New DevExpress.XtraEditors.LabelControl()
        Me.cbEmailTo = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.cbEmailCc = New DevExpress.XtraEditors.ComboBoxEdit()
        CType(Me.txtEmail.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.txtPassword.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.CheckEdit1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbEmailTo.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.cbEmailCc.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(13, 12)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(407, 13)
        Me.LabelControl1.TabIndex = 0
        Me.LabelControl1.Text = "Email được lưu trên cloud, theo hồ sơ cán bộ, còn mật khẩu chỉ được lưu tại máy l" &
    "ocal"
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(13, 129)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(109, 13)
        Me.LabelControl2.TabIndex = 1
        Me.LabelControl2.Text = "Email người gửi (VNTA)"
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(13, 155)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(98, 13)
        Me.LabelControl3.TabIndex = 2
        Me.LabelControl3.Text = "Mật khẩu đăng nhập"
        '
        'LabelControl4
        '
        Me.LabelControl4.Location = New System.Drawing.Point(12, 31)
        Me.LabelControl4.Name = "LabelControl4"
        Me.LabelControl4.Size = New System.Drawing.Size(361, 13)
        Me.LabelControl4.TabIndex = 3
        Me.LabelControl4.Text = "Nếu mật khẩu để trống thì sẽ sử dụng email vtthinh.vnta@gmail.com để gửi"
        '
        'txtEmail
        '
        Me.txtEmail.Location = New System.Drawing.Point(128, 126)
        Me.txtEmail.Name = "txtEmail"
        Me.txtEmail.Size = New System.Drawing.Size(293, 20)
        Me.txtEmail.TabIndex = 4
        '
        'txtPassword
        '
        Me.txtPassword.Location = New System.Drawing.Point(128, 152)
        Me.txtPassword.Name = "txtPassword"
        Me.txtPassword.Properties.PasswordChar = Global.Microsoft.VisualBasic.ChrW(42)
        Me.txtPassword.Size = New System.Drawing.Size(293, 20)
        Me.txtPassword.TabIndex = 5
        '
        'btSave
        '
        Me.btSave.Location = New System.Drawing.Point(128, 220)
        Me.btSave.Name = "btSave"
        Me.btSave.Size = New System.Drawing.Size(201, 45)
        Me.btSave.TabIndex = 6
        Me.btSave.Text = "Lưu"
        Me.btSave.UseVisualStyleBackColor = True
        '
        'CheckEdit1
        '
        Me.CheckEdit1.Location = New System.Drawing.Point(128, 178)
        Me.CheckEdit1.Name = "CheckEdit1"
        Me.CheckEdit1.Properties.Caption = "Hiển thị mật khẩu"
        Me.CheckEdit1.Size = New System.Drawing.Size(137, 20)
        Me.CheckEdit1.TabIndex = 7
        '
        'LabelControl5
        '
        Me.LabelControl5.Location = New System.Drawing.Point(13, 65)
        Me.LabelControl5.Name = "LabelControl5"
        Me.LabelControl5.Size = New System.Drawing.Size(104, 13)
        Me.LabelControl5.TabIndex = 8
        Me.LabelControl5.Text = "Email người nhận (To)"
        '
        'LabelControl6
        '
        Me.LabelControl6.Location = New System.Drawing.Point(13, 94)
        Me.LabelControl6.Name = "LabelControl6"
        Me.LabelControl6.Size = New System.Drawing.Size(106, 13)
        Me.LabelControl6.TabIndex = 9
        Me.LabelControl6.Text = "Email người nhận (CC)"
        '
        'cbEmailTo
        '
        Me.cbEmailTo.Location = New System.Drawing.Point(128, 62)
        Me.cbEmailTo.Name = "cbEmailTo"
        Me.cbEmailTo.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbEmailTo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbEmailTo.Size = New System.Drawing.Size(293, 20)
        Me.cbEmailTo.TabIndex = 10
        '
        'cbEmailCc
        '
        Me.cbEmailCc.Location = New System.Drawing.Point(128, 91)
        Me.cbEmailCc.Name = "cbEmailCc"
        Me.cbEmailCc.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbEmailCc.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbEmailCc.Size = New System.Drawing.Size(293, 20)
        Me.cbEmailCc.TabIndex = 11
        '
        'frmEmail
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(432, 289)
        Me.Controls.Add(Me.cbEmailCc)
        Me.Controls.Add(Me.cbEmailTo)
        Me.Controls.Add(Me.LabelControl6)
        Me.Controls.Add(Me.LabelControl5)
        Me.Controls.Add(Me.CheckEdit1)
        Me.Controls.Add(Me.btSave)
        Me.Controls.Add(Me.txtPassword)
        Me.Controls.Add(Me.txtEmail)
        Me.Controls.Add(Me.LabelControl4)
        Me.Controls.Add(Me.LabelControl3)
        Me.Controls.Add(Me.LabelControl2)
        Me.Controls.Add(Me.LabelControl1)
        Me.IconOptions.LargeImage = CType(resources.GetObject("frmEmail.IconOptions.LargeImage"), System.Drawing.Image)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmEmail"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Email và mật khẩu dùng để gửi email"
        CType(Me.txtEmail.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.txtPassword.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.CheckEdit1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbEmailTo.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.cbEmailCc.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl4 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents txtEmail As DevExpress.XtraEditors.TextEdit
    Friend WithEvents txtPassword As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btSave As Button
    Friend WithEvents CheckEdit1 As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents LabelControl5 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl6 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents cbEmailTo As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents cbEmailCc As DevExpress.XtraEditors.ComboBoxEdit
End Class
