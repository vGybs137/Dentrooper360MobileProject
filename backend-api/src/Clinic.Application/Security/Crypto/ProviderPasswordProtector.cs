using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Clinic.Application.Security.Crypto;

public sealed partial class ProviderPasswordProtector : IProviderPasswordProtector
{
    private static readonly string[] CoreHashAlgorithms =
    [
        "SHA1",
        "SHA256",
        "SHA384",
        "SHA512",
        "MD5"
    ];

    public string NormalizeCoreSha256Hex(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        string trimmed = passwordHash.Trim();
        string? hex = NormalizeSha256Hex(trimmed);
        if (hex is not null)
            return hex;

        if (IsCoreSaltedHash(trimmed))
            return trimmed;

        throw new ArgumentException(
            "Core password must be a 64-character SHA-256 hex digest or a salted Core hash.",
            nameof(passwordHash));
    }

    public string NormalizeCorePassword(string corePassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(corePassword);

        string trimmed = corePassword.Trim();
        string? sha256Hex = NormalizeSha256Hex(trimmed);
        if (sha256Hex is not null)
            return sha256Hex;

        if (DesktopOperateurPassword.TryNormalize(trimmed, out string desktopHash))
            return desktopHash;

        if (IsCoreSaltedHash(trimmed))
            return trimmed;

        throw new ArgumentException(
            "Core password must be a 64-character SHA-256 hex digest, a salted Core hash, or a desktop password hash.",
            nameof(corePassword));
    }

    public bool VerifyPlaintext(string plaintextPassword, string storedPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintextPassword);
        ArgumentException.ThrowIfNullOrWhiteSpace(storedPassword);

        foreach (string algorithm in CoreHashAlgorithms)
        {
            if (VerifySaltedHash(plaintextPassword, algorithm, storedPassword))
                return true;
        }

        if (DesktopOperateurPassword.Verify(plaintextPassword, storedPassword))
            return true;

        return VerifyUnsaltedSha256Hex(plaintextPassword, storedPassword);
    }

    public string ComputeCoreSha256Hex(string plaintextPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintextPassword);

        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(plaintextPassword));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private static bool VerifySaltedHash(string plainText, string hashAlgorithm, string hashValue)
    {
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
            return false;

        byte[] saltBytes = new byte[hashWithSaltBytes.Length - hashSizeInBytes];
        Buffer.BlockCopy(hashWithSaltBytes, hashSizeInBytes, saltBytes, 0, saltBytes.Length);

        return hashValue == ComputeSaltedHash(plainText, hashAlgorithm, saltBytes);
    }

    private static string ComputeSaltedHash(string plainText, string hashAlgorithm, byte[] saltBytes)
    {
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

    private static bool VerifyUnsaltedSha256Hex(string password, string passwordHash)
    {
        if (passwordHash.Length != 64)
            return false;

        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        string computedHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedHash),
            Encoding.UTF8.GetBytes(passwordHash));
    }

    private static bool IsCoreSaltedHash(string value)
    {
        try
        {
            return Convert.FromBase64String(value).Length >= 16;
        }
        catch (FormatException)
        {
            return false;
        }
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

    private static string? NormalizeSha256Hex(string value)
    {
        if (!Sha256HexRegex().IsMatch(value))
            return null;

        return value.ToLowerInvariant();
    }

    [GeneratedRegex(@"^[0-9a-fA-F]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex Sha256HexRegex();
}
