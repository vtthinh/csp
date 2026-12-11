<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmChangePass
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
        Me.txtPass0 = New DevExpress.XtraEditors.TextEdit()
        Me.txtPass1 = New DevExpress.XtraEditors.TextEdit()
        Me.txtPass2 = New DevExpress.XtraEditors.TextEdit()
        Me.btChangePass = New System.Windows.Forms.Button()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl4 = New DevExpress.XtraEditors.LabelControl()
        Me.lblEmail = New DevExpress.XtraEditors.LabelControl()
        Me.lblTb = New DevExpress.XtraEditors.LabelControl()
        CType(Me.txtPass0.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.txtPass1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.txtPass2.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'txtPass0
        '
        Me.txtPass0.EnterMoveNextControl = True
        Me.txtPass0.Location = New System.Drawing.Point(147, 53)
        Me.txtPass0.Name = "txtPass0"
        Me.txtPass0.Properties.PasswordChar = Global.Microsoft.VisualBasic.ChrW(42)
        Me.txtPass0.Size = New System.Drawing.Size(167, 20)
        Me.txtPass0.TabIndex = 0
        '
        'txtPass1
        '
        Me.txtPass1.EnterMoveNextControl = True
        Me.txtPass1.Location = New System.Drawing.Point(147, 79)
        Me.txtPass1.Name = "txtPass1"
        Me.txtPass1.Properties.PasswordChar = Global.Microsoft.VisualBasic.ChrW(42)
        Me.txtPass1.Size = New System.Drawing.Size(167, 20)
        Me.txtPass1.TabIndex = 1
        '
        'txtPass2
        '
        Me.txtPass2.EnterMoveNextControl = True
        Me.txtPass2.Location = New System.Drawing.Point(147, 105)
        Me.txtPass2.Name = "txtPass2"
        Me.txtPass2.Properties.PasswordChar = Global.Microsoft.VisualBasic.ChrW(42)
        Me.txtPass2.Size = New System.Drawing.Size(167, 20)
        Me.txtPass2.TabIndex = 2
        '
        'btChangePass
        '
        Me.btChangePass.Location = New System.Drawing.Point(147, 141)
        Me.btChangePass.Name = "btChangePass"
        Me.btChangePass.Size = New System.Drawing.Size(167, 38)
        Me.btChangePass.TabIndex = 3
        Me.btChangePass.Text = "Thay đổi mật khẩu"
        Me.btChangePass.UseVisualStyleBackColor = True
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(34, 56)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(82, 13)
        Me.LabelControl1.TabIndex = 4
        Me.LabelControl1.Text = "Mật khẩu hiện tại"
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(34, 82)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(63, 13)
        Me.LabelControl2.TabIndex = 5
        Me.LabelControl2.Text = "Mật khẩu mới"
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(34, 108)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(104, 13)
        Me.LabelControl3.TabIndex = 6
        Me.LabelControl3.Text = "Nhập lại mật khẩu mới"
        '
        'LabelControl4
        '
        Me.LabelControl4.Location = New System.Drawing.Point(34, 22)
        Me.LabelControl4.Name = "LabelControl4"
        Me.LabelControl4.Size = New System.Drawing.Size(108, 13)
        Me.LabelControl4.TabIndex = 7
        Me.LabelControl4.Text = "Thay đổi mật khẩu cho"
        '
        'lblEmail
        '
        Me.lblEmail.Appearance.Font = New System.Drawing.Font("Tahoma", 9.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblEmail.Appearance.Options.UseFont = True
        Me.lblEmail.Location = New System.Drawing.Point(147, 22)
        Me.lblEmail.Name = "lblEmail"
        Me.lblEmail.Size = New System.Drawing.Size(6, 16)
        Me.lblEmail.TabIndex = 8
        Me.lblEmail.Text = "-"
        '
        'lblTb
        '
        Me.lblTb.Appearance.Font = New System.Drawing.Font("Tahoma", 9.75!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTb.Appearance.ForeColor = System.Drawing.Color.Red
        Me.lblTb.Appearance.Options.UseFont = True
        Me.lblTb.Appearance.Options.UseForeColor = True
        Me.lblTb.Location = New System.Drawing.Point(12, 195)
        Me.lblTb.Name = "lblTb"
        Me.lblTb.Size = New System.Drawing.Size(128, 16)
        Me.lblTb.TabIndex = 9
        Me.lblTb.Text = "Nhập lại mật khẩu mới"
        '
        'frmChangePass
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(444, 225)
        Me.Controls.Add(Me.lblTb)
        Me.Controls.Add(Me.lblEmail)
        Me.Controls.Add(Me.LabelControl4)
        Me.Controls.Add(Me.LabelControl3)
        Me.Controls.Add(Me.LabelControl2)
        Me.Controls.Add(Me.LabelControl1)
        Me.Controls.Add(Me.btChangePass)
        Me.Controls.Add(Me.txtPass2)
        Me.Controls.Add(Me.txtPass1)
        Me.Controls.Add(Me.txtPass0)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmChangePass"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Thay đổi mật khẩu"
        CType(Me.txtPass0.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.txtPass1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.txtPass2.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents txtPass0 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents txtPass1 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents txtPass2 As DevExpress.XtraEditors.TextEdit
    Friend WithEvents btChangePass As Button
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl4 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblEmail As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblTb As DevExpress.XtraEditors.LabelControl
End Class
