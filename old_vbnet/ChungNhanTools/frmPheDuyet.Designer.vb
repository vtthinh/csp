<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmPheDuyet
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmPheDuyet))
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.Gr2 = New DevExpress.XtraEditors.GroupControl()
        Me.lblTenSp = New DevExpress.XtraEditors.LabelControl()
        Me.lblSoHs = New DevExpress.XtraEditors.LabelControl()
        Me.btPheDuyet = New DevExpress.XtraEditors.SimpleButton()
        Me.btReject = New DevExpress.XtraEditors.SimpleButton()
        Me.TableLayout = New System.Windows.Forms.TableLayoutPanel()
        Me.Gr1 = New DevExpress.XtraEditors.GroupControl()
        Me.txtLyDo = New System.Windows.Forms.RichTextBox()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.Gr2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.Gr2.SuspendLayout()
        Me.TableLayout.SuspendLayout()
        CType(Me.Gr1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.Gr1.SuspendLayout()
        Me.SuspendLayout()
        '
        'GridControl1
        '
        Me.GridControl1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.GridControl1.Location = New System.Drawing.Point(3, 3)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(1173, 457)
        Me.GridControl1.TabIndex = 0
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'Gr2
        '
        Me.Gr2.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.Gr2.Controls.Add(Me.lblTenSp)
        Me.Gr2.Controls.Add(Me.lblSoHs)
        Me.Gr2.Controls.Add(Me.btPheDuyet)
        Me.Gr2.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.Gr2.Location = New System.Drawing.Point(3, 466)
        Me.Gr2.Name = "Gr2"
        Me.Gr2.Size = New System.Drawing.Size(1173, 72)
        Me.Gr2.TabIndex = 2
        '
        'lblTenSp
        '
        Me.lblTenSp.Appearance.Font = New System.Drawing.Font("Tahoma", 9.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTenSp.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.lblTenSp.Appearance.Options.UseFont = True
        Me.lblTenSp.Appearance.Options.UseForeColor = True
        Me.lblTenSp.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None
        Me.lblTenSp.Location = New System.Drawing.Point(9, 45)
        Me.lblTenSp.Name = "lblTenSp"
        Me.lblTenSp.Size = New System.Drawing.Size(953, 16)
        Me.lblTenSp.TabIndex = 26
        Me.lblTenSp.Text = "Tên Sp"
        '
        'lblSoHs
        '
        Me.lblSoHs.Appearance.Font = New System.Drawing.Font("Tahoma", 9.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblSoHs.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.lblSoHs.Appearance.Options.UseFont = True
        Me.lblSoHs.Appearance.Options.UseForeColor = True
        Me.lblSoHs.Location = New System.Drawing.Point(9, 23)
        Me.lblSoHs.Name = "lblSoHs"
        Me.lblSoHs.Size = New System.Drawing.Size(55, 16)
        Me.lblSoHs.TabIndex = 25
        Me.lblSoHs.Text = "Số hồ sơ"
        '
        'btPheDuyet
        '
        Me.btPheDuyet.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btPheDuyet.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btPheDuyet.ImageOptions.Image = CType(resources.GetObject("btPheDuyet.ImageOptions.Image"), System.Drawing.Image)
        Me.btPheDuyet.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btPheDuyet.Location = New System.Drawing.Point(1010, 23)
        Me.btPheDuyet.Name = "btPheDuyet"
        Me.btPheDuyet.Size = New System.Drawing.Size(148, 39)
        Me.btPheDuyet.TabIndex = 24
        Me.btPheDuyet.Text = "Nhất trí, cấp số"
        '
        'btReject
        '
        Me.btReject.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btReject.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btReject.ImageOptions.Image = CType(resources.GetObject("btReject.ImageOptions.Image"), System.Drawing.Image)
        Me.btReject.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btReject.Location = New System.Drawing.Point(1010, 26)
        Me.btReject.Name = "btReject"
        Me.btReject.Size = New System.Drawing.Size(148, 39)
        Me.btReject.TabIndex = 23
        Me.btReject.Text = "Trả lại Người xử lý"
        '
        'TableLayout
        '
        Me.TableLayout.ColumnCount = 1
        Me.TableLayout.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.TableLayout.Controls.Add(Me.Gr2, 0, 1)
        Me.TableLayout.Controls.Add(Me.GridControl1, 0, 0)
        Me.TableLayout.Controls.Add(Me.Gr1, 0, 2)
        Me.TableLayout.Dock = System.Windows.Forms.DockStyle.Fill
        Me.TableLayout.Location = New System.Drawing.Point(0, 0)
        Me.TableLayout.Name = "TableLayout"
        Me.TableLayout.RowCount = 3
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.Size = New System.Drawing.Size(1179, 743)
        Me.TableLayout.TabIndex = 3
        '
        'Gr1
        '
        Me.Gr1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.Gr1.Controls.Add(Me.txtLyDo)
        Me.Gr1.Controls.Add(Me.btReject)
        Me.Gr1.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.Gr1.Location = New System.Drawing.Point(3, 544)
        Me.Gr1.Name = "Gr1"
        Me.Gr1.Size = New System.Drawing.Size(1173, 199)
        Me.Gr1.TabIndex = 3
        '
        'txtLyDo
        '
        Me.txtLyDo.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.txtLyDo.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        Me.txtLyDo.Location = New System.Drawing.Point(9, 26)
        Me.txtLyDo.Name = "txtLyDo"
        Me.txtLyDo.Size = New System.Drawing.Size(995, 161)
        Me.txtLyDo.TabIndex = 26
        Me.txtLyDo.Text = "Không nhất trí, đề nghị sửa lại các lỗi sau:"
        '
        'frmPheDuyet
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1179, 743)
        Me.Controls.Add(Me.TableLayout)
        Me.MaximizeBox = False
        Me.Name = "frmPheDuyet"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Cấp số GCN và số TBP"
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.Gr2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.Gr2.ResumeLayout(False)
        Me.Gr2.PerformLayout()
        Me.TableLayout.ResumeLayout(False)
        CType(Me.Gr1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.Gr1.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents Gr2 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents TableLayout As TableLayoutPanel
    Friend WithEvents Gr1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents btReject As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents btPheDuyet As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents txtLyDo As RichTextBox
    Friend WithEvents lblTenSp As DevExpress.XtraEditors.LabelControl
    Friend WithEvents lblSoHs As DevExpress.XtraEditors.LabelControl
End Class
