namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Orchestration;

public interface ICorePullSyncOrchestrator
{
    Task<CorePullSyncResult> HandleAsync(Guid customerId, CancellationToken cancellationToken);
}
