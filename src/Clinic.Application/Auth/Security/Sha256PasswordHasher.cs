using System.Security.Cryptography;
using System.Text;

namespace Clinic.Application.Auth.Security;

public sealed class Sha256PasswordHasher : IPasswordHasher
{
    private static readonly string[] CoreHashAlgorithms =
    [
        "SHA1",
        "SHA256",
        "SHA384",
        "SHA512",
        "MD5"
    ];

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        return ComputeHash(password, "SHA256", CreateRandomSalt());
    }

    public bool Verify(string password, string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        foreach (string algorithm in CoreHashAlgorithms)
        {
            if (VerifyHash(password, algorithm, passwordHash))
            {
                return true;
            }
        }

        return VerifyUnsaltedSha256Hex(password, passwordHash);
    }

    public string ComputeHash(string plainText, string hashAlgorithm, byte[] saltBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainText);
        ArgumentException.ThrowIfNullOrWhiteSpace(hashAlgorithm);
        ArgumentNullException.ThrowIfNull(saltBytes);

        byte[] plainTextBytes = Encoding.UTF8.GetBytes(plainText);
        byte[] plainTextSaltBytes = new byte[plainTextBytes.Length + saltBytes.Length];

        Buffer.BlockCopy(plainTextBytes, 0, plainTextSaltBytes, 0, plainTextBytes.Length);
        Buffer.BlockCopy(saltBytes, 0, plainTextSaltBytes, plainTextBytes.Length, saltBytes.Length);

        byte[] hashBytes = HashData(hashAlgorithm, plainTextSaltBytes);
        byte[] hashSaltBytes = new byte[hashBytes.Length + saltBytes.Length];

        Buffer.BlockCopy(hashBytes, 0, hashSaltBytes, 0, hashBytes.Length);
        Buffer.BlockCopy(saltBytes, 0, hashSaltBytes, hashBytes.Length, saltBytes.Length);

        return Convert.ToBase64String(hashSaltBytes);
    }

    public bool VerifyHash(string plainText, string hashAlgorithm, string hashValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainText);
        ArgumentException.ThrowIfNullOrWhiteSpace(hashAlgorithm);
        ArgumentException.ThrowIfNullOrWhiteSpace(hashValue);

        byte[] hashWithSaltBytes;
        try
        {
            hashWithSaltBytes = Convert.FromBase64String(hashValue);
        }
        catch (FormatException)
        {
            return false;
        }

        int hashSizeInBytes = GetHashSizeInBits(hashAlgorithm) / 8;
        if (hashWithSaltBytes.Length < hashSizeInBytes)
        {
            return false;
        }

        byte[] saltBytes = new byte[hashWithSaltBytes.Length - hashSizeInBytes];
        Buffer.BlockCopy(
            hashWithSaltBytes,
            hashSizeInBytes,
            saltBytes,
            0,
            saltBytes.Length);

        string expectedHashString = ComputeHash(plainText, hashAlgorithm, saltBytes);
        return hashValue == expectedHashString;
    }

    private static byte[] CreateRandomSalt()
    {
        byte[] saltBytes = new byte[4];
        RandomNumberGenerator.Fill(saltBytes);
        return saltBytes;
    }

    private static byte[] HashData(string hashAlgorithm, byte[] data)
    {
        return hashAlgorithm.ToUpperInvariant() switch
        {
            "SHA1" => SHA1.HashData(data),
            "SHA256" => SHA256.HashData(data),
            "SHA384" => SHA384.HashData(data),
            "SHA512" => SHA512.HashData(data),
            _ => MD5.HashData(data)
        };
    }

    private static int GetHashSizeInBits(string hashAlgorithm)
    {
        return hashAlgorithm.ToUpperInvariant() switch
        {
            "SHA1" => 160,
            "SHA256" => 256,
            "SHA384" => 384,
            "SHA512" => 512,
            _ => 128
        };
    }

    private static bool VerifyUnsaltedSha256Hex(string password, string passwordHash)
    {
        if (passwordHash.Length != 64)
        {
            return false;
        }

        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        string computedHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedHash),
            Encoding.UTF8.GetBytes(passwordHash));
    }
}
