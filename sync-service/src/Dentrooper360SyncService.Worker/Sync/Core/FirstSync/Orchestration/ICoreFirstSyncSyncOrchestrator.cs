using Dentrooper360SyncService.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Sync.Core.FirstSync.Orchestration;

public interface ICoreFirstSyncSyncOrchestrator
{
    Task<CoreFirstSyncSyncResult> HandleAsync(
        TenantRegistration registration,
        Guid customerId,
        CancellationToken cancellationToken);
}
