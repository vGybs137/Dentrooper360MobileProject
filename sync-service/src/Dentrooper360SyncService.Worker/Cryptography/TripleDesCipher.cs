using System.Security.Cryptography;
using System.Text;

namespace Dentrooper360SyncService.Worker.Cryptography;

public sealed class TripleDesCipher : ITripleDesCipher
{
    private readonly byte[] _key = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24];
    private readonly byte[] _iv = [75, 120, 78, 36, 79, 188, 210, 229];

    public string Decrypt(byte[] encryptedData)
    {
        try
        {
            using var tripleDes = TripleDES.Create();
            using var decryptor = tripleDes.CreateDecryptor(_key, _iv);
            using var memoryStream = new MemoryStream();
            using (var cryptoStream = new CryptoStream(memoryStream, decryptor, CryptoStreamMode.Write, leaveOpen: true))
            {
                cryptoStream.Write(encryptedData, 0, encryptedData.Length);
                cryptoStream.FlushFinalBlock();
            }

            return Encoding.UTF8.GetString(memoryStream.ToArray());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new Exception("Failed to decrypt data", ex);
        }
    }

    public byte[] Encrypt(string plainText)
    {
        try
        {
            var plainTextBytes = Encoding.UTF8.GetBytes(plainText);
            using var tripleDes = TripleDES.Create();
            using var encryptor = tripleDes.CreateEncryptor(_key, _iv);
            using var memoryStream = new MemoryStream();
            using (var cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write, leaveOpen: true))
            {
                cryptoStream.Write(plainTextBytes, 0, plainTextBytes.Length);
                cryptoStream.FlushFinalBlock();
            }

            return memoryStream.ToArray();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new Exception("Failed to encrypt data", ex);
        }
    }
}
