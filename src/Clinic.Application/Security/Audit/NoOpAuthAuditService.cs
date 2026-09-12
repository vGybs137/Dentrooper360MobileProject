using Clinic.Application.Security.Audit;

namespace Clinic.Application.Security.Audit;

/// <summary>
/// Phase 0 placeholder. Phase 6 persists to <c>auth_audit_logs</c>.
/// </summary>
public sealed class NoOpAuthAuditService : IAuthAuditService
{
    public Task RecordAsync(AuthAuditEvent auditEvent, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
