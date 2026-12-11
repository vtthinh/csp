Imports Microsoft.Win32
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Module modDateTimeFormat

    '=============================
    ' HÀM 1: Đọc định dạng ngày hiện tại
    '=============================
    Private Function GetCurrentDateFormat() As String
        Try
            Using key As RegistryKey = Registry.CurrentUser.OpenSubKey("Control Panel\International", writable:=False)
                Return key.GetValue("sShortDate", "").ToString()
            End Using
        Catch
            Return ""
        End Try
    End Function

    '=============================
    ' HÀM 2: Đọc định dạng thời gian hiện tại
    '=============================
    Private Function GetCurrentTimeFormat() As String
        Try
            Using key As RegistryKey = Registry.CurrentUser.OpenSubKey("Control Panel\International", writable:=False)
                Return key.GetValue("sShortTime", "").ToString()
            End Using
        Catch
            Return ""
        End Try
    End Function

    '=============================
    ' HÀM 3: Thiết lập định dạng ngày & giờ
    '=============================
    Private Sub SetSystemDateTimeFormat()
        Try
            Using key As RegistryKey = Registry.CurrentUser.OpenSubKey("Control Panel\International", writable:=True)
                ' Ngày tháng
                key.SetValue("sShortDate", "dd/MM/yyyy")
                key.SetValue("sLongDate", "dddd, dd MMMM yyyy")

                ' Giờ 24h
                key.SetValue("sShortTime", "HH:mm")
                key.SetValue("sTimeFormat", "HH:mm:ss")
            End Using
        Catch ex As Exception
            MessageBox.Show("❌ Lỗi khi ghi Registry: " & ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    '=============================
    ' HÀM 4: Gửi tín hiệu cập nhật hệ thống
    '=============================
    <DllImport("user32.dll", SetLastError:=True, CharSet:=CharSet.Auto)>
    Private Function SendMessageTimeout(
        hWnd As IntPtr,
        Msg As UInteger,
        wParam As IntPtr,
        lParam As String,
        fuFlags As UInteger,
        uTimeout As UInteger,
        ByRef lpdwResult As IntPtr) As IntPtr
    End Function

    Private Const HWND_BROADCAST As Integer = &HFFFF
    Private Const WM_SETTINGCHANGE As UInteger = &H1A
    Private Const SMTO_ABORTIFHUNG As UInteger = &H2

    Private Sub ApplySystemDateTimeFormatChange()
        Dim result As IntPtr = IntPtr.Zero
        SendMessageTimeout(
            CType(HWND_BROADCAST, IntPtr),
            WM_SETTINGCHANGE,
            IntPtr.Zero,
            "Intl",
            SMTO_ABORTIFHUNG,
            1000,
            result)
    End Sub

    '=============================
    ' HÀM 5: Kiểm tra rồi mới đổi
    '=============================
    Public Sub EnsureDateTimeFormat()
        Dim curDateFmt As String = GetCurrentDateFormat().Trim().ToLower()
        Dim curTimeFmt As String = GetCurrentTimeFormat().Trim().ToLower()

        Dim needChange As Boolean = False

        If curDateFmt <> "dd/mm/yyyy" Then needChange = True
        If Not curTimeFmt.Contains("hh") OrElse curTimeFmt.Contains("tt") Then needChange = True

        If Not needChange Then
            Exit Sub
        End If

        ' Đổi lại nếu chưa đúng
        SetSystemDateTimeFormat()
        ApplySystemDateTimeFormatChange()

        MessageBox.Show("Đã cập nhật định dạng ngày tháng là 'dd/MM/yyyy' và 24h (HH:mm:ss) thành công!", "Hoàn tất", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

End Module
