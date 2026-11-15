using Clinic.Sync.Core.Push.Context;
namespace Clinic.Sync.Core.Push.Abstraction;

public interface ICorePushSyncTableRepository<TSyncEntity>
{
    Task ApplyAsync(CorePushSyncContext context, List<TSyncEntity> syncEntities, CancellationToken cancellationToken = default);
}
