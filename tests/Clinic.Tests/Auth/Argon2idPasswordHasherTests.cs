using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Options;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class Argon2idPasswordHasherTests
{
    private readonly Argon2idPasswordHasher _hasher =
        new(Options.Create(new SecurityOptions()));

    [Fact]
    public void Hash_ProducesPhcArgon2idString()
    {
        string hash = _hasher.Hash("secret");

        Assert.StartsWith("$argon2id$v=19$m=19456,t=2,p=1$", hash);
        Assert.True(_hasher.Verify("secret", hash));
    }

    [Fact]
    public void Verify_ReturnsFalseForWrongPassword()
    {
        string hash = _hasher.Hash("secret");

        Assert.False(_hasher.Verify("wrong", hash));
    }

    [Fact]
    public void Verify_ReturnsFalseForNonArgon2Hash()
    {
        Assert.False(_hasher.Verify("secret", "not-an-argon2-hash"));
    }

    [Fact]
    public void AuthAndSecurityInterfaces_ShareSameImplementation()
    {
        Clinic.Application.Auth.Security.IPasswordHasher authHasher = _hasher;
        Clinic.Application.Security.Crypto.IPasswordHasher securityHasher = _hasher;

        string hash = authHasher.Hash("secret");
        Assert.True(securityHasher.Verify("secret", hash));
    }
}
