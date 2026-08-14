using Clinic.Sync.Core.Pull.Context;

namespace Clinic.Sync.Core.Pull.Abstraction;

public interface ICorePullSyncTableHandler
{
    string TableName { get; }

    Task ProcessAsync(CorePullSyncContext context, CancellationToken cancellationToken);
}
