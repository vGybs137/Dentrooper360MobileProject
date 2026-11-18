using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Clinic.Application.Security.Crypto;

public sealed partial class ProviderPasswordProtector(IPasswordHasher passwordHasher) : IProviderPasswordProtector
{
    private readonly IPasswordHasher _passwordHasher = passwordHasher;

    public string NormalizeCoreSha256Hex(string sha256Hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sha256Hex);

        return NormalizeSha256Hex(sha256Hex)
            ?? throw new ArgumentException("Core password must be a 64-character SHA-256 hex digest.", nameof(sha256Hex));
    }

    public string NormalizeCorePassword(string corePassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(corePassword);

        string? sha256Hex = NormalizeSha256Hex(corePassword);
        if (sha256Hex is not null)
            return sha256Hex;

        if (DesktopOperateurPassword.TryNormalize(corePassword, out string desktopHash))
            return desktopHash;

        throw new ArgumentException(
            "Core password must be a 64-character SHA-256 hex digest or a desktop password hash.",
            nameof(corePassword));
    }

    public bool VerifyPlaintext(string plaintextPassword, string storedPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintextPassword);
        ArgumentException.ThrowIfNullOrWhiteSpace(storedPassword);

        string sha256Hex = ComputeCoreSha256Hex(plaintextPassword);
        string? storedHex = NormalizeSha256Hex(storedPassword);
        if (storedHex is not null)
        {
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(sha256Hex),
                Encoding.UTF8.GetBytes(storedHex));
        }

        if (DesktopOperateurPassword.Verify(plaintextPassword, storedPassword))
            return true;

        return _passwordHasher.Verify(sha256Hex, storedPassword);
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
