using Clinic.Application.Security.Crypto;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class ProviderPasswordProtectorTests
{
    private readonly ProviderPasswordProtector _protector = new();

    [Fact]
    public void ProtectAndVerify_RoundTripsPlaintextThroughCoreSha256()
    {
        string coreDigest = _protector.ComputeCoreSha256Hex("secret");
        Assert.Equal(64, coreDigest.Length);

        string stored = _protector.NormalizeCoreSha256Hex(coreDigest);

        Assert.Equal(coreDigest, stored);
        Assert.True(_protector.VerifyPlaintext("secret", stored));
        Assert.False(_protector.VerifyPlaintext("wrong", stored));
    }

    [Fact]
    public void NormalizeCoreSha256Hex_RejectsNonHexDigest()
    {
        Assert.Throws<ArgumentException>(() => _protector.NormalizeCoreSha256Hex("not-a-sha256-digest"));
    }

    [Fact]
    public void VerifyPlaintext_RejectsNonSha256StoredValues()
    {
        Assert.False(_protector.VerifyPlaintext(
            "secret",
            "$argon2id$v=19$m=19456,t=2,p=1$stMq9ueWlrgHSC0mNdSQSQ$8o9PXTHxLiel-nZxIboSj2va4L4lOJtSF5kR7qm90yQ"));
    }

    [Fact]
    public void SeedServerPassword_VerifiesAgainstPlaintextServer()
    {
        const string seedHash = "b3eacd33433b31b5252351032c9b3e7a2e7aa7738d5decdf0dd6c62680853c06";

        Assert.True(_protector.VerifyPlaintext("server", seedHash));
        Assert.Equal(seedHash, _protector.ComputeCoreSha256Hex("server"));
    }
}
