namespace Clinic.Application.Security.Sessions;

public interface IDeviceSessionRepository
{
    Task<DeviceSessionRecord?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken);

    Task<bool> RevokeAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);

    Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);
}
