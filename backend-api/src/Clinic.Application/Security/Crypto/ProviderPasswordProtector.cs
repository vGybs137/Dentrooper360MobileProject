using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Clinic.Application.Security.Crypto;

public sealed partial class ProviderPasswordProtector : IProviderPasswordProtector
{
    public string NormalizeCoreSha256Hex(string sha256Hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sha256Hex);

        return NormalizeSha256Hex(sha256Hex)
            ?? throw new ArgumentException("Core password must be a 64-character SHA-256 hex digest.", nameof(sha256Hex));
    }

    public bool VerifyPlaintext(string plaintextPassword, string storedPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintextPassword);
        ArgumentException.ThrowIfNullOrWhiteSpace(storedPassword);

        string sha256Hex = ComputeCoreSha256Hex(plaintextPassword);
        string? storedHex = NormalizeSha256Hex(storedPassword);
        if (storedHex is null)
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(sha256Hex),
            Encoding.UTF8.GetBytes(storedHex));
    }

    public string ComputeCoreSha256Hex(string plaintextPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintextPassword);

        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(plaintextPassword));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private static string? NormalizeSha256Hex(string value)
    {
        string trimmed = value.Trim();
        if (!Sha256HexRegex().IsMatch(trimmed))
            return null;

        return trimmed.ToLowerInvariant();
    }

    [GeneratedRegex(@"^[0-9a-fA-F]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex Sha256HexRegex();
}
