using Clinic.Application.Security.Sessions;

namespace Clinic.Application.Security.Tokens;

public interface ISessionRefreshTokenRepository
{
    Task CreateCoreSessionAsync(
        CoreSessionRecord session,
        SessionRefreshTokenRecord initialRefreshToken,
        CancellationToken cancellationToken);

    Task CreateDeviceSessionAsync(
        DeviceSessionRecord session,
        SessionRefreshTokenRecord initialRefreshToken,
        CancellationToken cancellationToken);

    Task<SessionRefreshIdentity?> InspectByHashAsync(
        string tokenHash,
        CancellationToken cancellationToken) =>
        Task.FromResult<SessionRefreshIdentity?>(null);

    Task<SessionRefreshInspection> RotateByHashAsync(
        string tokenHash,
        DateTimeOffset nowUtc,
        TimeSpan coreRefreshInactivity,
        TimeSpan deviceRefreshInactivity,
        Guid replacementTokenId,
        string replacementTokenHash,
        CancellationToken cancellationToken);

    Task<SessionRefreshIdentity?> RevokeFamilyByRefreshHashAsync(
        string tokenHash,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);

    Task<bool> RevokeFamilyBySessionIdAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);

    Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken) =>
        Task.FromResult(0);
}
