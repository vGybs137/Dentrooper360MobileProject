using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Clinic.Application.Security;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public void GenerateCoreAccessToken_UsesCoreKeyAudience60MinuteLifetimeAndRequiredClaims()
    {
        DateTimeOffset issuedAt = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        ManualTimeProvider clock = new(issuedAt);
        JwtOptions options = TestJwt.CreateOptions();
        JwtTokenService service = new(Options.Create(options), clock);

        Guid sessionId = Guid.NewGuid();
        Guid customerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        AccessTokenResult result = service.GenerateCoreAccessToken(
            sessionId,
            customerId,
            "dentrooper360",
            "install-abc");

        Assert.Equal(issuedAt.AddMinutes(60), result.ExpiresAt);

        JwtSecurityTokenHandler handler = new();
        JwtSecurityToken jwt = handler.ReadJwtToken(result.Token);

        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.Header.Alg);
        Assert.Equal(options.Issuer, jwt.Issuer);
        Assert.Equal(options.CoreAudience, jwt.Audiences.Single());
        Assert.Equal(customerId.ToString("D"), jwt.Subject);
        Assert.Equal(AuthTokenKinds.Core, jwt.Claims.Single(c => c.Type == SecurityClaimTypes.TokenKind).Value);
        Assert.Equal(sessionId.ToString("D"), jwt.Claims.Single(c => c.Type == SecurityClaimTypes.SessionId).Value);
        Assert.Equal(customerId.ToString("D"), jwt.Claims.Single(c => c.Type == SecurityClaimTypes.CustomerId).Value);
        Assert.Equal("dentrooper360", jwt.Claims.Single(c => c.Type == SecurityClaimTypes.ProductId).Value);
        Assert.Equal("install-abc", jwt.Claims.Single(c => c.Type == SecurityClaimTypes.InstallationId).Value);

        handler.ValidateToken(result.Token, BuildValidation(options.CoreSigningKey, options.CoreAudience, clock), out _);
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(result.Token, BuildValidation(options.DeviceSigningKey, options.CoreAudience, clock), out _));
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(result.Token, BuildValidation(options.CoreSigningKey, options.DeviceAudience, clock), out _));
    }

    [Fact]
    public void GenerateDeviceAccessToken_UsesDeviceKeyAudience10MinuteLifetimeAndExcludesProviderClaims()
    {
        DateTimeOffset issuedAt = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        ManualTimeProvider clock = new(issuedAt);
        JwtOptions options = TestJwt.CreateOptions();
        JwtTokenService service = new(Options.Create(options), clock);

        Guid sessionId = Guid.NewGuid();
        Guid registrationId = Guid.NewGuid();
        Guid customerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid deviceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        AccessTokenResult result = service.GenerateDeviceAccessToken(
            sessionId,
            registrationId,
            customerId,
            "dentrooper360",
            deviceId);

        Assert.Equal(issuedAt.AddMinutes(10), result.ExpiresAt);

        JwtSecurityTokenHandler handler = new();
        JwtSecurityToken jwt = handler.ReadJwtToken(result.Token);

        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.Header.Alg);
        Assert.Equal(options.Issuer, jwt.Issuer);
        Assert.Equal(options.DeviceAudience, jwt.Audiences.Single());
        Assert.Equal(deviceId.ToString("D"), jwt.Subject);
        Assert.Equal(AuthTokenKinds.Device, jwt.Claims.Single(c => c.Type == SecurityClaimTypes.TokenKind).Value);
        Assert.Equal(sessionId.ToString("D"), jwt.Claims.Single(c => c.Type == SecurityClaimTypes.SessionId).Value);
        Assert.Equal(registrationId.ToString("D"), jwt.Claims.Single(c => c.Type == SecurityClaimTypes.RegistrationId).Value);
        Assert.Equal(customerId.ToString("D"), jwt.Claims.Single(c => c.Type == SecurityClaimTypes.CustomerId).Value);
        Assert.Equal("dentrooper360", jwt.Claims.Single(c => c.Type == SecurityClaimTypes.ProductId).Value);
        Assert.Equal(deviceId.ToString("D"), jwt.Claims.Single(c => c.Type == SecurityClaimTypes.DeviceId).Value);
        Assert.DoesNotContain(jwt.Claims, c =>
            c.Type is SecurityClaimTypes.Role or SecurityClaimTypes.SyncScope or SecurityClaimTypes.PersonId);

        handler.ValidateToken(result.Token, BuildValidation(options.DeviceSigningKey, options.DeviceAudience, clock), out _);
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(result.Token, BuildValidation(options.CoreSigningKey, options.DeviceAudience, clock), out _));
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(result.Token, BuildValidation(options.DeviceSigningKey, options.CoreAudience, clock), out _));
    }

    [Fact]
    public void JwtOptionsValidator_RejectsSharedKeysShortKeysDuplicateAudiencesAndInvalidLifetimes()
    {
        JwtOptionsValidator validator = new();
        Assert.True(validator.Validate(null, TestJwt.CreateOptions()).Succeeded);

        JwtOptions sharedKeys = new()
        {
            Issuer = TestJwt.Issuer,
            CoreAudience = TestJwt.CoreAudience,
            DeviceAudience = TestJwt.DeviceAudience,
            CoreSigningKey = TestJwt.CoreSigningKey,
            DeviceSigningKey = TestJwt.CoreSigningKey
        };
        Assert.True(validator.Validate(null, sharedKeys).Failed);

        JwtOptions shortKey = new()
        {
            Issuer = TestJwt.Issuer,
            CoreAudience = TestJwt.CoreAudience,
            DeviceAudience = TestJwt.DeviceAudience,
            CoreSigningKey = "too-short",
            DeviceSigningKey = TestJwt.DeviceSigningKey
        };
        Assert.True(validator.Validate(null, shortKey).Failed);

        JwtOptions duplicateAudience = new()
        {
            Issuer = TestJwt.Issuer,
            CoreAudience = TestJwt.CoreAudience,
            DeviceAudience = TestJwt.CoreAudience,
            CoreSigningKey = TestJwt.CoreSigningKey,
            DeviceSigningKey = TestJwt.DeviceSigningKey
        };
        Assert.True(validator.Validate(null, duplicateAudience).Failed);

        JwtOptions invertedProviderLifetimes = new()
        {
            Issuer = TestJwt.Issuer,
            CoreAudience = TestJwt.CoreAudience,
            DeviceAudience = TestJwt.DeviceAudience,
            CoreSigningKey = TestJwt.CoreSigningKey,
            DeviceSigningKey = TestJwt.DeviceSigningKey,
            ProviderSessionInactivityDays = 31,
            ProviderSessionAbsoluteLifetimeDays = 30
        };
        Assert.True(validator.Validate(null, invertedProviderLifetimes).Failed);

        JwtOptions devPlaceholderKeys = new()
        {
            Issuer = TestJwt.Issuer,
            CoreAudience = TestJwt.CoreAudience,
            DeviceAudience = TestJwt.DeviceAudience,
            CoreSigningKey = "dev-only-core-jwt-signing-key-32-bytes-minimum-change-in-production",
            DeviceSigningKey = "dev-only-device-jwt-signing-key-32-bytes-minimum-change-in-production"
        };
        Assert.True(validator.Validate(null, devPlaceholderKeys).Succeeded);
        Assert.True(new JwtOptionsValidator(rejectDevelopmentPlaceholders: true).Validate(null, devPlaceholderKeys).Failed);
    }

    private static TokenValidationParameters BuildValidation(
        string signingKey,
        string audience,
        TimeProvider clock) =>
        new()
        {
            ValidateIssuer = true,
            ValidIssuer = TestJwt.Issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            LifetimeValidator = (nbf, exp, _, _) =>
            {
                DateTime now = clock.GetUtcNow().UtcDateTime;
                return exp is not null && (nbf is null || now >= nbf.Value) && now < exp.Value;
            }
        };
}
