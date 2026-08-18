using Clinic.Application.Auth.Security;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class Sha256PasswordHasherTests
{
    private readonly Sha256PasswordHasher _hasher = new();
    private static readonly byte[] KnownSalt = [1, 2, 3, 4];

    [Fact]
    public void ComputeHash_ProducesKnownSha256CoreHashFor123()
    {
        Assert.Equal(
            "wRwkNLAzOSfyoD6HoK/HL0coxy7JJvJqcDWD02mCJ+wBAgME",
            _hasher.ComputeHash("123", "SHA256", KnownSalt));
    }

    [Fact]
    public void ComputeHash_ProducesKnownSha1CoreHashFor123()
    {
        Assert.Equal(
            "LDZI5+5LQ5Ya6q1Zz9WSmDl/zd4BAgME",
            _hasher.ComputeHash("123", "SHA1", KnownSalt));
    }

    [Fact]
    public void ComputeHash_ProducesKnownMd5CoreHashFor123()
    {
        Assert.Equal(
            "8IMgGRgn+D0EdrR7I8ynWwECAwQ=",
            _hasher.ComputeHash("123", "MD5", KnownSalt));
    }

    [Fact]
    public void VerifyHash_ReturnsTrueForMatchingCorePassword()
    {
        string hash = _hasher.ComputeHash("123", "SHA256", KnownSalt);

        Assert.True(_hasher.VerifyHash("123", "SHA256", hash));
        Assert.True(_hasher.Verify("123", hash));
    }

    [Fact]
    public void Verify_ReturnsTrueForCoreSha1HashWithoutKnowingAlgorithm()
    {
        string hash = _hasher.ComputeHash("123", "SHA1", KnownSalt);

        Assert.True(_hasher.Verify("123", hash));
    }

    [Fact]
    public void Verify_ReturnsTrueForCoreMd5HashWithoutKnowingAlgorithm()
    {
        string hash = _hasher.ComputeHash("123", "MD5", KnownSalt);

        Assert.True(_hasher.Verify("123", hash));
    }

    [Fact]
    public void Verify_ReturnsTrueForMatchingHashedPassword()
    {
        string hash = _hasher.Hash("secret");

        Assert.True(_hasher.Verify("secret", hash));
    }

    [Fact]
    public void Verify_ReturnsFalseForMismatchedPassword()
    {
        string hash = _hasher.Hash("secret");

        Assert.False(_hasher.Verify("wrong", hash));
        Assert.False(_hasher.VerifyHash("wrong", "SHA256", hash));
    }

    [Fact]
    public void Verify_ReturnsTrueForLegacyUnsaltedSha256Hex()
    {
        Assert.True(_hasher.Verify(
            "server",
            "b3eacd33433b31b5252351032c9b3e7a2e7aa7738d5decdf0dd6c62680853c06"));
    }

    [Fact]
    public void Verify_IsCaseSensitiveForLegacyHexHash()
    {
        Assert.False(_hasher.Verify(
            "server",
            "B3EACD33433B31B5252351032C9B3E7A2E7AA7738D5DECDF0DD6C62680853C06"));
    }
}
