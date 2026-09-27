using System.Security.Cryptography;
using System.Text;

namespace Dentrooper360SyncService.Cryptography;

public sealed class TripleDesCipher : ITripleDesCipher
{
    private readonly byte[] _key = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24];
    private readonly byte[] _iv = [75, 120, 78, 36, 79, 188, 210, 229];

    public string Decrypt(byte[] encryptedData)
    {
        try
        {
            using TripleDES tripleDES = TripleDES.Create();
            ICryptoTransform decryptor = tripleDES.CreateDecryptor(_key, _iv);

            MemoryStream memoryStream = new();
            CryptoStream cryptoStream = new(memoryStream, decryptor, CryptoStreamMode.Write);

            cryptoStream.Write(encryptedData, 0, encryptedData.Length);
            cryptoStream.FlushFinalBlock();
            memoryStream.Position = 0;

            var result = new byte[memoryStream.Length];
            memoryStream.Read(result, 0, (int)memoryStream.Length);
            cryptoStream.Close();
            return Encoding.UTF8.GetString(result);
        }
        catch (Exception ex)
        {
            throw new Exception("Failed to decrypt data", ex);
        }
    }

    public byte[] Encrypt(string plainText)
    {
        try
        {
            var plainTextBytes = Encoding.UTF8.GetBytes(plainText);
            using TripleDES tripleDES = TripleDES.Create();
            ICryptoTransform encryptor = tripleDES.CreateEncryptor(_key, _iv);

            MemoryStream memoryStream = new();
            CryptoStream cryptoStream = new(memoryStream, encryptor, CryptoStreamMode.Write);

            cryptoStream.Write(plainTextBytes, 0, plainTextBytes.Length);
            cryptoStream.FlushFinalBlock();
            memoryStream.Position = 0;

            var result = new byte[memoryStream.Length];
            memoryStream.Read(result, 0, (int)memoryStream.Length);
            cryptoStream.Close();
            return result;
        }
        catch (Exception ex)
        {
            throw new Exception("Failed to encrypt data", ex);
        }
    }

}
