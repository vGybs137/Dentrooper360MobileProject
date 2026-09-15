namespace Clinic.Application.Security.Crypto;

/// <summary>
/// Provider passwords arrive from core as unsalted SHA-256 hex digests.
/// At rest they are wrapped with Argon2id. Login hashes plaintext with SHA-256
/// first, then verifies against the Argon2id wrapper.
/// </summary>
public interface IProviderPasswordProtector
{
    /// <summary>Wrap a core SHA-256 hex digest for database storage.</summary>
    string ProtectCoreSha256Hex(string sha256Hex);

    /// <summary>Verify a plaintext login password against a protected store value.</summary>
    bool VerifyPlaintext(string plaintextPassword, string protectedPasswordHash);

    /// <summary>SHA-256 hex (lowercase) of a plaintext password — the core digest format.</summary>
    string ComputeCoreSha256Hex(string plaintextPassword);
}
