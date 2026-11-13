using Dentrooper360SyncService.Sync.Core.Push.Context;

namespace Dentrooper360SyncService.Sync.Core.Push.Orchestration;

public interface ICorePushSyncOrchestrator
{
    Task<CorePushSyncResult> HandleAsync(Guid customerId, CancellationToken cancellationToken);
}
