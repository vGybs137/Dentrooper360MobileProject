using System.Security.Cryptography;
using System.Text;

namespace Clinic.Application.Security.Tokens;

public static class RefreshTokenGenerator
{
    public const int MinimumOpaqueTokenBytes = 32;

    /// <summary>Base64Url length for 32 random bytes without padding is 43 characters.</summary>
    public const int MinimumOpaqueTokenLength = 43;

    public const int MaximumOpaqueTokenLength = 512;

    public static string GenerateOpaqueToken()
    {
        Span<byte> tokenBytes = stackalloc byte[MinimumOpaqueTokenBytes];
        RandomNumberGenerator.Fill(tokenBytes);
        return Base64UrlEncode(tokenBytes);
    }

    public static string HashToken(string rawCredential)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawCredential);

        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawCredential));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public static bool IsWellFormedOpaqueToken(string? rawCredential)
    {
        if (string.IsNullOrWhiteSpace(rawCredential))
            return false;

        if (rawCredential.Length < MinimumOpaqueTokenLength ||
            rawCredential.Length > MaximumOpaqueTokenLength)
        {
            return false;
        }

        foreach (char ch in rawCredential)
        {
            bool valid = (ch >= 'A' && ch <= 'Z')
                || (ch >= 'a' && ch <= 'z')
                || (ch >= '0' && ch <= '9')
                || ch == '-'
                || ch == '_';
            if (!valid)
                return false;
        }

        int remainder = rawCredential.Length % 4;
        if (remainder == 1)
            return false;

        string padded = rawCredential
            .Replace('-', '+')
            .Replace('_', '/');

        if (remainder == 2)
            padded += "==";
        else if (remainder == 3)
            padded += "=";

        Span<byte> decoded = stackalloc byte[((padded.Length / 4) * 3)];
        return Convert.TryFromBase64String(padded, decoded, out int bytesWritten)
            && bytesWritten >= MinimumOpaqueTokenBytes;
    }

    private static string Base64UrlEncode(ReadOnlySpan<byte> bytes) =>
        Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
}
