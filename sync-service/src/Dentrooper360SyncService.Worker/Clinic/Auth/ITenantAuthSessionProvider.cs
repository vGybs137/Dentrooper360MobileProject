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

    /// <summary>
    /// Best-effort server revocation, then local invalidation. Local reset still
    /// proceeds when the network call fails.
    /// </summary>
    Task RemoveAsync(string customerId, CancellationToken cancellationToken = default)
    {
        Remove(customerId);
        return Task.CompletedTask;
    }

    void Clear();

    Task ClearAsync(CancellationToken cancellationToken = default)
    {
        Clear();
        return Task.CompletedTask;
    }
}
