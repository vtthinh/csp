Imports System
Imports System.Security.Cryptography
Imports System.Text

Module modQRCode

    ' ============== HÀM MÃ HÓA ==============
    Public Function GenerateQRUrl(certificateNumber As String) As String
        Try
            Dim encrypted As String = EncryptAESWithSalt(certificateNumber, "tqc_K2p9x#mL5vN8qR4hJ7wD3sA6yE9nB2cF5jM8")
            Dim urlSafe As String = encrypted.Replace("+"c, "-"c).Replace("/"c, "_"c).TrimEnd("="c)
            Return "https://data-cnhq.tqc.gov.vn/?q=" & urlSafe
        Catch ex As Exception
            Return "ERROR: " & ex.Message
        End Try
    End Function

    ''' <summary>
    ''' Mã hóa AES tương thích với CryptoJS (OpenSSL format với Salt)
    ''' Format output: "Salted__" + salt (8 bytes) + encrypted data
    ''' </summary>
    Private Function EncryptAESWithSalt(plainText As String, password As String) As String
        ' Tạo random salt 8 bytes (giống CryptoJS)
        Dim salt(7) As Byte
        Dim rng As New RNGCryptoServiceProvider()
        rng.GetBytes(salt)

        ' Derive key và IV từ password + salt (giống CryptoJS EVP_BytesToKey)
        Dim keyAndIV As Byte() = EVP_BytesToKey(password, salt, 32, 16)
        Dim key(31) As Byte
        Dim iv(15) As Byte
        Array.Copy(keyAndIV, 0, key, 0, 32)
        Array.Copy(keyAndIV, 32, iv, 0, 16)

        ' Mã hóa plaintext
        Dim aesAlg As Aes = Aes.Create()
        Try
            aesAlg.Key = key
            aesAlg.IV = iv
            aesAlg.Mode = CipherMode.CBC
            aesAlg.Padding = PaddingMode.PKCS7

            Dim encryptor As ICryptoTransform = aesAlg.CreateEncryptor()
            Try
                Dim inputBytes As Byte() = Encoding.UTF8.GetBytes(plainText)
                Dim encryptedBytes As Byte() = encryptor.TransformFinalBlock(inputBytes, 0, inputBytes.Length)

                ' Tạo output theo CryptoJS format:
                ' "Salted__" (8 bytes) + salt (8 bytes) + encrypted data
                Dim saltedHeader As Byte() = Encoding.ASCII.GetBytes("Salted__")
                Dim result As New List(Of Byte)()
                result.AddRange(saltedHeader)  ' 8 bytes: "Salted__"
                result.AddRange(salt)          ' 8 bytes: random salt
                result.AddRange(encryptedBytes) ' encrypted data

                ' Convert to Base64
                Return Convert.ToBase64String(result.ToArray())
            Finally
                If encryptor IsNot Nothing Then encryptor.Dispose()
            End Try
        Finally
            If aesAlg IsNot Nothing Then aesAlg.Dispose()
        End Try
    End Function

    ''' <summary>
    ''' EVP_BytesToKey - tương thích với CryptoJS/OpenSSL
    ''' Derive key và IV từ password và salt sử dụng MD5
    ''' </summary>
    Private Function EVP_BytesToKey(password As String, salt As Byte(), keySize As Integer, ivSize As Integer) As Byte()
        Dim passwordBytes As Byte() = Encoding.UTF8.GetBytes(password)
        Dim result(keySize + ivSize - 1) As Byte
        Dim previousHash As Byte() = Nothing
        Dim offset As Integer = 0

        Dim md5Alg As MD5 = MD5.Create()
        Try
            While offset < result.Length
                Dim data As New List(Of Byte)()

                ' Nếu có hash trước đó, thêm vào
                If previousHash IsNot Nothing Then
                    data.AddRange(previousHash)
                End If

                ' Thêm password
                data.AddRange(passwordBytes)

                ' Thêm salt (quan trọng cho tương thích CryptoJS!)
                If salt IsNot Nothing AndAlso salt.Length > 0 Then
                    data.AddRange(salt)
                End If

                ' Hash với MD5
                previousHash = md5Alg.ComputeHash(data.ToArray())

                ' Copy vào result
                Dim bytesToCopy As Integer = Math.Min(previousHash.Length, result.Length - offset)
                Array.Copy(previousHash, 0, result, offset, bytesToCopy)
                offset += bytesToCopy
            End While
        Finally
            If md5Alg IsNot Nothing Then md5Alg.Dispose()
        End Try

        Return result
    End Function

End Module
