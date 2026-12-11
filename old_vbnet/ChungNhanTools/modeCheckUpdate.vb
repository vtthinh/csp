Module modeCheckUpdate
    Public NeedUpdate As Boolean = False
    Public LoginSuccess As Boolean = False
    Public RootFolder As String = "C:\CNHQ"
    Public tempGcn As String = $"{RootFolder}\temps\gcn.docx"
    Public tempPt1 As String = $"{RootFolder}\temps\pt1.docx"
    Public tempPt5 As String = $"{RootFolder}\temps\pt5.docx"
    Public tempPt7 As String = $"{RootFolder}\temps\pt7.docx"
    Public temptbp As String = $"{RootFolder}\temps\tbp.docx"
    Public tempBm1 As String = $"{RootFolder}\temps\BM01.docx"
    Public tempBm4 As String = $"{RootFolder}\temps\BM04.docx"
    Public tempBg1 As String = $"{RootFolder}\temps\bg.docx"
    Public DaHienThiThongBaoNewVersion As Boolean = False

    Public Async Sub CheckVersion(Optional ByVal thongbao As Boolean = False, Optional ByVal ConfirmUpdate As Boolean = False)
        If DaHienThiThongBaoNewVersion = False Then
            DaHienThiThongBaoNewVersion = True
            CheckDLL()
            Try
                Dim phienban As String = MyGetOneValue($"SELECT version FROM version_tn WHERE version > {Application.ProductVersion}").ToString
                If phienban <> "" Then
                    If ConfirmUpdate = True Then
                        If MsgBox("Có phiên bản mới, bạn có cập nhật ngay không?", vbYesNo) = vbNo Then
                            DaHienThiThongBaoNewVersion = False
                            Exit Sub
                        Else
                            DaHienThiThongBaoNewVersion = True
                        End If
                    End If
                    Dim sql As String = $"SELECT link FROM version_tn WHERE version > {Application.ProductVersion}"
                    Dim dtupdate As DataTable = Await MyLoadDataTableAsync(sql)
                    If IsNothing(dtupdate) = False Then
                        If dtupdate.Rows.Count > 0 Then
                            CreateFolder($"{Application.StartupPath}\NewUpdate")
                            Dim iTQC As Byte() = CType(dtupdate.Rows(0).Item("link"), Byte())
                            Dim TempFilePath As String = $"{Application.StartupPath}\NewUpdate\ChungNhanTools.exe"
                            NeedUpdate = SaveFileFromBytes(TempFilePath, iTQC)
                            frmMain.Close()
                        End If
                    Else
                        MsgBox(loi, vbInformation)
                    End If
                Else
                    If thongbao = True Then
                        MsgBox("Bạn đang dùng phiên bản mới nhất!", vbInformation, "Cập nhật phiên bản")
                    End If
                    NeedUpdate = False
                End If
            Catch ex As Exception
                MsgBox("Kiểm tra phiên bản bị lỗi: " + ex.Message, vbInformation)
            End Try
        End If
    End Sub

    Public Sub CheckDLL()
        Try
            Dim dlljson As String = $"{Application.StartupPath}\Newtonsoft.Json.dll"
            Dim dllhttp As String = $"{Application.StartupPath}\System.Net.Http.dll"
            Dim pdfViewer As String = $"{Application.StartupPath}\DevExpress.XtraPdfViewer.v21.2.dll"
            Dim dllRich As String = $"{Application.StartupPath}\DevExpress.XtraRichEdit.v21.2.dll"

            If FileExists(dlljson) = False Or FileExists(dllhttp) = False Or FileExists(pdfViewer) = False Or FileExists(dllRich) = False Then
                Dim sql As String = $"SELECT dlljson,dllhttp,dllPdfViewer,dllRich FROM version_tn"
                Dim dtupdate As DataTable = MyLoadDataTable(sql)
                If IsNothing(dtupdate) = False Then
                    If dtupdate.Rows.Count > 0 Then
                        If FileExists(dlljson) = False Then
                            DLTemp(dtupdate.Rows(0).Item("dlljson"), dlljson)
                        End If
                        If FileExists(dllhttp) = False Then
                            DLTemp(dtupdate.Rows(0).Item("dllhttp"), dllhttp)
                        End If
                        If FileExists(pdfViewer) = False Then
                            DLTemp(dtupdate.Rows(0).Item("dllPdfViewer"), pdfViewer)
                        End If
                        If FileExists(dllRich) = False Then
                            Debug.Print(dllRich + " không tồn tại")
                            DLTemp(dtupdate.Rows(0).Item("dllRich"), dllRich)
                        End If
                    End If
                    My.Settings.version = Convert.ToDouble(Application.ProductVersion)
                Else
                    MsgBox(loi, vbInformation)
                End If
            End If
        Catch ex As Exception
            MsgBox("Kiểm tra DLL bị lỗi: " + ex.Message, vbInformation)
        End Try
    End Sub

    Public Sub CheckTemps()
        Dim tempsFolder As String = $"{RootFolder}\temps"
        CreateFolder(tempsFolder)

        Dim dtupdate As DataTable = MyLoadDataTable("SELECT temps FROM tblmau")
        If IsNothing(dtupdate) = False Then
            If dtupdate.Rows.Count > 0 Then
                If DLTemp(dtupdate.Rows(0).Item("temps"), temps) = True Then
                    UnZip2(temps, tempsFolder)
                End If
            End If
        Else
            MsgBox(loi, vbInformation)
        End If
    End Sub

    Public Function DLTemp(ByVal fieldByte As Object, ByVal SaveToFilePath As String) As Boolean
        Dim temp As Byte() = CType(fieldByte, Byte())
        Dim b As Boolean = False
        If temp.Length > 0 Then
            b = SaveFileFromBytes(SaveToFilePath, temp)
        End If
        Return b
    End Function
End Module
