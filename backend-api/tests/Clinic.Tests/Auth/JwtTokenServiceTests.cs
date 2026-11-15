using System.IdentityModel.Tokens.Jwt;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Options;
using Clinic.Application.Auth.Tokens;
using Clinic.Application.Security;
using Clinic.Contracts.Auth;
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
            IsLocked = false,
            RoleName = "RECEPTION"
        };

        AccessTokenResult result = service.GenerateAccessToken(
            provider,
            issuedAt,
            new AccessTokenContext
            {
                DeviceId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
                SessionId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")
            });
        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);

        Assert.Equal(issuedAt.AddMinutes(10), result.ExpiresAt);
        Assert.Equal(options.Issuer, jwt.Issuer);
        Assert.Equal(options.Audience, jwt.Audiences.Single());
        Assert.Equal(provider.Id, jwt.Subject);
        Assert.Equal(provider.CustomerId.ToString(), jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.CustomerId).Value);
        Assert.Equal(provider.PersonId.ToString(), jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.PersonId).Value);
        Assert.Equal("full_clinic", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.SyncScope).Value);
        Assert.Equal("1", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.ScopeVersion).Value);
        Assert.Equal("RECEPTION", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.Role).Value);
        Assert.Equal("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.DeviceId).Value);
        Assert.Equal("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.SessionId).Value);
        Assert.False(string.IsNullOrWhiteSpace(jwt.Id));
    }

    [Fact]
    public void GenerateAccessToken_EmitsDefaultRoleAndAccountId()
    {
        JwtTokenService service = new(Options.Create(CreateOptions()));
        AuthProviderRecord provider = new()
        {
            Id = "provider-1",
            CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            PersonId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Username = "ada",
            Password = "hash",
            LoginAttempts = 0,
            IsLocked = false,
            RoleName = null,
            AccountId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            SyncScope = Clinic.Domain.Enums.MobileSyncScope.ProviderPanel,
            ScopeVersion = 3
        };

        AccessTokenResult result = service.GenerateAccessToken(provider, DateTimeOffset.UtcNow);
        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);

        Assert.Equal("RECEPTION", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.Role).Value);
        Assert.Equal("provider_panel", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.SyncScope).Value);
        Assert.Equal("3", jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.ScopeVersion).Value);
        Assert.Equal(
            "33333333-3333-3333-3333-333333333333",
            jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.AccountId).Value);
    }

    [Fact]
    public void GenerateCoreSession_BindsCustomerAndProductAndRoundTripsRefresh()
    {
        JwtOptions options = CreateOptions();
        JwtTokenService service = new(Options.Create(options));
        DateTimeOffset issuedAt = DateTimeOffset.UtcNow;
        Guid customerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        const string productId = "dentrooper360";

        CoreSessionTokens session = service.GenerateCoreSession(customerId, productId, issuedAt);
        JwtSecurityToken access = new JwtSecurityTokenHandler().ReadJwtToken(session.AccessToken);
        JwtSecurityToken refresh = new JwtSecurityTokenHandler().ReadJwtToken(session.RefreshToken);

        Assert.Equal(issuedAt.AddHours(6), session.ExpiresAt);
        Assert.Equal(customerId.ToString("D"), session.CustomerId);
        Assert.Equal(productId, session.ProductId);
        Assert.Equal(AuthTokenKinds.Core, access.Claims.Single(claim => claim.Type == SecurityClaimTypes.TokenKind).Value);
        Assert.Equal(AuthTokenKinds.CoreRefresh, refresh.Claims.Single(claim => claim.Type == SecurityClaimTypes.TokenKind).Value);
        Assert.Equal(customerId.ToString("D"), access.Claims.Single(claim => claim.Type == SecurityClaimTypes.CustomerId).Value);
        Assert.Equal(productId, access.Claims.Single(claim => claim.Type == SecurityClaimTypes.ProductId).Value);

        CoreSessionTokens? rotated = service.TryRefreshCoreSession(session.RefreshToken, issuedAt.AddMinutes(1));
        Assert.NotNull(rotated);
        Assert.NotEqual(session.AccessToken, rotated.AccessToken);
        Assert.NotEqual(session.RefreshToken, rotated.RefreshToken);
        Assert.Equal(session.SessionId, rotated.SessionId);
        Assert.Null(service.TryRefreshCoreSession(session.AccessToken, issuedAt.AddMinutes(1)));
    }

    private static JwtOptions CreateOptions() =>
        new()
        {
            Secret = "test-jwt-secret-at-least-32-characters-long",
            Issuer = "Clinic.Api",
            Audience = "Clinic.Mobile",
            AccessTokenLifetimeMinutes = 10,
            CoreAccessTokenLifetimeHours = 6,
            RefreshTokenLifetimeDays = 7
        };
}
