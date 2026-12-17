using Clinic.Sync.Mobile.Push.Context;

namespace Clinic.Sync.Mobile.Push.Orchestration;

public interface IMobilePushSyncOrchestrator
{
    Task HandleAsync(MobilePushSyncContext context, CancellationToken cancellationToken);
}
