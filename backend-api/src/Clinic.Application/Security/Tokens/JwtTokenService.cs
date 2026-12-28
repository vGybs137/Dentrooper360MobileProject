using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Clinic.Application.Security.Options;
using Clinic.Contracts.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Application.Security.Tokens;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _jwt;
    private readonly TimeProvider _timeProvider;
    private readonly SigningCredentials _coreSigningCredentials;
    private readonly SigningCredentials _deviceSigningCredentials;

    public JwtTokenService(IOptions<JwtOptions> jwtOptions, TimeProvider timeProvider)
    {
        _jwt = jwtOptions.Value;
        _timeProvider = timeProvider;

        SymmetricSecurityKey coreKey = new(Encoding.UTF8.GetBytes(_jwt.CoreSigningKey));
        _coreSigningCredentials = new SigningCredentials(coreKey, SecurityAlgorithms.HmacSha256);

        SymmetricSecurityKey deviceKey = new(Encoding.UTF8.GetBytes(_jwt.DeviceSigningKey));
        _deviceSigningCredentials = new SigningCredentials(deviceKey, SecurityAlgorithms.HmacSha256);
    }

    public AccessTokenResult GenerateCoreAccessToken(
        Guid sessionId,
        Guid customerId,
        string productId,
        string? installationId = null)
    {
        if (sessionId == Guid.Empty)
            throw new ArgumentException("SessionId must not be empty.", nameof(sessionId));
        if (customerId == Guid.Empty)
            throw new ArgumentException("CustomerId must not be empty.", nameof(customerId));
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset expiresAt = now.AddMinutes(_jwt.CoreAccessTokenLifetimeMinutes);
        string customerText = customerId.ToString("D");

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, customerText),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("D")),
            new(SecurityClaimTypes.TokenKind, AuthTokenKinds.Core),
            new(SecurityClaimTypes.SessionId, sessionId.ToString("D")),
            new(SecurityClaimTypes.CustomerId, customerText),
            new(SecurityClaimTypes.ProductId, productId.Trim())
        ];

        if (!string.IsNullOrWhiteSpace(installationId))
            claims.Add(new Claim(SecurityClaimTypes.InstallationId, installationId.Trim()));

        JwtSecurityToken token = new(
            issuer: _jwt.Issuer,
            audience: _jwt.CoreAudience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: _coreSigningCredentials);

        return new AccessTokenResult
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expiresAt
        };
    }

    public AccessTokenResult GenerateDeviceAccessToken(
        Guid sessionId,
        Guid registrationId,
        Guid customerId,
        string productId,
        Guid deviceId)
    {
        if (sessionId == Guid.Empty)
            throw new ArgumentException("SessionId must not be empty.", nameof(sessionId));
        if (registrationId == Guid.Empty)
            throw new ArgumentException("RegistrationId must not be empty.", nameof(registrationId));
        if (customerId == Guid.Empty)
            throw new ArgumentException("CustomerId must not be empty.", nameof(customerId));
        if (deviceId == Guid.Empty)
            throw new ArgumentException("DeviceId must not be empty.", nameof(deviceId));
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset expiresAt = now.AddMinutes(_jwt.DeviceAccessTokenLifetimeMinutes);
        string deviceText = deviceId.ToString("D");

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, deviceText),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("D")),
            new(SecurityClaimTypes.TokenKind, AuthTokenKinds.Device),
            new(SecurityClaimTypes.SessionId, sessionId.ToString("D")),
            new(SecurityClaimTypes.RegistrationId, registrationId.ToString("D")),
            new(SecurityClaimTypes.CustomerId, customerId.ToString("D")),
            new(SecurityClaimTypes.ProductId, productId.Trim()),
            new(SecurityClaimTypes.DeviceId, deviceText)
        ];

        JwtSecurityToken token = new(
            issuer: _jwt.Issuer,
            audience: _jwt.DeviceAudience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: _deviceSigningCredentials);

        return new AccessTokenResult
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expiresAt
        };
    }
}
