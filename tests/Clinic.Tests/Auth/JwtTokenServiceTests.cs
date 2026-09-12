using System.IdentityModel.Tokens.Jwt;
using Clinic.Application.Security;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Options;
using Clinic.Application.Auth.Tokens;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public void GenerateAccessToken_IncludesExpectedClaimsAndLifetime()
    {
        JwtOptions options = CreateOptions();
        JwtTokenService service = new(Options.Create(options));
        DateTimeOffset issuedAt = new(2026, 8, 17, 12, 0, 0, TimeSpan.Zero);

        AuthProviderRecord provider = new()
        {
            Id = "provider-1",
            CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            PersonId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Username = "ada",
            Password = "hash",
            LoginAttempts = 0,
            IsLocked = false
        };

        AccessTokenResult result = service.GenerateAccessToken(provider, issuedAt);
        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);

        Assert.Equal(issuedAt.AddMinutes(15), result.ExpiresAt);
        Assert.Equal(options.Issuer, jwt.Issuer);
        Assert.Equal(options.Audience, jwt.Audiences.Single());
        Assert.Equal(provider.Id, jwt.Subject);
        Assert.Equal(provider.CustomerId.ToString(), jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.CustomerId).Value);
        Assert.Equal(provider.PersonId.ToString(), jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.PersonId).Value);
        Assert.Equal("full_clinic", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.SyncScope).Value);
        Assert.Equal("1", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.ScopeVersion).Value);
        Assert.False(string.IsNullOrWhiteSpace(jwt.Id));
    }

    private static JwtOptions CreateOptions() =>
        new()
        {
            Secret = "test-jwt-secret-at-least-32-characters-long",
            Issuer = "Clinic.Api",
            Audience = "Clinic.Mobile",
            AccessTokenLifetimeMinutes = 15,
            RefreshTokenLifetimeDays = 7
        };
}
