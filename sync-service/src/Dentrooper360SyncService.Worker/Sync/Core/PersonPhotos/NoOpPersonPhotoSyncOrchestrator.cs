using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;

public sealed class NoOpPersonPhotoSyncOrchestrator : IPersonPhotoSyncOrchestrator
{
    public Task StartAsync(TenantRegistration registration, Guid customerId, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
