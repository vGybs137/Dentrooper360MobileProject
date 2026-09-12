using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Helpers;
using Clinic.Application.Auth.Options;
using Clinic.Application.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Application.Auth.Tokens;

public sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _options = options.Value;

    public AccessTokenResult GenerateAccessToken(AuthProviderRecord provider, DateTimeOffset issuedAt)
    {
        DateTimeOffset expiresAt = issuedAt.AddMinutes(_options.AccessTokenLifetimeMinutes);
        byte[] keyBytes = Encoding.UTF8.GetBytes(_options.Secret);

        SigningCredentials credentials = new(
            new SymmetricSecurityKey(keyBytes),
            SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, provider.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(SecurityClaimTypes.CustomerId, provider.CustomerId.ToString()),
            new(SecurityClaimTypes.PersonId, provider.PersonId.ToString()),
            new(SecurityClaimTypes.SyncScope, MobileSyncScopeMapper.ToContract(provider.SyncScope)),
            new(SecurityClaimTypes.ScopeVersion, provider.ScopeVersion.ToString())
        ];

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
