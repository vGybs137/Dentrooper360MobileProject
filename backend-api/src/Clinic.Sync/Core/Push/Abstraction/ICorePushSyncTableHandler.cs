using Clinic.Sync.Core.Push.Context;

namespace Clinic.Sync.Core.Push.Abstraction;

public interface ICorePushSyncTableHandler
{
    string TableName { get; }

    public Task ProcessAsync(CorePushSyncContext context, CancellationToken cancellationToken);
}
