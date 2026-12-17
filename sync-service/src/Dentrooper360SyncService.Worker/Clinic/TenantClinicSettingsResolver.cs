using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Clinic;

/// <summary>
/// Resolves the clinic URL and key for a tenant. A value stored for that tenant wins.
/// When the tenant has no accepted URL or key, <c>Clinic:BaseUrl</c> and <c>Clinic:ApiKey</c>
/// from application configuration are used. The key comes from <c>X_API_KEY</c> or
/// <c>Clinic__ApiKey</c>, not from source. No compiled secret is substituted.
/// </summary>
public sealed class TenantClinicSettingsResolver : ITenantClinicSettingsResolver
{
    private readonly IConfiguration? _configuration;

    public TenantClinicSettingsResolver()
    {
    }

    public TenantClinicSettingsResolver(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _configuration = configuration;
    }

    public TenantClinicSettings Resolve(TenantRegistration tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);

        return new TenantClinicSettings(
            ClinicEndpoint.Accept(tenant.ClinicApiUrl)
                ?? ClinicEndpoint.Accept(_configuration?["Clinic:BaseUrl"]),
            InstalledServiceSettings.ReadClinicApiKey(tenant.ConfigDirectory)
                ?? InstalledServiceSettings.NullIfWhiteSpace(_configuration?["Clinic:ApiKey"]),
            InstalledServiceSettings.TryParseGuid(tenant.CustomerId));
    }
}
