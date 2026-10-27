namespace Dentrooper360SyncService.Cryptography;

public interface ITripleDesCipher
{
    byte[] Encrypt(string plainText);
    string Decrypt(byte[] encryptedData);
}
