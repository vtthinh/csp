<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmChangeAdmin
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
        Me.cbCanbo = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.ckcDongy = New DevExpress.XtraEditors.CheckEdit()
        Me.btTraoQuyenAdmin = New System.Windows.Forms.Button()
        CType(Me.cbCanbo.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.ckcDongy.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'cbCanbo
        '
        Me.cbCanbo.Location = New System.Drawing.Point(12, 42)
        Me.cbCanbo.Name = "cbCanbo"
        Me.cbCanbo.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbCanbo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbCanbo.Size = New System.Drawing.Size(306, 20)
        Me.cbCanbo.TabIndex = 0
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(12, 23)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(160, 13)
        Me.LabelControl1.TabIndex = 1
        Me.LabelControl1.Text = "Chọn người thừa kế quyền Admin"
        '
        'ckcDongy
        '
        Me.ckcDongy.Location = New System.Drawing.Point(12, 68)
        Me.ckcDongy.Name = "ckcDongy"
        Me.ckcDongy.Properties.Caption = "Tôi xác nhận trao quyền Admin cho người tôi đã chọn ở trên"
        Me.ckcDongy.Size = New System.Drawing.Size(315, 20)
        Me.ckcDongy.TabIndex = 2
        '
        'btTraoQuyenAdmin
        '
        Me.btTraoQuyenAdmin.Location = New System.Drawing.Point(107, 106)
        Me.btTraoQuyenAdmin.Name = "btTraoQuyenAdmin"
        Me.btTraoQuyenAdmin.Size = New System.Drawing.Size(117, 35)
        Me.btTraoQuyenAdmin.TabIndex = 3
        Me.btTraoQuyenAdmin.Text = "Trao quyền Admin"
        Me.btTraoQuyenAdmin.UseVisualStyleBackColor = True
        '
        'frmChangeAdmin
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(330, 171)
        Me.Controls.Add(Me.btTraoQuyenAdmin)
        Me.Controls.Add(Me.ckcDongy)
        Me.Controls.Add(Me.LabelControl1)
        Me.Controls.Add(Me.cbCanbo)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmChangeAdmin"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Từ bỏ và trao quyền Admin"
        CType(Me.cbCanbo.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.ckcDongy.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents cbCanbo As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents ckcDongy As DevExpress.XtraEditors.CheckEdit
    Friend WithEvents btTraoQuyenAdmin As Button
End Class
