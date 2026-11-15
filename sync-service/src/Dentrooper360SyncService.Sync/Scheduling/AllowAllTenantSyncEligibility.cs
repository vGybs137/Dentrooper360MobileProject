using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Sync.Scheduling;

public sealed class AllowAllTenantSyncEligibility : ITenantSyncEligibility
{
    public Task<TenantEligibilityResult> EvaluateAsync(
        TenantRegistration tenant,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        return Task.FromResult(TenantEligibilityResult.Allow(tenant.CustomerId, tenant.TenantCode));
    }
}
