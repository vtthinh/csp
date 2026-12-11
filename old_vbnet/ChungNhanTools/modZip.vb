Imports System.IO
Imports System.IO.Compression

Module modZip
    Public Sub UnZip1(ByVal SourceZipPath As String, ByVal DestinationFolderPath As String)
        If Directory.Exists(DestinationFolderPath) Then
            Directory.Delete(DestinationFolderPath, True)
        End If

        Directory.CreateDirectory(DestinationFolderPath)
        IO.Compression.ZipFile.ExtractToDirectory(SourceZipPath, DestinationFolderPath)
    End Sub

    Public Sub UnZip2(ByVal SourceZipPath As String, ByVal DestinationFolderPath As String)
        Using archive = ZipFile.OpenRead(SourceZipPath)
            For Each entry In archive.Entries
                Dim fileName = Path.Combine(DestinationFolderPath, entry.FullName)
                Dim folder = Path.GetDirectoryName(fileName)
                If Directory.Exists(folder) = False Then
                    Directory.CreateDirectory(folder)
                End If
                If String.IsNullOrEmpty(entry.Name) = False Then
                    entry.ExtractToFile(fileName, True)
                End If
            Next
        End Using
    End Sub
End Module
