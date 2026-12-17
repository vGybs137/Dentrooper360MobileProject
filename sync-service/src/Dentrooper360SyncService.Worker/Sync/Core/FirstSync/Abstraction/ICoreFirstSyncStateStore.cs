using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Abstraction;

public interface ICoreFirstSyncStateStore
{
    CoreFirstSyncState Read(TenantRegistration registration);

    void Write(TenantRegistration registration, CoreFirstSyncState state);

    bool IsCompleted(TenantRegistration registration) =>
        Read(registration).Status == CoreFirstSyncStatus.Completed;
}
