using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

/// <summary>
/// Provides isolated Clinic auth sessions keyed by customer id.
/// </summary>
public interface ITenantAuthSessionProvider
{
    ICoreAuthSessionService GetOrCreate(TenantRegistration tenant);

    bool TryGet(string customerId, out ICoreAuthSessionService? session);

    void Remove(string customerId);

    void Clear();
}
