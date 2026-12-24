namespace Clinic.Application.Security.Sessions;

public interface ICoreSessionRepository
{
    Task<CoreSessionRecord?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken);

    Task<bool> RevokeAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);
}
