namespace Clinic.Application.Security.Crypto;

/// <summary>
/// Provider passwords are the Core unsalted SHA-256 hex digest, stored unchanged
/// so desktop Core and the Clinic/mobile database share the same credential.
/// Login hashes plaintext with SHA-256 and compares that digest to the stored value.
/// </summary>
public interface IProviderPasswordProtector
{
    /// <summary>Validate a core SHA-256 hex digest and return it for storage.</summary>
    string NormalizeCoreSha256Hex(string sha256Hex);

    /// <summary>Verify a plaintext login password against a stored core digest.</summary>
    bool VerifyPlaintext(string plaintextPassword, string storedPassword);

    /// <summary>SHA-256 hex (lowercase) of a plaintext password — the core digest format.</summary>
    string ComputeCoreSha256Hex(string plaintextPassword);
}
