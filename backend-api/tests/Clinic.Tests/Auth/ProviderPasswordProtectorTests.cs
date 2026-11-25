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
    public void NormalizeCoreSha256Hex_RejectsNonCoreHash()
    {
        Assert.Throws<ArgumentException>(() => _protector.NormalizeCoreSha256Hex("not-a-sha256-digest"));
    }

    [Fact]
    public void DesktopPassword_IsStoredAndVerifiesWithTheSamePlaintext()
    {
        byte[] salt = [9, 8, 7, 6, 5];
        string desktopHash = DesktopOperateurPassword.Hash("secret", salt);

        string stored = _protector.NormalizeCorePassword(desktopHash);

        Assert.Equal(desktopHash, stored);
        Assert.True(_protector.VerifyPlaintext("secret", stored));
        Assert.False(_protector.VerifyPlaintext("wrong", stored));
    }

    [Fact]
    public void NormalizeCorePassword_RejectsPlaintext()
    {
        Assert.Throws<ArgumentException>(() => _protector.NormalizeCorePassword("plaintext-not-allowed"));
    }

    [Fact]
    public void NormalizeCoreSha256Hex_AcceptsSaltedCoreHash()
    {
        const string stored = "/UFh+uApAV4pP3Fodwa6X1AVpvshxA==";

        Assert.Equal(stored, _protector.NormalizeCoreSha256Hex(stored));
    }

    [Theory]
    [InlineData("123", "wRwkNLAzOSfyoD6HoK/HL0coxy7JJvJqcDWD02mCJ+wBAgME")]
    [InlineData("123", "LDZI5+5LQ5Ya6q1Zz9WSmDl/zd4BAgME")]
    [InlineData("123", "8IMgGRgn+D0EdrR7I8ynWwECAwQ=")]
    [InlineData("123", "/UFh+uApAV4pP3Fodwa6X1AVpvshxA==")]
    public void VerifyPlaintext_AcceptsSaltedCoreHash(string password, string stored)
    {
        Assert.True(_protector.VerifyPlaintext(password, stored));
        Assert.False(_protector.VerifyPlaintext("wrong", stored));
    }

    [Fact]
    public void VerifyPlaintext_RejectsUppercaseSha256Hex()
    {
        Assert.False(_protector.VerifyPlaintext(
            "server",
            "B3EACD33433B31B5252351032C9B3E7A2E7AA7738D5DECDF0DD6C62680853C06"));
    }

    [Fact]
    public void VerifyPlaintext_RejectsArgon2StoredValues()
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
