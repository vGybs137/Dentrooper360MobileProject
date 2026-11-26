using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Clinic;

/// <summary>
/// Resolves clinic settings for a tenant folder.
/// Every tenant uses <see cref="SharedClinicApiUrl"/> and <see cref="SharedClinicApiKey"/>.
/// </summary>
public sealed class TenantClinicSettingsResolver : ITenantClinicSettingsResolver
{
    public TenantClinicSettings Resolve(TenantRegistration tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);

        return new TenantClinicSettings(
            SharedClinicApiUrl.Value,
            SharedClinicApiKey.Value,
            InstalledServiceSettings.TryParseGuid(tenant.CustomerId));
    }
}
