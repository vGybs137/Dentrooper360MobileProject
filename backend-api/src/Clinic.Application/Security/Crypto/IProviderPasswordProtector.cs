namespace Clinic.Application.Security.Crypto;

/// <summary>
/// Provider passwords arrive from core as unsalted SHA-256 hex digests or as the
/// desktop salted-MD5 hash stored in TB_Operateur.Password. Both are stored
/// unchanged. Login checks the matching form. Digests already wrapped with
/// Argon2id still verify.
/// </summary>
public interface IProviderPasswordProtector
{
    /// <summary>Validate a core SHA-256 hex digest and return it for storage.</summary>
    string NormalizeCoreSha256Hex(string sha256Hex);

    /// <summary>
    /// Validate a core SHA-256 hex digest or a desktop salted-MD5 password hash
    /// and return the value to store.
    /// </summary>
    string NormalizeCorePassword(string corePassword);

    /// <summary>Verify a plaintext login password against a stored core digest.</summary>
    bool VerifyPlaintext(string plaintextPassword, string storedPassword);

    /// <summary>SHA-256 hex (lowercase) of a plaintext password — the core digest format.</summary>
    string ComputeCoreSha256Hex(string plaintextPassword);
}
