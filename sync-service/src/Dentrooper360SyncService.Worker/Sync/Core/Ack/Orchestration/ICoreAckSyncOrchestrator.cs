using Dentrooper360SyncService.Worker.Sync.Core.Ack.Context;

namespace Dentrooper360SyncService.Worker.Sync.Core.Ack.Orchestration;

public interface ICoreAckSyncOrchestrator
{
    Task<CoreAckSyncResult> HandleAsync(CoreAckSyncContext context, CancellationToken cancellationToken);
}
