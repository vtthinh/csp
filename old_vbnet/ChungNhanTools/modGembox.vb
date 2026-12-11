Imports GemBox.Pdf

Module modGembox

    Public Function replacewithcrlf(ByVal noidung As String, ByVal old As String, Optional ByVal moi As String = "") As String
        If moi = "" Then
            noidung = noidung.Replace(old, vbCrLf + old)
        Else
            noidung = noidung.Replace(old, vbCrLf + moi)
        End If
        Return noidung
    End Function
End Module
