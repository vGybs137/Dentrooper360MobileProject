using Clinic.Sync.Mobile.Push.Context;

namespace Clinic.Sync.Mobile.Push.Abstraction;

public interface IMobilePushSyncOutboxRepository
{
    Task EnqueueAsync(MobilePushSyncContext context, CancellationToken cancellationToken);
}
