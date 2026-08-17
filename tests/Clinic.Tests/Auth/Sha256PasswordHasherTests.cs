using Clinic.Application.Auth.Security;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class Sha256PasswordHasherTests
{
    private readonly Sha256PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ProducesKnownSha256HexForServerPassword()
    {
        Assert.Equal(
            "b3eacd33433b31b5252351032c9b3e7a2e7aa7738d5decdf0dd6c62680853c06",
            _hasher.Hash("server"));
    }

    [Fact]
    public void Verify_ReturnsTrueForMatchingPassword()
    {
        string hash = _hasher.Hash("secret");

        Assert.True(_hasher.Verify("secret", hash));
    }

    [Fact]
    public void Verify_ReturnsFalseForMismatchedPassword()
    {
        string hash = _hasher.Hash("secret");

        Assert.False(_hasher.Verify("wrong", hash));
    }

    [Fact]
    public void Verify_IsCaseSensitiveForStoredHash()
    {
        string hash = _hasher.Hash("secret");

        Assert.False(_hasher.Verify("secret", hash.ToUpperInvariant()));
    }
}
