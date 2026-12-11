Imports System.Text.RegularExpressions
Imports System.Globalization
Module ModCheckNgayThang
    Public Function KiemTraChuoiNgayMySQL(input As String, ByRef thongBaoLoi As String) As Boolean
        If String.IsNullOrWhiteSpace(input) Then
            Return True ' Cho phép để trống nếu cột không bắt buộc
        End If

        ' Tách chuỗi theo #*
        Dim dateParts = input.Split(New String() {"#*"}, StringSplitOptions.None)
        Dim patternMySQL As String = "yyyy-MM-dd"

        For idx As Integer = 0 To dateParts.Length - 1
            ' Làm sạch ký tự điều khiển ẩn và khoảng trắng hai đầu
            Dim item As String = Regex.Replace(dateParts(idx).Trim(), "\p{Cf}", "")

            ' 1. Kiểm tra mục rỗng do gõ thừa #* (ví dụ: 2026-08-31#*)
            If String.IsNullOrEmpty(item) Then
                thongBaoLoi = $"Mục ngày thứ {idx + 1} bị trống hoặc thừa ký tự phân cách '#*'."
                Return False
            End If

            ' 2. Bắt buộc đúng chuẩn yyyy-MM-dd và phải là ngày có thực (chặn cả ngày ảo như 2026-02-30)
            Dim dt As DateTime
            Dim hopLe As Boolean = DateTime.TryParseExact(
                item,
                patternMySQL,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                dt
            )

            If Not hopLe Then
                thongBaoLoi = $"Mục thứ {idx + 1} ('{item}') không đúng chuẩn MySQL!" & vbCrLf &
                              $"Vui lòng nhập đúng định dạng: yyyy-MM-dd (Ví dụ: 2026-08-31 hoặc 2026-08-31#*2026-09-14)."
                Return False
            End If
        Next

        Return True
    End Function
End Module
