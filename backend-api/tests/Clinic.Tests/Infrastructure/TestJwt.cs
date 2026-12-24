using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Clinic.Application.Security;
using Clinic.Application.Security.Options;
using Clinic.Contracts.Auth;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Tests.Infrastructure;

public static class TestJwt
{
    public const string CoreSigningKey = "test-core-jwt-signing-key-at-least-32-bytes-hs256";
    public const string DeviceSigningKey = "test-device-jwt-signing-key-at-least-32-bytes-hs256";
    public const string Issuer = "Clinic.Api";
    public const string CoreAudience = "Clinic.Core";
    public const string DeviceAudience = "Clinic.Device";

    public static JwtOptions CreateOptions() =>
        new()
        {
            Issuer = Issuer,
            CoreAudience = CoreAudience,
            DeviceAudience = DeviceAudience,
            CoreSigningKey = CoreSigningKey,
            DeviceSigningKey = DeviceSigningKey,
            CoreAccessTokenLifetimeMinutes = 60,
            CoreRefreshInactivityDays = 90,
            DeviceAccessTokenLifetimeMinutes = 10,
            DeviceRefreshInactivityDays = 30,
            ProviderSessionInactivityDays = 7,
            ProviderSessionAbsoluteLifetimeDays = 30,
            RegistrationRecoveryInactivityDays = 365
        };

    /// <summary>
    /// Creates a legacy provider-shaped JWT for negative tests verifying legacy provider JWT rejection.
    /// </summary>
    public static string CreateLegacyProviderJwt(
        string? customerId = null,
        string providerId = "test-provider",
        string signingKey = DeviceSigningKey,
        string audience = DeviceAudience)
    {
        SigningCredentials credentials = new(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, providerId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("D")),
            new(SecurityClaimTypes.CustomerId, customerId ?? Guid.NewGuid().ToString("D")),
            new(SecurityClaimTypes.SyncScope, MobileSyncScopeCodes.FullClinic),
            new(SecurityClaimTypes.ScopeVersion, "1"),
            new(SecurityClaimTypes.Role, "RECEPTION")
        ];

        JwtSecurityToken token = new(
            issuer: Issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static string CreateUnpersistedDevice(
        Guid customerId,
        Guid deviceId,
        Guid? sessionId = null,
        Guid? registrationId = null,
        string productId = "dentrooper360",
        string signingKey = DeviceSigningKey,
        string audience = DeviceAudience,
        string issuer = Issuer,
        string tokenKind = AuthTokenKinds.Device,
        DateTimeOffset? notBefore = null,
        DateTimeOffset? expiresAt = null)
    {
        SigningCredentials credentials = new(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        string deviceText = deviceId.ToString("D");

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, deviceText),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("D")),
            new(SecurityClaimTypes.TokenKind, tokenKind),
            new(SecurityClaimTypes.SessionId, (sessionId ?? Guid.NewGuid()).ToString("D")),
            new(SecurityClaimTypes.RegistrationId, (registrationId ?? Guid.NewGuid()).ToString("D")),
            new(SecurityClaimTypes.CustomerId, customerId.ToString("D")),
            new(SecurityClaimTypes.ProductId, productId),
            new(SecurityClaimTypes.DeviceId, deviceText)
        ];

        JwtSecurityToken token = new(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: (notBefore ?? now.AddMinutes(-1)).UtcDateTime,
            expires: (expiresAt ?? now.AddMinutes(10)).UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static string CreateUnpersistedCore(
        Guid customerId,
        Guid? sessionId = null,
        string productId = "dentrooper360",
        string? installationId = null,
        string signingKey = CoreSigningKey,
        string audience = CoreAudience,
        string issuer = Issuer,
        string tokenKind = AuthTokenKinds.Core,
        DateTimeOffset? notBefore = null,
        DateTimeOffset? expiresAt = null)
    {
        SigningCredentials credentials = new(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        string customerText = customerId.ToString("D");

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, customerText),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("D")),
            new(SecurityClaimTypes.TokenKind, tokenKind),
            new(SecurityClaimTypes.SessionId, (sessionId ?? Guid.NewGuid()).ToString("D")),
            new(SecurityClaimTypes.CustomerId, customerText),
            new(SecurityClaimTypes.ProductId, productId)
        ];

        if (!string.IsNullOrWhiteSpace(installationId))
            claims.Add(new Claim(SecurityClaimTypes.InstallationId, installationId));

        JwtSecurityToken token = new(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: (notBefore ?? now.AddMinutes(-1)).UtcDateTime,
            expires: (expiresAt ?? now.AddMinutes(60)).UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
