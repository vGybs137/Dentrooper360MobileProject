namespace Clinic.Application.Security.Tokens;

public interface ISessionRefreshTokenService
{
    Task<CoreSessionTokens> IssueCoreSessionAsync(
        Guid customerId,
        string productId,
        string? installationId,
        CancellationToken cancellationToken);

    Task<DeviceSessionTokens> IssueDeviceSessionAsync(
        Guid registrationId,
        Guid customerId,
        string productId,
        Guid deviceId,
        CancellationToken cancellationToken);

    Task<SessionRefreshIdentity?> InspectAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken) =>
        Task.FromResult<SessionRefreshIdentity?>(null);

    Task<SessionRefreshInspection> RotateAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken,
        Guid? expectedDeviceId = null);

    Task<SessionRefreshIdentity?> RevokeByRefreshTokenAsync(
        string rawRefreshToken,
        string reason,
        CancellationToken cancellationToken);

    Task<bool> RevokeSessionFamilyAsync(
        Guid sessionId,
        string reason,
        CancellationToken cancellationToken);

    Task<int> RevokeByRegistrationAsync(
        Guid registrationId,
        string reason,
        CancellationToken cancellationToken) =>
        Task.FromResult(0);
}
