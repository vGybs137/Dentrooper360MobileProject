namespace Dentrooper360SyncService.Worker.Cryptography;

public interface ITripleDesCipher
{
    byte[] Encrypt(string plainText);
    string Decrypt(byte[] encryptedData);
}
