using Clinic.Application.Security.Tokens;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class RefreshTokenGeneratorTests
{
    [Fact]
    public void GenerateOpaqueToken_ProducesDistinctUrlSafeTokens()
    {
        string first = RefreshTokenGenerator.GenerateOpaqueToken();
        string second = RefreshTokenGenerator.GenerateOpaqueToken();

        Assert.NotEqual(first, second);
        Assert.DoesNotContain('+', first);
        Assert.DoesNotContain('/', first);
        Assert.DoesNotContain('=', first);
    }

    [Fact]
    public void HashToken_IsDeterministic()
    {
        const string token = "sample-refresh-token";

        string firstHash = RefreshTokenGenerator.HashToken(token);
        string secondHash = RefreshTokenGenerator.HashToken(token);

        Assert.Equal(firstHash, secondHash);
        Assert.Equal(64, firstHash.Length);
    }
}
