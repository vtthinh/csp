<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmChuyenPDNB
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
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmChuyenPDNB))
        Me.GridControl1 = New DevExpress.XtraGrid.GridControl()
        Me.GridView1 = New DevExpress.XtraGrid.Views.Grid.GridView()
        Me.TableLayout = New System.Windows.Forms.TableLayoutPanel()
        Me.Gr1 = New DevExpress.XtraEditors.GroupControl()
        Me.lblCombo = New DevExpress.XtraEditors.LabelControl()
        Me.btChuyenPDNB = New DevExpress.XtraEditors.SimpleButton()
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.TableLayout.SuspendLayout()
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
        Me.GridControl1.Size = New System.Drawing.Size(1018, 439)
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
        Me.TableLayout.Controls.Add(Me.Gr1, 0, 0)
        Me.TableLayout.Controls.Add(Me.GridControl1, 0, 2)
        Me.TableLayout.Dock = System.Windows.Forms.DockStyle.Fill
        Me.TableLayout.Location = New System.Drawing.Point(0, 0)
        Me.TableLayout.Name = "TableLayout"
        Me.TableLayout.RowCount = 3
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.RowStyles.Add(New System.Windows.Forms.RowStyle())
        Me.TableLayout.Size = New System.Drawing.Size(1024, 525)
        Me.TableLayout.TabIndex = 3
        '
        'Gr1
        '
        Me.Gr1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.Gr1.Controls.Add(Me.lblCombo)
        Me.Gr1.Controls.Add(Me.btChuyenPDNB)
        Me.Gr1.GroupStyle = DevExpress.Utils.GroupStyle.Light
        Me.Gr1.Location = New System.Drawing.Point(3, 3)
        Me.Gr1.Name = "Gr1"
        Me.Gr1.Size = New System.Drawing.Size(1018, 74)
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
        'btChuyenPDNB
        '
        Me.btChuyenPDNB.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat
        Me.btChuyenPDNB.ImageOptions.Image = CType(resources.GetObject("btChuyenPDNB.ImageOptions.Image"), System.Drawing.Image)
        Me.btChuyenPDNB.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter
        Me.btChuyenPDNB.Location = New System.Drawing.Point(9, 26)
        Me.btChuyenPDNB.Name = "btChuyenPDNB"
        Me.btChuyenPDNB.Size = New System.Drawing.Size(169, 39)
        Me.btChuyenPDNB.TabIndex = 25
        Me.btChuyenPDNB.Text = "Chuyển phê duyệt nội bộ"
        '
        'frmChuyenPDNB
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1024, 525)
        Me.Controls.Add(Me.TableLayout)
        Me.MaximizeBox = False
        Me.Name = "frmChuyenPDNB"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Phê duyệt nội bộ"
        CType(Me.GridControl1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.GridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.TableLayout.ResumeLayout(False)
        CType(Me.Gr1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.Gr1.ResumeLayout(False)
        Me.Gr1.PerformLayout()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents GridControl1 As DevExpress.XtraGrid.GridControl
    Friend WithEvents GridView1 As DevExpress.XtraGrid.Views.Grid.GridView
    Friend WithEvents TableLayout As TableLayoutPanel
    Friend WithEvents Gr1 As DevExpress.XtraEditors.GroupControl
    Friend WithEvents btChuyenPDNB As DevExpress.XtraEditors.SimpleButton
    Friend WithEvents lblCombo As DevExpress.XtraEditors.LabelControl
End Class
