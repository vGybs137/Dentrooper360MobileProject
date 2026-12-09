using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Helpers;
using Clinic.Application.Auth.Options;
using Clinic.Application.Auth.Security;
using Clinic.Application.Security;
using Clinic.Contracts.Auth;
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

    public CoreSessionTokens GenerateCoreSession(
        Guid customerId,
        string productId,
        DateTimeOffset issuedAt,
        Guid? sessionId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        if (customerId == Guid.Empty)
            throw new ArgumentException("customerId must be a non-empty GUID.", nameof(customerId));

        return CreateCoreSession(
            customerId.ToString("D"),
            productId.Trim(),
            issuedAt,
            sessionId ?? Guid.NewGuid());
    }

    public SessionRefreshIdentity? TryReadCoreRefresh(string refreshToken) =>
        TryReadRefresh(refreshToken, AuthTokenKinds.CoreRefresh);

    public DeviceSessionTokens GenerateDeviceSession(
        Guid customerId,
        string productId,
        Guid deviceId,
        DateTimeOffset issuedAt,
        Guid? sessionId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        if (customerId == Guid.Empty)
            throw new ArgumentException("customerId must be a non-empty GUID.", nameof(customerId));

        if (deviceId == Guid.Empty)
            throw new ArgumentException("deviceId must be a non-empty GUID.", nameof(deviceId));

        return CreateDeviceSession(
            customerId.ToString("D"),
            productId.Trim(),
            deviceId.ToString("D"),
            issuedAt,
            sessionId ?? Guid.NewGuid());
    }

    public SessionRefreshIdentity? TryReadDeviceRefresh(string refreshToken) =>
        TryReadRefresh(refreshToken, AuthTokenKinds.DeviceRefresh);

    private SessionRefreshIdentity? TryReadRefresh(string refreshToken, string expectedKind)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) || !LooksLikeJwt(refreshToken))
            return null;

        JwtSecurityTokenHandler handler = new();
        JwtSecurityToken unverified;

        try
        {
            unverified = handler.ReadJwtToken(refreshToken);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (SecurityTokenException)
        {
            return null;
        }

        string? tokenKind = Claim(unverified, SecurityClaimTypes.TokenKind);
        if (!string.Equals(tokenKind, expectedKind, StringComparison.Ordinal))
            return null;

        if (!Guid.TryParse(Claim(unverified, SecurityClaimTypes.CustomerId), out Guid customerId) ||
            customerId == Guid.Empty ||
            string.IsNullOrWhiteSpace(Claim(unverified, SecurityClaimTypes.ProductId)))
        {
            return null;
        }

        string productId = Claim(unverified, SecurityClaimTypes.ProductId)!.Trim();
        Guid? deviceId = null;
        if (expectedKind == AuthTokenKinds.DeviceRefresh)
        {
            if (!Guid.TryParse(Claim(unverified, SecurityClaimTypes.DeviceId), out Guid parsedDevice) ||
                parsedDevice == Guid.Empty)
            {
                return null;
            }

            deviceId = parsedDevice;
        }

        if (!Guid.TryParse(Claim(unverified, JwtRegisteredClaimNames.Jti), out Guid tokenId) ||
            tokenId == Guid.Empty ||
            !Guid.TryParse(Claim(unverified, SecurityClaimTypes.SessionId), out Guid sessionId) ||
            sessionId == Guid.Empty)
        {
            return null;
        }

        TokenValidationParameters parameters = expectedKind == AuthTokenKinds.CoreRefresh
            ? CreateCoreValidationParameters(customerId.ToString("D"), productId)
            : CreateAppValidationParameters();

        SecurityToken validated;
        try
        {
            handler.ValidateToken(refreshToken, parameters, out validated);
        }
        catch (SecurityTokenException)
        {
            return null;
        }

        return new SessionRefreshIdentity
        {
            TokenId = tokenId,
            SessionId = sessionId,
            TokenKind = expectedKind,
            CustomerId = customerId,
            ProductId = productId,
            DeviceId = deviceId,
            TokenHash = RefreshTokenGenerator.HashToken(refreshToken),
            ExpiresAt = new DateTimeOffset(DateTime.SpecifyKind(validated.ValidTo, DateTimeKind.Utc))
        };
    }

    private static string? Claim(JwtSecurityToken token, string type) =>
        token.Claims.FirstOrDefault(claim => claim.Type == type)?.Value;

    private CoreSessionTokens CreateCoreSession(
        string customerId,
        string productId,
        DateTimeOffset issuedAt,
        Guid sessionId)
    {
        DateTimeOffset accessExpiresAt = issuedAt.AddHours(_options.CoreAccessTokenLifetimeHours);
        DateTimeOffset refreshExpiresAt = issuedAt.AddDays(_options.RefreshTokenLifetimeDays);
        SigningCredentials credentials = new(
            CoreJwtKeyDeriver.CreateSecurityKey(_options.Secret, customerId, productId),
            SecurityAlgorithms.HmacSha256);

        string accessToken = WriteCoreToken(
            credentials,
            customerId,
            productId,
            AuthTokenKinds.Core,
            sessionId,
            issuedAt,
            accessExpiresAt);

        string refreshToken = WriteCoreToken(
            credentials,
            customerId,
            productId,
            AuthTokenKinds.CoreRefresh,
            sessionId,
            issuedAt,
            refreshExpiresAt);

        return new CoreSessionTokens
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = accessExpiresAt,
            CustomerId = customerId,
            ProductId = productId,
            SessionId = sessionId
        };
    }

    private string WriteCoreToken(
        SigningCredentials credentials,
        string customerId,
        string productId,
        string tokenKind,
        Guid sessionId,
        DateTimeOffset issuedAt,
        DateTimeOffset expiresAt)
    {
        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, customerId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(SecurityClaimTypes.CustomerId, customerId),
            new(SecurityClaimTypes.ProductId, productId),
            new(SecurityClaimTypes.TokenKind, tokenKind),
            new(SecurityClaimTypes.SessionId, sessionId.ToString())
        ];

        JwtSecurityToken token = new(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private DeviceSessionTokens CreateDeviceSession(
        string customerId,
        string productId,
        string deviceId,
        DateTimeOffset issuedAt,
        Guid sessionId)
    {
        DateTimeOffset accessExpiresAt = issuedAt.AddMinutes(_options.AccessTokenLifetimeMinutes);
        DateTimeOffset refreshExpiresAt = issuedAt.AddDays(_options.RefreshTokenLifetimeDays);
        SigningCredentials credentials = new(
            CreateAppSigningKey(),
            SecurityAlgorithms.HmacSha256);

        string accessToken = WriteDeviceToken(
            credentials,
            customerId,
            productId,
            deviceId,
            AuthTokenKinds.Device,
            sessionId,
            issuedAt,
            accessExpiresAt);

        string refreshToken = WriteDeviceToken(
            credentials,
            customerId,
            productId,
            deviceId,
            AuthTokenKinds.DeviceRefresh,
            sessionId,
            issuedAt,
            refreshExpiresAt);

        return new DeviceSessionTokens
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = accessExpiresAt,
            CustomerId = customerId,
            ProductId = productId,
            DeviceId = deviceId,
            SessionId = sessionId
        };
    }

    private string WriteDeviceToken(
        SigningCredentials credentials,
        string customerId,
        string productId,
        string deviceId,
        string tokenKind,
        Guid sessionId,
        DateTimeOffset issuedAt,
        DateTimeOffset expiresAt)
    {
        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, customerId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(SecurityClaimTypes.CustomerId, customerId),
            new(SecurityClaimTypes.ProductId, productId),
            new(SecurityClaimTypes.DeviceId, deviceId),
            new(SecurityClaimTypes.TokenKind, tokenKind),
            new(SecurityClaimTypes.SessionId, sessionId.ToString())
        ];

        JwtSecurityToken token = new(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private SymmetricSecurityKey CreateAppSigningKey() =>
        new(Encoding.UTF8.GetBytes(_options.Secret));

    private TokenValidationParameters CreateAppValidationParameters() =>
        new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _options.Issuer,
            ValidAudience = _options.Audience,
            IssuerSigningKey = CreateAppSigningKey(),
            ClockSkew = TimeSpan.Zero
        };

    private TokenValidationParameters CreateCoreValidationParameters(string customerId, string productId) =>
        new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _options.Issuer,
            ValidAudience = _options.Audience,
            IssuerSigningKey = CoreJwtKeyDeriver.CreateSecurityKey(_options.Secret, customerId, productId),
            ClockSkew = TimeSpan.Zero
        };

    private static bool LooksLikeJwt(string value)
    {
        int dots = 0;
        foreach (char character in value)
        {
            if (character == '.')
                dots++;
            if (dots > 2)
                return false;
        }

        return dots == 2;
    }
}
