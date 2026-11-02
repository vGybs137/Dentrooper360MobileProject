namespace Dentrooper360SyncService.Sync.Tenant;

public sealed record TenantSyncContext(string CustomerId, string TenantCode, Guid SyncRunId)
{
    public static TenantSyncContext ForTenant(string customerId, string? tenantCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        return new(
            customerId,
            string.IsNullOrWhiteSpace(tenantCode) ? customerId : tenantCode,
            Guid.Empty);
    }

    public TenantSyncContext BeginRun() => this with { SyncRunId = Guid.NewGuid() };
}
