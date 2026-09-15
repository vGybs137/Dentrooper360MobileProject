using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Options;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class ProviderPasswordProtectorTests
{
    private readonly ProviderPasswordProtector _protector =
        new(new Argon2idPasswordHasher(Options.Create(new SecurityOptions())));

    [Fact]
    public void ProtectAndVerify_RoundTripsPlaintextThroughCoreSha256()
    {
        string coreDigest = _protector.ComputeCoreSha256Hex("secret");
        Assert.Equal(64, coreDigest.Length);

        string stored = _protector.ProtectCoreSha256Hex(coreDigest);

        Assert.StartsWith("$argon2id$", stored);
        Assert.True(_protector.VerifyPlaintext("secret", stored));
        Assert.False(_protector.VerifyPlaintext("wrong", stored));
    }

    [Fact]
    public void ProtectCoreSha256Hex_RejectsNonHexDigest()
    {
        Assert.Throws<ArgumentException>(() => _protector.ProtectCoreSha256Hex("not-a-sha256-digest"));
    }

    [Fact]
    public void VerifyPlaintext_DoesNotTreatPlaintextAsDirectArgon2Input()
    {
        // Accidental Argon2(plaintext) must not verify under the core pipeline.
        Argon2idPasswordHasher argon2 = new(Options.Create(new SecurityOptions()));
        string wrongShape = argon2.Hash("secret");

        Assert.False(_protector.VerifyPlaintext("secret", wrongShape));
    }

    [Fact]
    public void SeedServerPassword_VerifiesAgainstPlaintextServer()
    {
        const string seedHash =
            "$argon2id$v=19$m=19456,t=2,p=1$stMq9ueWlrgHSC0mNdSQSQ$8o9PXTHxLiel-nZxIboSj2va4L4lOJtSF5kR7qm90yQ";

        Assert.True(_protector.VerifyPlaintext("server", seedHash));
        Assert.Equal(
            "b3eacd33433b31b5252351032c9b3e7a2e7aa7738d5decdf0dd6c62680853c06",
            _protector.ComputeCoreSha256Hex("server"));
    }
}
