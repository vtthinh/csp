<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmLogin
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmLogin))
        Me.cbusername = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.btlogin = New System.Windows.Forms.Button()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.txtpassword = New DevExpress.XtraEditors.TextEdit()
        Me.ckcSavePass = New DevExpress.XtraEditors.CheckEdit()
        Me.lblLoi = New System.Windows.Forms.Label()
        CType(Me.cbusername.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.txtpassword.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.ckcSavePass.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'cbusername
        '
        Me.cbusername.EnterMoveNextControl = True
        Me.cbusername.Location = New System.Drawing.Point(97, 16)
        Me.cbusername.Name = "cbusername"
        Me.cbusername.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbusername.Properties.DropDownRows = 10
        Me.cbusername.Properties.Sorted = True
        Me.cbusername.Size = New System.Drawing.Size(261, 20)
        Me.cbusername.TabIndex = 0
        '
        'btlogin
        '
        Me.btlogin.Location = New System.Drawing.Point(97, 121)
        Me.btlogin.Name = "btlogin"
        Me.btlogin.Size = New System.Drawing.Size(182, 39)
        Me.btlogin.TabIndex = 2
        Me.btlogin.Text = "Đăng nhập"
        Me.btlogin.UseVisualStyleBackColor = True
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(12, 19)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(79, 13)
        Me.Label1.TabIndex = 2
        Me.Label1.Text = "Tên đăng nhập"
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(12, 55)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(51, 13)
        Me.Label2.TabIndex = 3
        Me.Label2.Text = "Mật khẩu"
        '
        'txtpassword
        '
        Me.txtpassword.Location = New System.Drawing.Point(97, 52)
        Me.txtpassword.Name = "txtpassword"
        Me.txtpassword.Properties.PasswordChar = Global.Microsoft.VisualBasic.ChrW(42)
        Me.txtpassword.Size = New System.Drawing.Size(261, 20)
        Me.txtpassword.TabIndex = 1
        '
        'ckcSavePass
        '
        Me.ckcSavePass.Location = New System.Drawing.Point(97, 88)
        Me.ckcSavePass.Name = "ckcSavePass"
        Me.ckcSavePass.Properties.Caption = "Lưu mật khẩu (Không nên nếu là máy dùng chung)"
        Me.ckcSavePass.Size = New System.Drawing.Size(265, 20)
        Me.ckcSavePass.TabIndex = 4
        '
        'lblLoi
        '
        Me.lblLoi.ForeColor = System.Drawing.Color.Red
        Me.lblLoi.Location = New System.Drawing.Point(15, 165)
        Me.lblLoi.Name = "lblLoi"
        Me.lblLoi.Size = New System.Drawing.Size(347, 22)
        Me.lblLoi.TabIndex = 5
        Me.lblLoi.Text = "-"
        Me.lblLoi.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        '
        'frmLogin
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(374, 196)
        Me.Controls.Add(Me.lblLoi)
        Me.Controls.Add(Me.ckcSavePass)
        Me.Controls.Add(Me.txtpassword)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.btlogin)
        Me.Controls.Add(Me.cbusername)
        Me.IconOptions.LargeImage = CType(resources.GetObject("frmLogin.IconOptions.LargeImage"), System.Drawing.Image)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmLogin"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Đăng nhập vào hệ thống"
        CType(Me.cbusername.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.txtpassword.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.ckcSavePass.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents cbusername As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents btlogin As Button
    Friend WithEvents Label1 As Label
    Friend WithEvents Label2 As Label
    Friend WithEvents txtpassword As DevExpress.XtraEditors.TextEdit
    Friend WithEvents ckcSavePass As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents lblLoi As Label
End Class
