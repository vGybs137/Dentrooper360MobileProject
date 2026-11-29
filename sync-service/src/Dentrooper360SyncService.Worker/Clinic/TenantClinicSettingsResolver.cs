using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Clinic;

/// <summary>
/// Resolves the clinic URL stored on the tenant and the key stored in that tenant folder.
/// A missing URL or key leaves the tenant unconfigured. No compiled secret is substituted.
/// </summary>
public sealed class TenantClinicSettingsResolver : ITenantClinicSettingsResolver
{
    public TenantClinicSettings Resolve(TenantRegistration tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);

        return new TenantClinicSettings(
            ClinicEndpoint.Accept(tenant.ClinicApiUrl),
            InstalledServiceSettings.ReadClinicApiKey(tenant.ConfigDirectory),
            InstalledServiceSettings.TryParseGuid(tenant.CustomerId));
    }
}
