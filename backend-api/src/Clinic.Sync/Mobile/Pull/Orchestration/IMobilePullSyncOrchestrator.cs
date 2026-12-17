using Clinic.Sync.Mobile.Pull.Context;

namespace Clinic.Sync.Mobile.Pull.Orchestration;

public interface IMobilePullSyncOrchestrator
{
    Task HandleAsync(MobilePullSyncContext context, CancellationToken cancellationToken);
}
