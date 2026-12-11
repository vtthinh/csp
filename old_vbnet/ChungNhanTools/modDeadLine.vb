Module modDeadLine
    Public Function IsWorkDay(d As DateTime, holidays As HashSet(Of Date)) As Boolean
        If d.DayOfWeek = DayOfWeek.Saturday OrElse d.DayOfWeek = DayOfWeek.Sunday Then
            Return False
        End If

        If holidays.Contains(d.Date) Then
            Return False
        End If

        Return True
    End Function

    Public Function CalculateDeadline(receiveDate As Date, workDays As Integer, holidays As HashSet(Of Date)) As Date

        Dim d As Date = receiveDate
        Dim count As Integer = 0

        While count < workDays
            d = d.AddDays(1)

            If IsWorkDay(d, holidays) Then
                count += 1
            End If
        End While

        Return d

    End Function

    Public Function DeadLineCal(ByVal TuNgay As Date) As Date
        Dim holidays As New HashSet(Of Date)

        Dim dt As DataTable = MyLoadDataTable("SELECT ngayletet FROM tblletet WHERE YEAR(ngayletet) >= YEAR(NOW())")

        For Each row As DataRow In dt.Rows
            If Not IsDBNull(row("ngayletet")) Then
                holidays.Add(Convert.ToDateTime(row("ngayletet")))
            End If
        Next
        Dim songay As Integer
        Dim receiveDate As Date = TuNgay
        Select Case phuongthuc
            Case "1"
                songay = 7
            Case "3"
                songay = 5
            Case "5", "7"
                songay = 15
        End Select
        Dim deadline As Date = CalculateDeadline(receiveDate, songay, holidays)

        Return deadline
    End Function
End Module
