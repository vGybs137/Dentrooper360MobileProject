using Clinic.Sync.Core.FirstSync.Context;

namespace Clinic.Sync.Core.FirstSync.Orchestration;

public interface ICoreFirstSyncSyncOrchestrator
{
    Task HandleAsync(CoreFirstSyncSyncContext context, CancellationToken cancellationToken);
}
