<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmGiaHanXL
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmGiaHanXL))
        Me.LabelControl1 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl2 = New DevExpress.XtraEditors.LabelControl()
        Me.LabelControl3 = New DevExpress.XtraEditors.LabelControl()
        Me.Deadline2 = New DevExpress.XtraEditors.DateEdit()
        Me.Deadline1 = New DevExpress.XtraEditors.DateEdit()
        Me.TxtLyDo = New System.Windows.Forms.RichTextBox()
        Me.LblsoHS = New DevExpress.XtraEditors.LabelControl()
        Me.btGiaHanXL = New DevExpress.XtraEditors.SimpleButton()
        Me.TableLayoutPanel1 = New System.Windows.Forms.TableLayoutPanel()
        Me.GroupDn = New DevExpress.XtraEditors.GroupControl()
        Me.GroupPd = New DevExpress.XtraEditors.GroupControl()
        Me.TxtyKien = New System.Windows.Forms.RichTextBox()
        Me.btPheDuyet = New DevExpress.XtraEditors.SimpleButton()
        Me.BtTuChoi = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.Deadline2.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.Deadline2.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.Deadline1.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.Deadline1.Properties, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.TableLayoutPanel1.SuspendLayout()
        CType(Me.GroupDn, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupDn.SuspendLayout()
        CType(Me.GroupPd, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupPd.SuspendLayout()
        Me.SuspendLayout()
        '
        'LabelControl1
        '
        Me.LabelControl1.Location = New System.Drawing.Point(12, 12)
        Me.LabelControl1.Name = "LabelControl1"
        Me.LabelControl1.Size = New System.Drawing.Size(41, 13)
        Me.LabelControl1.TabIndex = 2
        Me.LabelControl1.Text = "Số hồ sơ"
        '
        'LabelControl2
        '
        Me.LabelControl2.Location = New System.Drawing.Point(12, 42)
        Me.LabelControl2.Name = "LabelControl2"
        Me.LabelControl2.Size = New System.Drawing.Size(84, 13)
        Me.LabelControl2.TabIndex = 3
        Me.LabelControl2.Text = "Hạn xử lý hiện tại"
        '
        'LabelControl3
        '
        Me.LabelControl3.Location = New System.Drawing.Point(208, 42)
        Me.LabelControl3.Name = "LabelControl3"
        Me.LabelControl3.Size = New System.Drawing.Size(57, 13)
        Me.LabelControl3.TabIndex = 4
        Me.LabelControl3.Text = "Gia hạn đến"
        '
        'Deadline2
        '
        Me.Deadline2.EditValue = Nothing
        Me.Deadline2.Location = New System.Drawing.Point(271, 39)
        Me.Deadline2.Name = "Deadline2"
        Me.Deadline2.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.Deadline2.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.Deadline2.Size = New System.Drawing.Size(100, 20)
        Me.Deadline2.TabIndex = 1
        '
        'Deadline1
        '
        Me.Deadline1.EditValue = Nothing
        Me.Deadline1.Enabled = False
        Me.Deadline1.Location = New System.Drawing.Point(102, 39)
        Me.Deadline1.Name = "Deadline1"
        Me.Deadline1.Properties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.Deadline1.Properties.CalendarTimeProperties.Buttons.AddRange(New DevExpress.XtraEditors.Controls.EditorButton() {New DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo)})
        Me.Deadline1.Size = New System.Drawing.Size(100, 20)
        Me.Deadline1.TabIndex = 0
        '
        'TxtLyDo
        '
        Me.TxtLyDo.Location = New System.Drawing.Point(2, 26)
        Me.TxtLyDo.Name = "TxtLyDo"
        Me.TxtLyDo.Size = New System.Drawing.Size(507, 163)
        Me.TxtLyDo.TabIndex = 6
        Me.TxtLyDo.Text = "Đề nghị gia hạn xử lý hồ sơ, lý do:"
        '
        'LblsoHS
        '
        Me.LblsoHS.Location = New System.Drawing.Point(102, 12)
        Me.LblsoHS.Name = "LblsoHS"
        Me.LblsoHS.Size = New System.Drawing.Size(41, 13)
        Me.LblsoHS.TabIndex = 7
        Me.LblsoHS.Text = "Số hồ sơ"
        '
        'btGiaHanXL
        '
        Me.btGiaHanXL.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btGiaHanXL.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.btGiaHanXL.Appearance.Options.UseFont = True
        Me.btGiaHanXL.Appearance.Options.UseForeColor = True
        Me.btGiaHanXL.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btGiaHanXL.ImageOptions.Image = CType(resources.GetObject("btGiaHanXL.ImageOptions.Image"), System.Drawing.Image)
        Me.btGiaHanXL.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btGiaHanXL.Location = New System.Drawing.Point(172, 195)
        Me.btGiaHanXL.Name = "btGiaHanXL"
        Me.btGiaHanXL.Size = New System.Drawing.Size(163, 41)
        Me.btGiaHanXL.TabIndex = 42
        Me.btGiaHanXL.Text = "Đề nghị Gia hạn xử lý"
        '
        'TableLayoutPanel1
        '
        Me.TableLayoutPanel1.ColumnCount = 1
        Me.TableLayoutPanel1.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.TableLayoutPanel1.Controls.Add(Me.GroupPd, 0, 1)
        Me.TableLayoutPanel1.Controls.Add(Me.GroupDn, 0, 0)
        Me.TableLayoutPanel1.Location = New System.Drawing.Point(12, 65)
        Me.TableLayoutPanel1.Name = "TableLayoutPanel1"
        Me.TableLayoutPanel1.RowCount = 2
        Me.TableLayoutPanel1.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 48.26923!))
        Me.TableLayoutPanel1.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 51.73077!))
        Me.TableLayoutPanel1.Size = New System.Drawing.Size(515, 520)
        Me.TableLayoutPanel1.TabIndex = 43
        '
        'GroupDn
        '
        Me.GroupDn.Controls.Add(Me.TxtLyDo)
        Me.GroupDn.Controls.Add(Me.btGiaHanXL)
        Me.GroupDn.Dock = System.Windows.Forms.DockStyle.Fill
        Me.GroupDn.Location = New System.Drawing.Point(3, 3)
        Me.GroupDn.Name = "GroupDn"
        Me.GroupDn.Size = New System.Drawing.Size(509, 244)
        Me.GroupDn.TabIndex = 44
        Me.GroupDn.Text = "Lý do gia hạn"
        '
        'GroupPd
        '
        Me.GroupPd.Controls.Add(Me.BtTuChoi)
        Me.GroupPd.Controls.Add(Me.btPheDuyet)
        Me.GroupPd.Controls.Add(Me.TxtyKien)
        Me.GroupPd.Dock = System.Windows.Forms.DockStyle.Fill
        Me.GroupPd.Location = New System.Drawing.Point(3, 253)
        Me.GroupPd.Name = "GroupPd"
        Me.GroupPd.Size = New System.Drawing.Size(509, 264)
        Me.GroupPd.TabIndex = 45
        Me.GroupPd.Text = "Ý kiến của LĐTT"
        '
        'TxtyKien
        '
        Me.TxtyKien.Location = New System.Drawing.Point(2, 23)
        Me.TxtyKien.Name = "TxtyKien"
        Me.TxtyKien.Size = New System.Drawing.Size(507, 182)
        Me.TxtyKien.TabIndex = 6
        Me.TxtyKien.Text = ""
        '
        'btPheDuyet
        '
        Me.btPheDuyet.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btPheDuyet.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.btPheDuyet.Appearance.Options.UseFont = True
        Me.btPheDuyet.Appearance.Options.UseForeColor = True
        Me.btPheDuyet.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btPheDuyet.ImageOptions.Image = CType(resources.GetObject("SimpleButton1.ImageOptions.Image1"), System.Drawing.Image)
        Me.btPheDuyet.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btPheDuyet.Location = New System.Drawing.Point(256, 211)
        Me.btPheDuyet.Name = "btPheDuyet"
        Me.btPheDuyet.Size = New System.Drawing.Size(163, 41)
        Me.btPheDuyet.TabIndex = 43
        Me.btPheDuyet.Text = "Phê duyệt gia hạn xử lý"
        '
        'BtTuChoi
        '
        Me.BtTuChoi.Appearance.Font = New System.Drawing.Font("Tahoma", 8.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.BtTuChoi.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.BtTuChoi.Appearance.Options.UseFont = True
        Me.BtTuChoi.Appearance.Options.UseForeColor = True
        Me.BtTuChoi.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.BtTuChoi.ImageOptions.Image = CType(resources.GetObject("SimpleButton1.ImageOptions.Image"), System.Drawing.Image)
        Me.BtTuChoi.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.BtTuChoi.Location = New System.Drawing.Point(87, 211)
        Me.BtTuChoi.Name = "BtTuChoi"
        Me.BtTuChoi.Size = New System.Drawing.Size(163, 41)
        Me.BtTuChoi.TabIndex = 44
        Me.BtTuChoi.Text = "Từ chối gia hạn xử lý"
        '
        'frmGiaHanXL
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(539, 598)
        Me.Controls.Add(Me.TableLayoutPanel1)
        Me.Controls.Add(Me.LblsoHS)
        Me.Controls.Add(Me.LabelControl3)
        Me.Controls.Add(Me.LabelControl2)
        Me.Controls.Add(Me.LabelControl1)
        Me.Controls.Add(Me.Deadline2)
        Me.Controls.Add(Me.Deadline1)
        Me.MaximizeBox = False
        Me.Name = "frmGiaHanXL"
        Me.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Gia hạn xử lý hồ sơ"
        CType(Me.Deadline2.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.Deadline2.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.Deadline1.Properties.CalendarTimeProperties, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.Deadline1.Properties, System.ComponentModel.ISupportInitialize).EndInit()
        Me.TableLayoutPanel1.ResumeLayout(False)
        CType(Me.GroupDn, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupDn.ResumeLayout(False)
        CType(Me.GroupPd, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupPd.ResumeLayout(False)
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Deadline1 As DevExpress.XtraEditors.DateEdit
    Friend WithEvents Deadline2 As DevExpress.XtraEditors.DateEdit
    Friend WithEvents LabelControl1 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl2 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents LabelControl3 As DevExpress.XtraEditors.LabelControl
    Friend WithEvents TxtLyDo As RichTextBox
    Friend WithEvents LblsoHS As DevExpress.XtraEditors.LabelControl
    Friend WithEvents btGiaHanXL As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents TableLayoutPanel1 As TableLayoutPanel
    Friend WithEvents GroupPd As DevExpress.XtraEditors.GroupControl
    Friend WithEvents btPheDuyet As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents TxtyKien As RichTextBox
    Friend WithEvents GroupDn As DevExpress.XtraEditors.GroupControl
    Friend WithEvents BtTuChoi As DevExpress.XtraEditors.SimpleButton
End Class
