using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Sync.Scheduling;

/// <summary>
/// Decides whether a tenant may enter a sync run (license gate, etc.).
/// </summary>
public interface ITenantSyncEligibility
{
    Task<TenantEligibilityResult> EvaluateAsync(TenantRegistration tenant, CancellationToken cancellationToken);
}
