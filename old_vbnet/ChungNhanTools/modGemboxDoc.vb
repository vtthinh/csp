Imports GemBox.Document
Imports GemBox.Document.Tables
Imports System.IO

Module modGemboxDoc
    Public DocxFilePath As String

    Public document As DocumentModel
    Public section As Section

    Public Sub ApplyItalicBetweenMarkers()
        Dim startMarker As String = "*en*"
        Dim endMarker As String = "*en#"

        For Each element In document.GetChildElements(True, ElementType.Paragraph)
            Dim paragraph = DirectCast(element, Paragraph)

            For i As Integer = 0 To paragraph.Inlines.Count - 1
                Dim run = TryCast(paragraph.Inlines(i), Run)
                If run Is Nothing Then Continue For

                Dim text = run.Text
                If text.Contains(startMarker) AndAlso text.Contains(endMarker) Then
                    Dim parts As New List(Of Inline)
                    Dim currentIndex As Integer = 0

                    While currentIndex < text.Length
                        Dim startIndex = text.IndexOf(startMarker, currentIndex)
                        If startIndex = -1 Then
                            Dim remain = text.Substring(currentIndex)
                            If remain <> "" Then
                                Dim runRemain As New Run(document, remain)
                                runRemain.CharacterFormat = run.CharacterFormat.Clone()
                                parts.Add(runRemain)
                            End If
                            Exit While
                        End If

                        If startIndex > currentIndex Then
                            Dim before = text.Substring(currentIndex, startIndex - currentIndex)
                            Dim runBefore As New Run(document, before)
                            runBefore.CharacterFormat = run.CharacterFormat.Clone()
                            parts.Add(runBefore)
                        End If

                        Dim endIndex = text.IndexOf(endMarker, startIndex + startMarker.Length)
                        If endIndex = -1 Then
                            Dim remain = text.Substring(startIndex)
                            Dim runRemain As New Run(document, remain)
                            runRemain.CharacterFormat = run.CharacterFormat.Clone()
                            parts.Add(runRemain)
                            Exit While
                        End If

                        Dim target = text.Substring(startIndex + startMarker.Length,
                                                endIndex - (startIndex + startMarker.Length))
                        If target <> "" Then
                            Dim runItalic As New Run(document, target)
                            runItalic.CharacterFormat = run.CharacterFormat.Clone()
                            runItalic.CharacterFormat.Italic = True
                            parts.Add(runItalic)
                        End If

                        currentIndex = endIndex + endMarker.Length
                    End While

                    ' Thay run cũ bằng các run mới
                    paragraph.Inlines.RemoveAt(i)
                    For j As Integer = 0 To parts.Count - 1
                        paragraph.Inlines.Insert(i + j, parts(j))
                    Next
                    i += parts.Count - 1
                End If
            Next
        Next
    End Sub

    Public Sub DelSharp(Optional ByVal ChuaCuoi As String = "TQC - T12345678")
        For Each tb As TextBox In document.GetChildElements(True).OfType(Of TextBox)().ToList()
            If tb.Content.ToString().Contains(ChuaCuoi) Then
                Dim p As Paragraph = CType(tb.Parent, Paragraph)
                p.Inlines.Remove(tb)
            End If
        Next
    End Sub

    Public Sub DelDongTrongNoidung(ByVal noidung As String)
        For Each p As Paragraph In document.GetChildElements(True).OfType(Of Paragraph)().ToList()
            If p.Content.ToString().Contains(noidung) Then
                CType(p.Parent, Section).Blocks.Remove(p)
            End If
        Next
    End Sub

    Public Sub DelDongTrongBang(ByVal noidung As String)
        For Each row As TableRow In document.GetChildElements(True).OfType(Of TableRow)().ToList()
            If row.Content.ToString().Contains(noidung) Then
                CType(row.Parent, Table).Rows.Remove(row)
            End If
        Next
    End Sub

    Public Sub AddOneCell(ByVal row As TableRow, ByVal content As String, Optional ByVal rSpan As Integer = 1, Optional ByVal cSpan As Integer = 1,
                      Optional ByVal CellFormatVerticalAlignmentCenter As Boolean = True,
                          Optional HorizontalAlignment As HorizontalAlignment = HorizontalAlignment.Justify,
                          Optional ByVal indam As Boolean = False, Optional ByVal fontSize As Double = 11.5)

        ' Tạo cell mới và thêm vào row
        Dim cell As New TableCell(document) With {.RowSpan = rSpan, .ColumnSpan = cSpan}
        row.Cells.Add(cell)

        ' Tách chuỗi theo newline (\r\n hoặc \n) thành từng phần
        Dim parts() As String = content.Split({vbCrLf, vbLf}, StringSplitOptions.None)

        For Each part In parts
            Dim paragraph As New Paragraph(document)

            ' Căn Paragraph
            If HorizontalAlignment <> HorizontalAlignment.Justify Then
                paragraph.ParagraphFormat.Alignment = HorizontalAlignment
            Else
                If IsNumeric(part) Then
                    paragraph.ParagraphFormat.Alignment = HorizontalAlignment.Right
                Else
                    paragraph.ParagraphFormat.Alignment = HorizontalAlignment
                End If
            End If

            ' Buffer để gom ký tự bình thường
            Dim buffer As String = String.Empty

            For Each c As Char In part
                Select Case c
                    Case CType(vbTab, Char)
                        ' Thêm Run trước nếu có buffer
                        If buffer <> String.Empty Then
                            Dim run As New Run(document, buffer)
                            run.CharacterFormat.FontName = "Times New Roman"
                            run.CharacterFormat.Size = fontSize
                            run.CharacterFormat.Bold = indam
                            paragraph.Inlines.Add(run)
                            buffer = String.Empty
                        End If
                        paragraph.Inlines.Add(New SpecialCharacter(document, SpecialCharacterType.Tab))
                    Case Else
                        buffer &= c
                End Select
            Next

            ' Thêm Run cuối cùng nếu còn ký tự trong buffer
            If buffer <> String.Empty Then
                Dim run As New Run(document, buffer)
                run.CharacterFormat.FontName = "Times New Roman"
                run.CharacterFormat.Size = fontSize
                run.CharacterFormat.Bold = indam
                paragraph.Inlines.Add(run)
            End If

            paragraph.ParagraphFormat.SpaceBefore = 5
            paragraph.ParagraphFormat.SpaceAfter = 5
            paragraph.ParagraphFormat.LineSpacing = 1.2
            ' Thêm Paragraph vào cell
            cell.Blocks.Add(paragraph)
        Next

        ' Căn giữa theo chiều dọc nếu cần
        If CellFormatVerticalAlignmentCenter Then
            cell.CellFormat.VerticalAlignment = VerticalAlignment.Center
        End If
    End Sub

    Public Sub AddOneCell2(ByVal row As TableRow,
                      ByVal content As String,
                      Optional ByVal rSpan As Integer = 1,
                      Optional ByVal cSpan As Integer = 1,
                      Optional ByVal CellFormatVerticalAlignmentCenter As Boolean = True)

        Dim cell As New TableCell(row.Document) With {.RowSpan = rSpan, .ColumnSpan = cSpan}
        row.Cells.Add(cell)

        Dim lines() As String = content.Split({vbCrLf, vbLf}, StringSplitOptions.None)
        Dim numberCounter As Integer = 1

        For i As Integer = 0 To lines.Length - 1
            Dim line As String = lines(i).Trim()
            If line = String.Empty Then Continue For

            ' Tạo Paragraph
            Dim paragraph As New GemBox.Document.Paragraph(row.Document, line)

            ' Thụt lề
            If i = 0 OrElse IsNumeric(line.Substring(0, 1)) Then
                paragraph.ParagraphFormat.LeftIndentation = 0
            Else
                paragraph.ParagraphFormat.LeftIndentation = 11.5
            End If

            ' Căn lề justify và khoảng cách
            paragraph.ParagraphFormat.Alignment = GemBox.Document.HorizontalAlignment.Justify
            paragraph.ParagraphFormat.SpaceBefore = 5
            paragraph.ParagraphFormat.SpaceAfter = 5

            ' Font chữ cho các Inline
            For Each inline As GemBox.Document.Inline In paragraph.Inlines
                If TypeOf inline Is GemBox.Document.Run Then
                    Dim run As GemBox.Document.Run = DirectCast(inline, GemBox.Document.Run)
                    run.CharacterFormat.FontName = "Times New Roman"
                    run.CharacterFormat.Size = 11.5
                End If
            Next

            ' Thêm Paragraph vào cell
            cell.Blocks.Add(paragraph)
        Next

        ' Căn dọc cell nếu cần
        If CellFormatVerticalAlignmentCenter Then
            cell.CellFormat.VerticalAlignment = GemBox.Document.VerticalAlignment.Center
        End If
    End Sub

    Public Sub ReplaceFooterImage(inputDoc As String, outputDoc As String, newImagePath As String)
        ' Gán license (thay bằng key của bạn nếu có)
        ' ComponentInfo.SetLicense("FREE-LIMITED-KEY")
        ComponentInfo.SetLicense("DRHD-DZQG-RCBC-GT0I")
        ' Load tài liệu
        Dim document = DocumentModel.Load(inputDoc)

        ' Duyệt tất cả sections và tất cả headers/footers
        For Each section As Section In document.Sections
            For Each hf As HeaderFooter In section.HeadersFooters
                ' Lấy tất cả phần tử Picture trong header/footer (đệ quy)
                Dim pictureElements = hf.GetChildElements(True, ElementType.Picture)

                For Each elem As Element In pictureElements
                    Dim pic As Picture = TryCast(elem, Picture)
                    If pic IsNot Nothing Then
                        ' --- Cách 1: Thay tất cả ảnh trong footer ---
                        pic.PictureStream = New MemoryStream(File.ReadAllBytes(newImagePath))

                        ' --- Hoặc: chỉ thay ảnh theo AltText (nếu bạn muốn chỉ định từng ảnh) ---
                        'If String.Equals(pic.AlternativeText, "LogoCty", StringComparison.OrdinalIgnoreCase) Then
                        '    pic.PictureStream = New MemoryStream(File.ReadAllBytes(newImagePath))
                        'End If

                        ' (Tuỳ bạn có muốn đổi kích thước lại)
                        ' pic.Layout.Size = New Size(100, 50) ' nếu cần (đơn vị là point)
                    End If
                Next
            Next
        Next

        ' Lưu tài liệu mới
        document.Save(outputDoc)
    End Sub

    Public Function CleanInvalidXmlChars(text As String) As String
        If String.IsNullOrEmpty(text) Then Return ""

        Dim sb As New System.Text.StringBuilder()

        For Each ch As Char In text
            Dim code As Integer = AscW(ch)

            If System.Xml.XmlConvert.IsXmlChar(ch) Then
                sb.Append(ch)
            End If
        Next

        Return sb.ToString()
    End Function

End Module
