using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Data;

public interface ITenantCoreDatabaseFactory
{
    CoreDatabase GetDatabase(TenantRegistration tenant);

    void Invalidate(string customerId);

    void InvalidateAll();
}
