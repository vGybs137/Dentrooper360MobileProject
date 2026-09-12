using Clinic.Application.Auth.Security;
using SecurityCrypto = Clinic.Application.Security.Crypto;

namespace Clinic.Application.Security.Bridging;

/// <summary>
/// Adapts the legacy SHA hasher into the Security crypto port.
/// Phase 1 replaces the inner implementation with Argon2id.
/// </summary>
public sealed class LegacyPasswordHasherAdapter(IPasswordHasher legacy) : SecurityCrypto.IPasswordHasher
{
    private readonly IPasswordHasher _legacy = legacy;

    public string Hash(string password) => _legacy.Hash(password);

    public bool Verify(string password, string passwordHash) =>
        _legacy.Verify(password, passwordHash);
}
