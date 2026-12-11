Imports GemBox.Spreadsheet
Imports GemBox.Spreadsheet.PivotTables

Module modGemboxExcel

    Public Sub ImportExcelToTempTable()
        Application.DoEvents()
        Dim filesave As OpenFileDialog = New OpenFileDialog
        filesave.Filter = "Excel (*.xlsx)|*.xlsx"
        filesave.FileName = $""
        If filesave.ShowDialog = DialogResult.OK Then
            Dim FilePath As String = filesave.FileName
            If FilePath <> "" Then
                Try
                    Dim workbook = New ExcelFile

                    Dim filepaths() As String = Split(FilePath, "\")
                    Dim filename As String = filepaths(filepaths.Length - 1)

                    Dim wb = ExcelFile.Load(FilePath)
                    Dim ws = wb.Worksheets(0)
                    For i As Integer = 0 To wb.Worksheets.Count - 1
                        ws = wb.Worksheets(i)
                        Dim giatri0 As String = $"{ws.Cells(0, 0).Value}".Trim
                        If giatri0 = "Số hồ sơ" Then
                            Exit For
                        End If
                    Next

                    Dim sqlCreateTam As String = $"CREATE TABLE Tam_{macb} ("

                    Dim dencot As Integer = 54 'ws.CalculateMaxUsedColumns - 1
                    For cot As Integer = 0 To dencot
                        Dim giatri As String = $"{ws.Cells(0, cot).Value}".Trim
                        If giatri = "" Then
                            MsgBox($"Cột {cot + 1} không có tiêu đề!", vbInformation)
                            'Exit Sub
                        End If

                        If cot < dencot Then
                            sqlCreateTam += $"`{giatri}` TEXT,"
                        Else
                            sqlCreateTam += $"`{giatri}` TEXT)"
                        End If
                    Next


                    Debug.Print($"{FilePath} - {wb.Worksheets(0).Name} - Số cột: {dencot}")

                    Dim temptable As String = $"Tam_{macb}"

                    Debug.Print($"DROP TABLE IF EXISTS {temptable};{sqlCreateTam};")

                    MyUpdateData($"DROP TABLE IF EXISTS {temptable};{sqlCreateTam};")

                    Dim giatris As String = ""
                    For hang As Integer = 1 To ws.Rows.Count - 1
                        Dim CellA As String = $"{ws.Cells(hang, 0).Value}"
                        If CellA.Length > 5 Then
                            Dim values As String = ""
                            For cot As Integer = 0 To dencot
                                Dim giatri As String = $"{ws.Cells(hang, cot).Value}"
                                If IsDate(giatri) = True Then
                                    Dim dgiatri As Date = Convert.ToDateTime(giatri)
                                    giatri = $"{dgiatri:yyyy-MM-dd}"
                                    'Debug.Print(giatri)
                                End If
                                If cot = 0 Then
                                    If giatri = "" Then
                                        values += $"NULL"
                                    Else
                                        values += $"'{giatri.Replace("'", "''")}'"
                                    End If
                                Else
                                    If giatri = "" Then
                                        values += $",NULL"
                                    Else
                                        values += $",'{giatri.Replace("'", "''")}'"
                                    End If
                                End If
                            Next
                            If giatris = "" Then
                                giatris = "(" + values + ")"
                            Else
                                giatris += ",(" + values + ")"
                            End If
                        End If
                    Next
                    Debug.Print($"INSERT INTO {temptable} VALUES{giatris}")
                    MyUpdateData($"INSERT INTO {temptable} VALUES{giatris}")

                    MsgBox("Nhập dữ liệu từ Excel vào MySql hoàn thành!", vbInformation)
                Catch ex As Exception
                    MsgBox($"Lỗi khi nạp dữ liệu {ex.Message}")
                End Try
            End If
        End If
    End Sub

    Public Sub PivotTable(ByVal workbook As ExcelFile)
        SpreadsheetInfo.SetLicense("E69J-CI8R-K729-J7EZ")
        Dim worksheet1 = workbook.Worksheets.Add("SourceSheet")

        ' Specify sheet formatting.
        worksheet1.Rows(0).Style.Font.Weight = ExcelFont.BoldWeight
        worksheet1.Columns(0).SetWidth(3, LengthUnit.Centimeter)
        worksheet1.Columns(1).SetWidth(3, LengthUnit.Centimeter)
        worksheet1.Columns(2).SetWidth(3, LengthUnit.Centimeter)
        worksheet1.Columns(3).SetWidth(3, LengthUnit.Centimeter)
        worksheet1.Columns(3).Style.NumberFormat = "[$$-409]#,##0.00"

        Dim cells = worksheet1.Cells

        ' Specify header row.
        cells(0, 0).Value = "Departments"
        cells(0, 1).Value = "Names"
        cells(0, 2).Value = "Years of Service"
        cells(0, 3).Value = "Salaries"

        ' Insert random data to sheet.
        Dim random As New Random()
        Dim departments = New String() {"Legal", "Marketing", "Finance", "Planning", "Purchasing"}
        Dim names = New String() {"John Doe", "Fred Nurk", "Hans Meier", "Ivan Horvat"}
        Dim years = New String() {"1-10", "11-20", "21-30", "over 30"}
        For i As Integer = 0 To 100
            cells(i + 1, 0).Value = departments(random.Next(departments.Length))
            cells(i + 1, 1).Value = names(random.Next(names.Length)) + " "c + (i + 1).ToString()
            cells(i + 1, 2).Value = years(random.Next(years.Length))
            cells(i + 1, 3).SetValue(random.Next(10, 101) * 100)
        Next

        ' Create pivot cache from cell range "SourceSheet!A1:D100".
        Dim cache = workbook.PivotCaches.AddWorksheetSource("SourceSheet!A1:D100")

        ' Create new sheet for pivot table.
        Dim worksheet2 = workbook.Worksheets.Add("PivotSheet")

        ' Create pivot table "Company Profile" using the specified pivot cache and add it to the worksheet at the cell location 'A1'.
        Dim table = worksheet2.PivotTables.Add(cache, "Company Profile", "A1")

        ' Aggregate 'Names' values into count value and show it as a percentage of row.
        Dim field = table.DataFields.Add("Names")
        field.Function = PivotFieldCalculationType.Count
        field.ShowDataAs = PivotFieldDisplayFormat.PercentageOfRow
        field.Name = "% of Empl."

        ' Aggregate 'Salaries' values into average value.
        field = table.DataFields.Add("Salaries")
        field.Function = PivotFieldCalculationType.Average
        field.Name = "Avg. Salary"
        field.NumberFormat = "[$$-409]#,##0.00"

        ' Group rows into 'Departments'.
        table.RowFields.Add("Departments")

        ' Group columns first into 'Years of Service' and then into 'Values' (count 'Names' and average 'Salaries').
        table.ColumnFields.Add("Years of Service")
        table.ColumnFields.Add(table.DataPivotField)

        ' Specify the string to be displayed in row and column header.
        table.RowHeaderCaption = "Departments"
        table.ColumnHeaderCaption = "Years of Service"

        ' Do not show grand totals for rows.
        table.RowGrandTotals = False

        ' Set pivot table style.
        table.BuiltInStyle = BuiltInPivotStyleName.PivotStyleMedium10

        workbook.Save("Pivot Tables.xlsx")
    End Sub
End Module
