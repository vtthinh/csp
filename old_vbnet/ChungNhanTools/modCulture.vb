Imports System.Globalization
Imports System.Threading

Module modCulture

    ' Gọi ở Form_Load hoặc Sub Main
    Public Sub ApplyVietnamCulture()
        Dim viVN As New CultureInfo("vi-VN")
        Thread.CurrentThread.CurrentCulture = viVN
        Thread.CurrentThread.CurrentUICulture = viVN
    End Sub

End Module
