namespace Clinic.Application.Security.Crypto;

/// <summary>
/// Provider passwords are stored unchanged so desktop Core and the Clinic/mobile
/// database share the same credential. Core sends either a salted hash
/// (base64 of digest || salt, using SHA-1, SHA-256, SHA-384, SHA-512, or MD5)
/// or an unsalted SHA-256 hex digest. Login tries the salted algorithms, then
/// the unsalted SHA-256 hex digest.
/// </summary>
public interface IProviderPasswordProtector
{
    /// <summary>Validate a core password hash and return it for storage.</summary>
    string NormalizeCoreSha256Hex(string sha256Hex);

    /// <summary>Verify a plaintext login password against a stored core hash.</summary>
    bool VerifyPlaintext(string plaintextPassword, string storedPassword);

    /// <summary>SHA-256 hex (lowercase) of a plaintext password — the core digest format.</summary>
    string ComputeCoreSha256Hex(string plaintextPassword);
}
