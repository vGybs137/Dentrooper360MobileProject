using Clinic.Sync.Core.Pull.Context;

namespace Clinic.Sync.Core.Pull.Orchestration;

public interface ICorePullSyncOrchestrator
{
    Task HandleAsync(CorePullSyncContext context, CancellationToken cancellationToken);
}
