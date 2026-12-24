namespace Clinic.Application.Security.Sessions;

public interface IDeviceSessionRepository
{
    Task<DeviceSessionRecord?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken);
}
