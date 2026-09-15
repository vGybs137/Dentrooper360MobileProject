namespace Clinic.Application.Security.Audit;

/// <summary>
/// Records security-sensitive auth events to durable storage (or a test double).
/// </summary>
public interface IAuthAuditService
{
    Task RecordAsync(AuthAuditEvent auditEvent, CancellationToken cancellationToken);
}
