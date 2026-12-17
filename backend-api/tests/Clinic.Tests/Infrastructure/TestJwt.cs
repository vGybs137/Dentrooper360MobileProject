using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security;
using Clinic.Contracts.Auth;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Tests.Infrastructure;

public static class TestJwt
{
    public const string Secret = "test-jwt-secret-at-least-32-characters-long";
    public const string Issuer = "Clinic.Api";
    public const string Audience = "Clinic.Mobile";

    public static string Create(
        string? customerId = null,
        string providerId = "test-provider",
        string syncScope = MobileSyncScopeCodes.FullClinic,
        string role = "RECEPTION",
        int scopeVersion = 1)
    {
        SigningCredentials credentials = new(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret)),
            SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, providerId),
            new(SecurityClaimTypes.CustomerId, customerId ?? Guid.Empty.ToString()),
            new(SecurityClaimTypes.SyncScope, syncScope),
            new(SecurityClaimTypes.ScopeVersion, scopeVersion.ToString()),
            new(SecurityClaimTypes.Role, role)
        ];

        JwtSecurityToken token = new(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static string CreateDevice(Guid customerId, Guid deviceId, string productId = "dentrooper360")
    {
        SigningCredentials credentials = new(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret)),
            SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, customerId.ToString("D")),
            new(SecurityClaimTypes.CustomerId, customerId.ToString("D")),
            new(SecurityClaimTypes.ProductId, productId),
            new(SecurityClaimTypes.DeviceId, deviceId.ToString("D")),
            new(SecurityClaimTypes.TokenKind, AuthTokenKinds.Device),
            new(SecurityClaimTypes.SessionId, Guid.NewGuid().ToString())
        ];

        JwtSecurityToken token = new(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static string CreateCore(
        string customerId,
        string productId = "dentrooper360",
        string tokenKind = AuthTokenKinds.Core)
    {
        SigningCredentials credentials = new(
            CoreJwtKeyDeriver.CreateSecurityKey(Secret, customerId, productId),
            SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, customerId),
            new(SecurityClaimTypes.CustomerId, customerId),
            new(SecurityClaimTypes.ProductId, productId),
            new(SecurityClaimTypes.TokenKind, tokenKind),
            new(SecurityClaimTypes.SessionId, Guid.NewGuid().ToString())
        ];

        JwtSecurityToken token = new(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
