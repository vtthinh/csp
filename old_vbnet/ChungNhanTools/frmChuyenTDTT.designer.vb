<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmChuyenTDTT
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmChuyenTDTT))
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.TableLayout = New System.Windows.Forms.TableLayoutPanel()
        Me.GroupControl1 = New DevExpress.XtraEditors.GroupControl()
        Me.txtLyDo = New System.Windows.Forms.RichTextBox()
        Me.btReject = New DevExpress.XtraEditors.SimpleButton()
        Me.Gr1 = New DevExpress.XtraEditors.GroupControl()
        Me.lblCombo = New DevExpress.XtraEditors.LabelControl()
        Me.btChuyenTDTT = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.TableLayout.SuspendLayout()
        CType(Me.GroupControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.GroupControl1.SuspendLayout()
        CType(Me.Gr1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.Gr1.SuspendLayout()
        Me.SuspendLayout()
        '
        'GridControl1
        '
        Me.GridControl1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.GridControl1.Location = New System.Drawing.Point(3, 83)
        Me.GridControl1.MainView = Me.GridView1
        Me.GridControl1.Name = "GridControl1"
        Me.GridControl1.Size = New System.Drawing.Size(936, 381)
        Me.GridControl1.TabIndex = 0
        Me.GridControl1.ViewCollection.AddRange(New DevExpress.XtraGrid.Views.Base.BaseView() {Me.GridView1})
        '
        'GridView1
        '
        Me.GridView1.GridControl = Me.GridControl1
        Me.GridView1.Name = "GridView1"
        Me.GridView1.OptionsView.ShowGroupPanel = False
        '
        'TableLayout
        '
        Me.TableLayout.ColumnCount = 1
        Me.TableLayout.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.TableLayout.Controls.Add(Me.GroupControl1, 0, 3)
        Me.TableLayout.Controls.Add(Me.Gr1, 0, 0)
        Me.TableLayout.Controls.Add(Me.GridControl1, 0, 2)
        Me.TableLayout.Dock = System.Windows.Forms.DockStyle.Fill
        Me.TableLayout.Location = New System.Drawing.Point(0, 0)
        Me.TableLayout.Name = "TableLayout"
        Me.TableLayout.RowCount = 4
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 20.0!))
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 20.0!))
        Me.TableLayout.Size = New System.Drawing.Size(942, 668)
        Me.TableLayout.TabIndex = 3
        '
        'GroupControl1
        '
        Me.GroupControl1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupControl1.Controls.Add(Me.txtLyDo)
        Me.GroupControl1.Controls.Add(Me.btReject)
        Me.GroupControl1.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.GroupControl1.Location = New System.Drawing.Point(3, 470)
        Me.GroupControl1.Name = "GroupControl1"
        Me.GroupControl1.Size = New System.Drawing.Size(936, 195)
        Me.GroupControl1.TabIndex = 4
        '
        'txtLyDo
        '
        Me.txtLyDo.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.txtLyDo.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        Me.txtLyDo.Location = New System.Drawing.Point(9, 26)
        Me.txtLyDo.Name = "txtLyDo"
        Me.txtLyDo.Size = New System.Drawing.Size(758, 161)
        Me.txtLyDo.TabIndex = 26
        Me.txtLyDo.Text = "Không phê duyệt, đề nghị sửa lại các lỗi sau:" & Global.Microsoft.VisualBasic.ChrW(10) & "- "
        '
        'btReject
        '
        Me.btReject.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btReject.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btReject.ImageOptions.Image = CType(resources.GetObject("btReject.ImageOptions.Image"), System.Drawing.Image)
        Me.btReject.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btReject.Location = New System.Drawing.Point(773, 26)
        Me.btReject.Name = "btReject"
        Me.btReject.Size = New System.Drawing.Size(148, 39)
        Me.btReject.TabIndex = 23
        Me.btReject.Text = "Trả lại Người xử lý"
        '
        'Gr1
        '
        Me.Gr1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.Gr1.Controls.Add(Me.lblCombo)
        Me.Gr1.Controls.Add(Me.btChuyenTDTT)
        Me.Gr1.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.Gr1.Location = New System.Drawing.Point(3, 3)
        Me.Gr1.Name = "Gr1"
        Me.Gr1.Size = New System.Drawing.Size(936, 74)
        Me.Gr1.TabIndex = 3
        '
        'lblCombo
        '
        Me.lblCombo.Appearance.Font = New System.Drawing.Font("Tahoma", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblCombo.Appearance.ForeColor = System.Drawing.Color.Blue
        Me.lblCombo.Appearance.Options.UseFont = True
        Me.lblCombo.Appearance.Options.UseForeColor = True
        Me.lblCombo.Location = New System.Drawing.Point(200, 35)
        Me.lblCombo.Name = "lblCombo"
        Me.lblCombo.Size = New System.Drawing.Size(7, 19)
        Me.lblCombo.TabIndex = 27
        Me.lblCombo.Text = "-"
        '
        'btChuyenTDTT
        '
        Me.btChuyenTDTT.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btChuyenTDTT.ImageOptions.Image = CType(resources.GetObject("btChuyenTDTT.ImageOptions.Image"), System.Drawing.Image)
        Me.btChuyenTDTT.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btChuyenTDTT.Location = New System.Drawing.Point(9, 26)
        Me.btChuyenTDTT.Name = "btChuyenTDTT"
        Me.btChuyenTDTT.Size = New System.Drawing.Size(185, 39)
        Me.btChuyenTDTT.TabIndex = 25
        Me.btChuyenTDTT.Text = "Chuyển thẩm định tập trung"
        '
        'frmChuyenTDTT
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(942, 668)
        Me.Controls.Add(Me.TableLayout)
        Me.MaximizeBox = False
        Me.Name = "frmChuyenTDTT"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Phê duyệt nội bộ"
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.TableLayout.ResumeLayout(False)
        CType(Me.GroupControl1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.GroupControl1.ResumeLayout(False)
        CType(Me.Gr1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.Gr1.ResumeLayout(False)
        Me.Gr1.PerformLayout()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents TableLayout As TableLayoutPanel
    Friend WithEvents Gr1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents btChuyenTDTT As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblCombo As DevExpress.XtraEditors.LabelControl
    Friend WithEvents GroupControl1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents txtLyDo As RichTextBox
    Friend WithEvents btReject As DevExpress.XtraEditors.SimpleButton
End Class
