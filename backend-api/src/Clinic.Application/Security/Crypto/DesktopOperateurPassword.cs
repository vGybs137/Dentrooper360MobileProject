using System.Security.Cryptography;
using System.Text;

namespace Clinic.Application.Security.Crypto;

/// <summary>
/// Desktop <c>TB_Operateur.Password</c> format from <c>clreg.strHash(text, Nothing, Nothing)</c>:
/// Base64 of MD5(UTF-8 password bytes followed by a 4–8 byte salt), with that salt appended.
/// </summary>
public static class DesktopOperateurPassword
{
    private const int Md5Length = 16;
    private const int MinimumSaltLength = 4;
    private const int MaximumSaltLength = 8;

    public static bool TryNormalize(string value, out string normalized)
    {
        normalized = "";
        string trimmed = value.Trim();
        if (!TryRead(trimmed, out _, out _))
            return false;

        normalized = trimmed;
        return true;
    }

    public static bool Verify(string plaintextPassword, string storedPassword)
    {
        if (string.IsNullOrWhiteSpace(plaintextPassword) || string.IsNullOrWhiteSpace(storedPassword))
            return false;

        if (!TryRead(storedPassword.Trim(), out byte[] hashWithSalt, out byte[] salt))
            return false;

        byte[] expected = BuildHashWithSalt(plaintextPassword, salt);
        return CryptographicOperations.FixedTimeEquals(expected, hashWithSalt);
    }

    public static string Hash(string plaintextPassword, byte[] salt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintextPassword);
        ArgumentNullException.ThrowIfNull(salt);
        if (salt.Length is < MinimumSaltLength or > MaximumSaltLength)
            throw new ArgumentOutOfRangeException(nameof(salt), "Desktop password salt must be 4 to 8 bytes.");

        return Convert.ToBase64String(BuildHashWithSalt(plaintextPassword, salt));
    }

    private static bool TryRead(string storedPassword, out byte[] hashWithSalt, out byte[] salt)
    {
        hashWithSalt = [];
        salt = [];

        byte[] decoded;
        try
        {
            decoded = Convert.FromBase64String(storedPassword);
        }
        catch (FormatException)
        {
            return false;
        }

        int saltLength = decoded.Length - Md5Length;
        if (saltLength is < MinimumSaltLength or > MaximumSaltLength)
            return false;

        hashWithSalt = decoded;
        salt = decoded[Md5Length..];
        return true;
    }

    private static byte[] BuildHashWithSalt(string plaintextPassword, byte[] salt)
    {
        byte[] plainTextBytes = Encoding.UTF8.GetBytes(plaintextPassword);
        byte[] material = new byte[plainTextBytes.Length + salt.Length];
        Buffer.BlockCopy(plainTextBytes, 0, material, 0, plainTextBytes.Length);
        Buffer.BlockCopy(salt, 0, material, plainTextBytes.Length, salt.Length);

        byte[] digest = MD5.HashData(material);
        byte[] hashWithSalt = new byte[digest.Length + salt.Length];
        Buffer.BlockCopy(digest, 0, hashWithSalt, 0, digest.Length);
        Buffer.BlockCopy(salt, 0, hashWithSalt, digest.Length, salt.Length);
        return hashWithSalt;
    }
}
