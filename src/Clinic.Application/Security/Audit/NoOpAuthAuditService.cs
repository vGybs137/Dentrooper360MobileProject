using Clinic.Application.Security.Audit;

namespace Clinic.Application.Security.Audit;

/// <summary>
/// Fallback when Infrastructure is not registered. Production uses EfAuthAuditService.
/// </summary>
public sealed class NoOpAuthAuditService : IAuthAuditService
{
    public Task RecordAsync(AuthAuditEvent auditEvent, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
