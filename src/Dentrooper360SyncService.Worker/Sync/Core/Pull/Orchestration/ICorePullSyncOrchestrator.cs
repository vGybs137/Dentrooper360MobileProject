using Dentrooper360SyncService.Sync.Core.Pull.Context;

namespace Dentrooper360SyncService.Sync.Core.Pull.Orchestration;

public interface ICorePullSyncOrchestrator
{
    Task<CorePullSyncResult> HandleAsync(Guid customerId, CancellationToken cancellationToken);
}

public sealed record CorePullSyncResult(
    bool Succeeded,
    bool HasChanges,
    CorePullSyncContext? Context,
    string? ErrorMessage);
