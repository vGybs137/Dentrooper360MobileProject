using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Options;
using Clinic.Application.Security;
using Clinic.Contracts.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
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

        SessionRefreshIdentity? presented = service.TryReadCoreRefresh(session.RefreshToken);
        Assert.NotNull(presented);
        Assert.Equal(session.SessionId, presented.SessionId);
        Assert.Equal(AuthTokenKinds.CoreRefresh, presented.TokenKind);

        CoreSessionTokens rotated = service.GenerateCoreSession(
            customerId,
            productId,
            issuedAt.AddMinutes(1),
            presented.SessionId);
        Assert.NotEqual(session.AccessToken, rotated.AccessToken);
        Assert.NotEqual(session.RefreshToken, rotated.RefreshToken);
        Assert.Equal(session.SessionId, rotated.SessionId);
        Assert.Null(service.TryReadCoreRefresh(session.AccessToken));
    }

    [Fact]
    public void GenerateDeviceSession_BindsCustomerProductAndDeviceAndRoundTripsRefresh()
    {
        JwtOptions options = CreateOptions();
        JwtTokenService service = new(Options.Create(options));
        DateTimeOffset issuedAt = DateTimeOffset.UtcNow;
        Guid customerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid deviceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        const string productId = "dentrooper360";

        DeviceSessionTokens session = service.GenerateDeviceSession(customerId, productId, deviceId, issuedAt);
        JwtSecurityTokenHandler handler = new();
        JwtSecurityToken access = handler.ReadJwtToken(session.AccessToken);
        JwtSecurityToken refresh = handler.ReadJwtToken(session.RefreshToken);

        Assert.Equal(issuedAt.AddMinutes(options.AccessTokenLifetimeMinutes), session.ExpiresAt);
        Assert.Equal(customerId.ToString("D"), session.CustomerId);
        Assert.Equal(productId, session.ProductId);
        Assert.Equal(deviceId.ToString("D"), session.DeviceId);
        Assert.Equal(customerId.ToString("D"), access.Subject);
        Assert.Equal(AuthTokenKinds.Device, access.Claims.Single(claim => claim.Type == SecurityClaimTypes.TokenKind).Value);
        Assert.Equal(AuthTokenKinds.DeviceRefresh, refresh.Claims.Single(claim => claim.Type == SecurityClaimTypes.TokenKind).Value);
        Assert.Equal(customerId.ToString("D"), access.Claims.Single(claim => claim.Type == SecurityClaimTypes.CustomerId).Value);
        Assert.Equal(productId, access.Claims.Single(claim => claim.Type == SecurityClaimTypes.ProductId).Value);
        Assert.Equal(deviceId.ToString("D"), access.Claims.Single(claim => claim.Type == SecurityClaimTypes.DeviceId).Value);
        Assert.Equal(session.SessionId.ToString(), access.Claims.Single(claim => claim.Type == SecurityClaimTypes.SessionId).Value);
        Assert.DoesNotContain(access.Claims, claim => claim.Type is SecurityClaimTypes.Role or SecurityClaimTypes.SyncScope or SecurityClaimTypes.PersonId);

        handler.ValidateToken(session.AccessToken, CreateAppValidationParameters(options), out _);
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(
                session.AccessToken,
                CreateCoreValidationParameters(options, customerId.ToString("D"), productId),
                out _));

        SessionRefreshIdentity? presented = service.TryReadDeviceRefresh(session.RefreshToken);
        Assert.NotNull(presented);
        Assert.Equal(session.SessionId, presented.SessionId);
        Assert.Equal(deviceId, presented.DeviceId);

        DeviceSessionTokens rotated = service.GenerateDeviceSession(
            customerId,
            productId,
            deviceId,
            issuedAt.AddMinutes(1),
            presented.SessionId);
        Assert.NotEqual(session.AccessToken, rotated.AccessToken);
        Assert.NotEqual(session.RefreshToken, rotated.RefreshToken);
        Assert.Equal(session.SessionId, rotated.SessionId);
        Assert.Equal(session.CustomerId, rotated.CustomerId);
        Assert.Equal(session.ProductId, rotated.ProductId);
        Assert.Equal(session.DeviceId, rotated.DeviceId);
        Assert.Null(service.TryReadDeviceRefresh(session.AccessToken));
        Assert.Null(service.TryReadCoreRefresh(session.RefreshToken));

        CoreSessionTokens core = service.GenerateCoreSession(customerId, productId, issuedAt);
        Assert.Null(service.TryReadDeviceRefresh(core.RefreshToken));
    }

    [Fact]
    public void TryReadDeviceRefresh_RejectsExpiredOrForeignSignature()
    {
        JwtOptions options = CreateOptions();
        JwtTokenService service = new(Options.Create(options));
        DateTimeOffset now = DateTimeOffset.UtcNow;
        Guid customerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid deviceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        string expired = WriteDeviceRefresh(
            options.Secret,
            options,
            customerId,
            deviceId,
            now.AddDays(-2),
            now.AddMinutes(-1));
        string foreign = WriteDeviceRefresh(
            "another-jwt-secret-at-least-32-characters",
            options,
            customerId,
            deviceId,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddDays(7));

        Assert.Null(service.TryReadDeviceRefresh(expired));
        Assert.Null(service.TryReadDeviceRefresh(foreign));
        Assert.Null(service.TryReadDeviceRefresh("not-a-jwt"));
    }

    private static string WriteDeviceRefresh(
        string secret,
        JwtOptions options,
        Guid customerId,
        Guid deviceId,
        DateTimeOffset notBefore,
        DateTimeOffset expires)
    {
        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, customerId.ToString("D")),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(SecurityClaimTypes.CustomerId, customerId.ToString("D")),
            new(SecurityClaimTypes.ProductId, "dentrooper360"),
            new(SecurityClaimTypes.DeviceId, deviceId.ToString("D")),
            new(SecurityClaimTypes.TokenKind, AuthTokenKinds.DeviceRefresh),
            new(SecurityClaimTypes.SessionId, Guid.NewGuid().ToString())
        ];

        JwtSecurityToken token = new(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: notBefore.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static TokenValidationParameters CreateAppValidationParameters(JwtOptions options) =>
        new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = options.Issuer,
            ValidAudience = options.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Secret)),
            ClockSkew = TimeSpan.Zero
        };

    private static TokenValidationParameters CreateCoreValidationParameters(
        JwtOptions options,
        string customerId,
        string productId) =>
        new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = options.Issuer,
            ValidAudience = options.Audience,
            IssuerSigningKey = CoreJwtKeyDeriver.CreateSecurityKey(options.Secret, customerId, productId),
            ClockSkew = TimeSpan.Zero
        };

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
