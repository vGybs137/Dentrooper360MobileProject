namespace Clinic.Application.Security.Sessions;

public interface ICoreSessionRepository
{
    Task<CoreSessionRecord?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken);
}
