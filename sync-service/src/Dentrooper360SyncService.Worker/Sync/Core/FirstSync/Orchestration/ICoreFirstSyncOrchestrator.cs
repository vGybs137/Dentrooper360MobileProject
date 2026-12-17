using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Orchestration;

public interface ICoreFirstSyncOrchestrator
{
    Task<CoreFirstSyncResult> HandleAsync(
        TenantRegistration registration,
        Guid customerId,
        CancellationToken cancellationToken);
}
