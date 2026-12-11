<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmCombo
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
        Me.Label4 = New System.Windows.Forms.Label()
        Me.cbHinhThuc = New DevExpress.XtraEditors.ComboBoxEdit()
        Me.BtUpdateCombo = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.cbHinhThuc.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'Label4
        '
        Me.Label4.AutoSize = True
        Me.Label4.Location = New System.Drawing.Point(27, 30)
        Me.Label4.Name = "Label4"
        Me.Label4.Size = New System.Drawing.Size(80, 13)
        Me.Label4.TabIndex = 42
        Me.Label4.Text = "Chọn hình thức"
        '
        'cbHinhThuc
        '
        Me.cbHinhThuc.EditValue = "Không Combo"
        Me.cbHinhThuc.Location = New System.Drawing.Point(113, 27)
        Me.cbHinhThuc.Name = "cbHinhThuc"
        Me.cbHinhThuc.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.cbHinhThuc.Properties.DropDownRows = 10
        Me.cbHinhThuc.Properties.Items.AddRange(New Object() {"Không Combo", "Combo 1 phần", "Combo toàn phần"})
        Me.cbHinhThuc.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor
        Me.cbHinhThuc.Size = New System.Drawing.Size(153, 20)
        Me.cbHinhThuc.TabIndex = 41
        '
        'BtUpdateCombo
        '
        Me.BtUpdateCombo.Appearance.BackColor = System.Drawing.Color.FromArgb(CType(CType(224, Byte), Integer), CType(CType(224, Byte), Integer), CType(CType(224, Byte), Integer))
        Me.BtUpdateCombo.Appearance.Options.UseBackColor = True
        Me.BtUpdateCombo.Location = New System.Drawing.Point(113, 74)
        Me.BtUpdateCombo.Name = "BtUpdateCombo"
        Me.BtUpdateCombo.Size = New System.Drawing.Size(87, 38)
        Me.BtUpdateCombo.TabIndex = 43
        Me.BtUpdateCombo.Text = "Cập nhật"
        '
        'frmCombo
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(298, 140)
        Me.Controls.Add(Me.BtUpdateCombo)
        Me.Controls.Add(Me.Label4)
        Me.Controls.Add(Me.cbHinhThuc)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "frmCombo"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "frmCombo"
        CType(Me.cbHinhThuc.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label4 As Label
    Friend WithEvents cbHinhThuc As DevExpress.XtraEditors.ComboBoxEdit
    Friend WithEvents BtUpdateCombo As DevExpress.XtraEditors.SimpleButton
End Class
