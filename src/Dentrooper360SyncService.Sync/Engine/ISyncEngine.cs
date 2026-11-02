using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Tenant;

namespace Dentrooper360SyncService.Sync.Engine;

public interface ISyncEngine
{
    Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken);
}
