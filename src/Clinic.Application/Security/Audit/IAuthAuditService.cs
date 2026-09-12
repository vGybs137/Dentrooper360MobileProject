namespace Clinic.Application.Security.Audit;

/// <summary>
/// Records security-sensitive auth events. Phase 0 uses a no-op; Phase 6 persists.
/// </summary>
public interface IAuthAuditService
{
    Task RecordAsync(AuthAuditEvent auditEvent, CancellationToken cancellationToken);
}
