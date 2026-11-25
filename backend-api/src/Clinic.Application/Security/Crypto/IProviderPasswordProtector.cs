namespace Clinic.Application.Security.Crypto;

/// <summary>
/// Provider passwords are stored unchanged so desktop Core and the Clinic database
/// share the same credential. Accepted values are an unsalted SHA-256 hex digest,
/// a salted Core hash (base64 of digest || salt, using SHA-1, SHA-256, SHA-384,
/// SHA-512, or MD5), or a desktop salted-MD5 hash. Login tries each form.
/// </summary>
public interface IProviderPasswordProtector
{
    /// <summary>Validate a core password hash and return it for storage.</summary>
    string NormalizeCoreSha256Hex(string sha256Hex);

    /// <summary>
    /// Validate a SHA-256 hex digest, a salted Core hash, or a desktop salted-MD5
    /// password hash and return the value to store.
    /// </summary>
    string NormalizeCorePassword(string corePassword);

    /// <summary>Verify a plaintext login password against a stored core or desktop hash.</summary>
    bool VerifyPlaintext(string plaintextPassword, string storedPassword);

    /// <summary>SHA-256 hex (lowercase) of a plaintext password — the core digest format.</summary>
    string ComputeCoreSha256Hex(string plaintextPassword);
}
