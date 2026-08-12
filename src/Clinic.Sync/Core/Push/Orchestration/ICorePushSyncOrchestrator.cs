using Clinic.Sync.Core.Push.Context;

namespace Clinic.Sync.Core.Push.Orchestration;

public interface ICorePushSyncOrchestrator
{
    Task HandleAsync(CorePushSyncContext context, CancellationToken cancellationToken);
}
