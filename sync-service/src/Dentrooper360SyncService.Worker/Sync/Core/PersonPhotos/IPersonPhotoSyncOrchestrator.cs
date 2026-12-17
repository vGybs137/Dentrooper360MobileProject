using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;

public interface IPersonPhotoSyncOrchestrator
{
    Task StartAsync(TenantRegistration registration, Guid customerId, CancellationToken cancellationToken);
}
