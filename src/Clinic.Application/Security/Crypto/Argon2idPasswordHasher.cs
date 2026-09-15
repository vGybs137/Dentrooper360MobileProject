using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Clinic.Application.Security.Options;
using Konscious.Security.Cryptography;
using Microsoft.Extensions.Options;
using AuthHasher = Clinic.Application.Auth.Security.IPasswordHasher;

namespace Clinic.Application.Security.Crypto;

/// <summary>
/// Argon2id with PHC string encoding. OWASP minimum: m=19456 KiB, t=2, p=1.
/// Replaces all legacy password hash formats — no SHA/MD5 compatibility.
/// </summary>
public sealed partial class Argon2idPasswordHasher(IOptions<SecurityOptions> options) :
    IPasswordHasher,
    AuthHasher
{
    public const int MemorySizeKiB = 19_456;
    public const int Iterations = 2;
    public const int DegreeOfParallelism = 1;
    public const int SaltSizeBytes = 16;
    public const int HashSizeBytes = 32;

    private readonly byte[]? _pepper = EncodePepper(options.Value.PasswordPepper);

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        byte[] hash = Derive(password, salt);
        return EncodePhc(salt, hash, MemorySizeKiB, Iterations, DegreeOfParallelism);
    }

    public bool Verify(string password, string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        if (!TryParsePhc(passwordHash, out ParsedPhc parsed))
            return false;

        byte[] actual = Derive(
            password,
            parsed.Salt,
            parsed.MemorySizeKiB,
            parsed.Iterations,
            parsed.DegreeOfParallelism,
            parsed.Hash.Length);

        return CryptographicOperations.FixedTimeEquals(actual, parsed.Hash);
    }

    private byte[] Derive(
        string password,
        byte[] salt,
        int memorySizeKiB = MemorySizeKiB,
        int iterations = Iterations,
        int parallelism = DegreeOfParallelism,
        int hashLength = HashSizeBytes)
    {
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
        byte[] material = _pepper is null
            ? passwordBytes
            : HMACSHA256.HashData(_pepper, passwordBytes);

        try
        {
            using Argon2id argon2 = new(material)
            {
                Salt = salt,
                DegreeOfParallelism = parallelism,
                MemorySize = memorySizeKiB,
                Iterations = iterations
            };

            return argon2.GetBytes(hashLength);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            if (!ReferenceEquals(material, passwordBytes))
                CryptographicOperations.ZeroMemory(material);
        }
    }

    private static string EncodePhc(
        byte[] salt,
        byte[] hash,
        int memorySizeKiB,
        int iterations,
        int parallelism) =>
        $"$argon2id$v=19$m={memorySizeKiB},t={iterations},p={parallelism}${Base64Url(salt)}${Base64Url(hash)}";

    private static bool TryParsePhc(string encoded, out ParsedPhc parsed)
    {
        parsed = default;
        Match match = PhcRegex().Match(encoded);
        if (!match.Success)
            return false;

        try
        {
            int memory = int.Parse(match.Groups["m"].Value);
            int iterations = int.Parse(match.Groups["t"].Value);
            int parallelism = int.Parse(match.Groups["p"].Value);
            byte[] salt = Base64UrlDecode(match.Groups["salt"].Value);
            byte[] hash = Base64UrlDecode(match.Groups["hash"].Value);

            if (salt.Length == 0 || hash.Length == 0)
                return false;

            parsed = new ParsedPhc(memory, iterations, parallelism, salt, hash);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    private static byte[]? EncodePepper(string? pepper) =>
        string.IsNullOrWhiteSpace(pepper) ? null : Encoding.UTF8.GetBytes(pepper);

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        string padded = value.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }

        return Convert.FromBase64String(padded);
    }

    [GeneratedRegex(
        @"^\$argon2id\$v=19\$m=(?<m>\d+),t=(?<t>\d+),p=(?<p>\d+)\$(?<salt>[A-Za-z0-9_-]+)\$(?<hash>[A-Za-z0-9_-]+)$",
        RegexOptions.CultureInvariant)]
    private static partial Regex PhcRegex();

    private readonly record struct ParsedPhc(
        int MemorySizeKiB,
        int Iterations,
        int DegreeOfParallelism,
        byte[] Salt,
        byte[] Hash);
}
