Public Class modNumber2Text

    Public Shared Function NumberToWords(ByVal number As Integer) As String
        If number = 0 Then
            Return "zero"
        End If

        If number < 0 Then
            Return "minus " & NumberToWords(Math.Abs(number))
        End If

        Dim words As String = ""

        Dim unitsMap() As String = {"zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine",
                                "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen",
                                "seventeen", "eighteen", "nineteen"}
        Dim tensMap() As String = {"zero", "ten", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"}

        If (number \ 1000000) > 0 Then
            words &= NumberToWords(number \ 1000000) & " million "
            number = number Mod 1000000
        End If

        If (number \ 1000) > 0 Then
            words &= NumberToWords(number \ 1000) & " thousand "
            number = number Mod 1000
        End If

        If (number \ 100) > 0 Then
            words &= NumberToWords(number \ 100) & " hundred "
            number = number Mod 100
        End If

        If number > 0 Then
            If words <> "" Then words &= "and "

            If number < 20 Then
                words &= unitsMap(number)
            Else
                words &= tensMap(number \ 10)
                If (number Mod 10) > 0 Then
                    words &= "-" & unitsMap(number Mod 10)
                End If
            End If
        End If

        Return words.Trim()
    End Function

    Public Shared Function TienBangChu(ByVal sSoTien As String) As String
        Dim DonVi() As String = {"", "nghìn ", "triệu ", "tỷ ", "nghìn ", "triệu "}
        Dim so As String
        Dim chuoi As String = ""
        Dim temp As String
        Dim id As Integer

        If IsNumeric(sSoTien) = False Or sSoTien = "0" Then
            Return "0"
        Else
            Do While (Not sSoTien.Equals(""))
                If sSoTien.Length <> 0 Then
                    so = getNum(sSoTien)
                    sSoTien = Left(sSoTien, sSoTien.Length - so.Length)
                    temp = setNum(so)
                    so = temp
                    If Not so.Equals("") Then
                        temp += DonVi(id)
                        chuoi = temp + chuoi
                    End If
                    id += 1
                End If
            Loop
            temp = UCase(Left(chuoi, 1))
            Return temp & Right(chuoi, Len(chuoi) - 1)
        End If

    End Function

    Private Shared Function getNum(ByVal sSoTien As String) As String
        Dim so As String

        If sSoTien.Length >= 3 Then
            so = Right(sSoTien, 3)
        Else
            so = Right(sSoTien, sSoTien.Length)
        End If
        Return so
    End Function

    Private Shared Function setNum(ByVal sSoTien As String) As String
        Dim chuoi As String = ""
        Dim flag0 As Boolean
        Dim flag1 As Boolean
        Dim temp As String

        temp = sSoTien
        Dim kyso() As String = {"không ", "một ", "hai ", "ba ", "bốn ", "năm ", "sáu ", "bảy ", "tám ", "chín "}
        'Xet hang tram
        If sSoTien.Length = 3 Then
            If Not (Double.Parse(Left(sSoTien, 1)) = 0 And Double.Parse(Left(Right(sSoTien, 2), 1)) = 0 And Double.Parse(Right(sSoTien, 1)) = 0) Then
                chuoi = kyso(Integer.Parse(Left(sSoTien, 1))) + "trăm "
            End If
            sSoTien = Right(sSoTien, 2)
        End If
        'Xet hang chuc
        If sSoTien.Length = 2 Then
            If Double.Parse(Left(sSoTien, 1)) = 0 Then
                If Double.Parse(Right(sSoTien, 1)) <> 0 Then
                    chuoi += "linh "
                End If
                flag0 = True
            Else
                If Double.Parse(Left(sSoTien, 1)) = 1 Then
                    chuoi += "mười "
                Else
                    chuoi = chuoi + kyso(Integer.Parse(Left(sSoTien, 1))) + "mươi "
                    flag1 = True
                End If
            End If
            sSoTien = Right(sSoTien, 1)
        End If
        'Xet hang don vi
        If Double.Parse(Right(sSoTien, 1)) <> 0 Then
            If Double.Parse(Left(sSoTien, 1)) = 5 And Not flag0 Then
                If temp.Length = 1 Then
                    chuoi += "năm "
                Else
                    chuoi += "lăm "
                End If
            Else
                If Double.Parse(Left(sSoTien, 1)) = 1 And Not (Not flag1 Or flag0) And chuoi <> "" Then
                    chuoi += "mốt "
                Else
                    chuoi = chuoi + kyso(Integer.Parse(Left(sSoTien, 1))) + ""
                End If
            End If
        Else
        End If
        Return chuoi
    End Function
End Class
