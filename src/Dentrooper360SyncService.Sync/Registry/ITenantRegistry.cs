namespace Dentrooper360SyncService.Sync.Registry;

/// <summary>
/// Provides a reload-safe view of configured tenants for scheduling.
/// </summary>
public interface ITenantRegistry
{
    /// <summary>
    /// Returns the current snapshot of enabled tenants with usable database configuration.
    /// </summary>
    IReadOnlyList<TenantRegistration> GetEnabledTenants();

    /// <summary>
    /// Returns every registration from the latest successful load, including disabled entries.
    /// </summary>
    IReadOnlyList<TenantRegistration> GetAllTenants();

    /// <summary>
    /// Forces a reload from the backing store. Implementations that watch files may also reload automatically.
    /// </summary>
    void Reload();
}
