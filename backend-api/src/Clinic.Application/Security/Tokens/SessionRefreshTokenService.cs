using Clinic.Application.Security.Options;
using Clinic.Application.Security.Sessions;
using Clinic.Contracts.Auth;
using Microsoft.Extensions.Options;

namespace Clinic.Application.Security.Tokens;

public sealed class SessionRefreshTokenService : ISessionRefreshTokenService
{
    private readonly ISessionRefreshTokenRepository _repository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtOptions _jwt;
    private readonly TimeProvider _timeProvider;

    public SessionRefreshTokenService(
        ISessionRefreshTokenRepository repository,
        IJwtTokenService jwtTokenService,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _jwtTokenService = jwtTokenService;
        _jwt = jwtOptions.Value;
        _timeProvider = timeProvider;
    }

    public async Task<CoreSessionTokens> IssueCoreSessionAsync(
        Guid customerId,
        string productId,
        string? installationId,
        CancellationToken cancellationToken)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("CustomerId must not be empty.", nameof(customerId));
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        string normalizedProductId = productId.Trim();
        string? normalizedInstallationId = string.IsNullOrWhiteSpace(installationId)
            ? null
            : installationId.Trim();

        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset refreshExpiresAt = now.AddDays(_jwt.CoreRefreshInactivityDays);
        Guid sessionId = Guid.NewGuid();
        string rawRefreshToken = RefreshTokenGenerator.GenerateOpaqueToken();
        string refreshHash = RefreshTokenGenerator.HashToken(rawRefreshToken);

        CoreSessionRecord session = new()
        {
            Id = sessionId,
            CustomerId = customerId,
            ProductId = normalizedProductId,
            InstallationId = normalizedInstallationId,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = refreshExpiresAt
        };

        SessionRefreshTokenRecord tokenRecord = new()
        {
            Id = Guid.NewGuid(),
            TokenKind = AuthTokenKinds.CoreRefresh,
            SessionId = sessionId,
            CoreSessionId = sessionId,
            CustomerId = customerId,
            ProductId = normalizedProductId,
            InstallationId = normalizedInstallationId,
            TokenHash = refreshHash,
            CreatedAt = now,
            ExpiresAt = refreshExpiresAt
        };

        await _repository.CreateCoreSessionAsync(session, tokenRecord, cancellationToken);

        AccessTokenResult access = _jwtTokenService.GenerateCoreAccessToken(
            sessionId,
            customerId,
            normalizedProductId,
            normalizedInstallationId);

        return new CoreSessionTokens
        {
            AccessToken = access.Token,
            ExpiresAt = access.ExpiresAt,
            RefreshToken = rawRefreshToken,
            RefreshExpiresAt = refreshExpiresAt,
            CustomerId = customerId.ToString("D"),
            ProductId = normalizedProductId,
            InstallationId = normalizedInstallationId,
            SessionId = sessionId
        };
    }

    public async Task<DeviceSessionTokens> IssueDeviceSessionAsync(
        Guid registrationId,
        Guid customerId,
        string productId,
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        if (registrationId == Guid.Empty)
            throw new ArgumentException("RegistrationId must not be empty.", nameof(registrationId));
        if (customerId == Guid.Empty)
            throw new ArgumentException("CustomerId must not be empty.", nameof(customerId));
        if (deviceId == Guid.Empty)
            throw new ArgumentException("DeviceId must not be empty.", nameof(deviceId));
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        string normalizedProductId = productId.Trim();
        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset refreshExpiresAt = now.AddDays(_jwt.DeviceRefreshInactivityDays);
        Guid sessionId = Guid.NewGuid();
        string rawRefreshToken = RefreshTokenGenerator.GenerateOpaqueToken();
        string refreshHash = RefreshTokenGenerator.HashToken(rawRefreshToken);

        DeviceSessionRecord session = new()
        {
            Id = sessionId,
            DevicePairingId = registrationId,
            CustomerId = customerId,
            ProductId = normalizedProductId,
            DeviceId = deviceId,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = refreshExpiresAt
        };

        SessionRefreshTokenRecord tokenRecord = new()
        {
            Id = Guid.NewGuid(),
            TokenKind = AuthTokenKinds.DeviceRefresh,
            SessionId = sessionId,
            DeviceSessionId = sessionId,
            DevicePairingId = registrationId,
            CustomerId = customerId,
            ProductId = normalizedProductId,
            DeviceId = deviceId,
            TokenHash = refreshHash,
            CreatedAt = now,
            ExpiresAt = refreshExpiresAt
        };

        await _repository.CreateDeviceSessionAsync(session, tokenRecord, cancellationToken);

        AccessTokenResult access = _jwtTokenService.GenerateDeviceAccessToken(
            sessionId,
            registrationId,
            customerId,
            normalizedProductId,
            deviceId);

        return new DeviceSessionTokens
        {
            AccessToken = access.Token,
            ExpiresAt = access.ExpiresAt,
            RefreshToken = rawRefreshToken,
            RefreshExpiresAt = refreshExpiresAt,
            CustomerId = customerId.ToString("D"),
            ProductId = normalizedProductId,
            DeviceId = deviceId.ToString("D"),
            SessionId = sessionId,
            RegistrationId = registrationId
        };
    }

    public Task<SessionRefreshIdentity?> InspectAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken)
    {
        if (!RefreshTokenGenerator.IsWellFormedOpaqueToken(rawRefreshToken))
            return Task.FromResult<SessionRefreshIdentity?>(null);

        string tokenHash = RefreshTokenGenerator.HashToken(rawRefreshToken);
        return _repository.InspectByHashAsync(tokenHash, cancellationToken);
    }

    public async Task<SessionRefreshInspection> RotateAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken,
        Guid? expectedDeviceId = null)
    {
        if (!RefreshTokenGenerator.IsWellFormedOpaqueToken(rawRefreshToken))
        {
            return new SessionRefreshInspection
            {
                Status = SessionRefreshStatus.Invalid
            };
        }

        string tokenHash = RefreshTokenGenerator.HashToken(rawRefreshToken);
        string replacementRawToken = RefreshTokenGenerator.GenerateOpaqueToken();
        string replacementHash = RefreshTokenGenerator.HashToken(replacementRawToken);
        Guid replacementId = Guid.NewGuid();
        DateTimeOffset now = _timeProvider.GetUtcNow();

        SessionRefreshInspection rotated = await _repository.RotateByHashAsync(
            tokenHash,
            now,
            TimeSpan.FromDays(_jwt.CoreRefreshInactivityDays),
            TimeSpan.FromDays(_jwt.DeviceRefreshInactivityDays),
            replacementId,
            replacementHash,
            cancellationToken,
            expectedDeviceId);

        if (rotated.Status != SessionRefreshStatus.Rotated || rotated.Identity is null)
            return rotated;

        SessionRefreshIdentity identity = rotated.Identity;
        AccessTokenResult access;

        if (string.Equals(identity.TokenKind, AuthTokenKinds.CoreRefresh, StringComparison.Ordinal))
        {
            access = _jwtTokenService.GenerateCoreAccessToken(
                identity.SessionId,
                identity.CustomerId,
                identity.ProductId,
                identity.InstallationId);
        }
        else if (string.Equals(identity.TokenKind, AuthTokenKinds.DeviceRefresh, StringComparison.Ordinal) &&
                 identity.RegistrationId is Guid registrationId &&
                 identity.DeviceId is Guid deviceId)
        {
            access = _jwtTokenService.GenerateDeviceAccessToken(
                identity.SessionId,
                registrationId,
                identity.CustomerId,
                identity.ProductId,
                deviceId);
        }
        else
        {
            return new SessionRefreshInspection
            {
                Status = SessionRefreshStatus.Invalid
            };
        }

        return new SessionRefreshInspection
        {
            Status = SessionRefreshStatus.Rotated,
            Identity = identity,
            AccessToken = access.Token,
            AccessExpiresAt = access.ExpiresAt,
            RefreshToken = replacementRawToken,
            RefreshExpiresAt = identity.SessionExpiresAt
        };
    }

    public async Task<SessionRefreshIdentity?> RevokeByRefreshTokenAsync(
        string rawRefreshToken,
        string reason,
        CancellationToken cancellationToken)
    {
        if (!RefreshTokenGenerator.IsWellFormedOpaqueToken(rawRefreshToken))
            return null;

        string tokenHash = RefreshTokenGenerator.HashToken(rawRefreshToken);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        return await _repository.RevokeFamilyByRefreshHashAsync(
            tokenHash,
            now,
            reason,
            cancellationToken);
    }

    public Task<bool> RevokeSessionFamilyAsync(
        Guid sessionId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (sessionId == Guid.Empty)
            return Task.FromResult(false);

        return _repository.RevokeFamilyBySessionIdAsync(
            sessionId,
            _timeProvider.GetUtcNow(),
            reason,
            cancellationToken);
    }

    public Task<int> RevokeByRegistrationAsync(
        Guid registrationId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (registrationId == Guid.Empty)
            return Task.FromResult(0);

        return _repository.RevokeByRegistrationAsync(
            registrationId,
            _timeProvider.GetUtcNow(),
            reason,
            cancellationToken);
    }
}
