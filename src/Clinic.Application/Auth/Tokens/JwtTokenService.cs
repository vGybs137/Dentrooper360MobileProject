using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Helpers;
using Clinic.Application.Auth.Options;
using Clinic.Application.Security;
using Clinic.Domain.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Application.Auth.Tokens;

public sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _options = options.Value;

    public AccessTokenResult GenerateAccessToken(
        AuthProviderRecord provider,
        DateTimeOffset issuedAt,
        AccessTokenContext? context = null)
    {
        DateTimeOffset expiresAt = issuedAt.AddMinutes(_options.AccessTokenLifetimeMinutes);
        byte[] keyBytes = Encoding.UTF8.GetBytes(_options.Secret);

        SigningCredentials credentials = new(
            new SymmetricSecurityKey(keyBytes),
            SecurityAlgorithms.HmacSha256);

        string role = string.IsNullOrWhiteSpace(provider.RoleName)
            ? ProviderRoleNormalizedNames.Reception
            : provider.RoleName;

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, provider.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(SecurityClaimTypes.CustomerId, provider.CustomerId.ToString()),
            new(SecurityClaimTypes.PersonId, provider.PersonId.ToString()),
            new(SecurityClaimTypes.SyncScope, MobileSyncScopeMapper.ToContract(provider.SyncScope)),
            new(SecurityClaimTypes.ScopeVersion, provider.ScopeVersion.ToString()),
            new(SecurityClaimTypes.Role, role)
        ];

        string? accountId = context?.AccountId
            ?? (provider.AccountId is { } id ? id.ToString() : null);
        if (!string.IsNullOrWhiteSpace(accountId))
            claims.Add(new Claim(SecurityClaimTypes.AccountId, accountId));

        if (!string.IsNullOrWhiteSpace(context?.DeviceId))
            claims.Add(new Claim(SecurityClaimTypes.DeviceId, context.DeviceId));

        if (context?.SessionId is { } sessionId)
            claims.Add(new Claim(SecurityClaimTypes.SessionId, sessionId.ToString()));

        JwtSecurityToken token = new(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new AccessTokenResult
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expiresAt
        };
    }
}
