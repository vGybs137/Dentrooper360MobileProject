using Clinic.Sync.Core.FirstSync.Context;

namespace Clinic.Sync.Core.FirstSync.Orchestration;

public interface ICoreFirstSyncOrchestrator
{
    Task HandleAsync(CoreFirstSyncContext context, CancellationToken cancellationToken);
}
