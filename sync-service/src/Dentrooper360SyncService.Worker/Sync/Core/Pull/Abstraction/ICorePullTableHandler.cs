using Dentrooper360SyncService.Worker.Sync.Core.Pull.Context;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Abstraction;

public interface ICorePullTableHandler
{
    string TableName { get; }

    Task ProcessAsync(CorePullSyncContext context, CancellationToken cancellationToken);
}
