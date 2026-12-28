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
        CancellationToken cancellationToken,
        Guid? expectedDeviceId = null);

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

    /// <summary>
    /// Revokes, in one transaction under the registration lock, every device session,
    /// provider session, refresh token and registration recovery credential bound to the registration.
    /// </summary>
    Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken) =>
        Task.FromResult(0);
}
