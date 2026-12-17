using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;

public interface IPhotoSyncStateStore
{
    PhotoSyncState Read(TenantRegistration registration);

    void Write(TenantRegistration registration, PhotoSyncState state);
}
