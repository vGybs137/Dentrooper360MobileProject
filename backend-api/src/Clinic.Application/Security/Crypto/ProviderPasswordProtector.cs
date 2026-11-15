using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Clinic.Application.Security.Crypto;

public sealed partial class ProviderPasswordProtector(IPasswordHasher passwordHasher) : IProviderPasswordProtector
{
    private readonly IPasswordHasher _passwordHasher = passwordHasher;

    public string ProtectCoreSha256Hex(string sha256Hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sha256Hex);

        string normalized = NormalizeSha256Hex(sha256Hex)
            ?? throw new ArgumentException("Core password must be a 64-character SHA-256 hex digest.", nameof(sha256Hex));

        return _passwordHasher.Hash(normalized);
    }

    public bool VerifyPlaintext(string plaintextPassword, string protectedPasswordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintextPassword);
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedPasswordHash);

        string sha256Hex = ComputeCoreSha256Hex(plaintextPassword);
        return _passwordHasher.Verify(sha256Hex, protectedPasswordHash);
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
