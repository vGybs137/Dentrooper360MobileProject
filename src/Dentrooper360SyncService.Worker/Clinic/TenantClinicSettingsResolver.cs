using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Clinic;

/// <summary>
/// Resolves Clinic BaseUrl/ApiKey/CustomerId for a tenant folder.
/// Cloud tenants require a DPAPI API key in the tenant directory (no shared appsettings fallback).
/// On-premise root layouts may fall back to configuration when <paramref name="allowConfigurationFallback"/> is enabled.
/// </summary>
public sealed class TenantClinicSettingsResolver : ITenantClinicSettingsResolver
{
    private readonly IConfiguration _configuration;
    private readonly bool _allowConfigurationFallback;

    public TenantClinicSettingsResolver(IConfiguration configuration)
        : this(configuration, allowConfigurationFallback: false)
    {
    }

    public TenantClinicSettingsResolver(IConfiguration configuration, bool allowConfigurationFallback)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _configuration = configuration;
        _allowConfigurationFallback = allowConfigurationFallback;
    }

    public TenantClinicSettings Resolve(TenantRegistration tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);

        var apiKey = InstalledServiceSettings.ReadClinicApiKey(tenant.ConfigDirectory);
        if (apiKey is null && _allowConfigurationFallback)
        {
            apiKey = InstalledServiceSettings.NullIfWhiteSpace(_configuration["Clinic:ApiKey"]);
        }

        var baseUrl = InstalledServiceSettings.NullIfWhiteSpace(tenant.ClinicApiUrl);
        if (baseUrl is null && _allowConfigurationFallback)
        {
            baseUrl = InstalledServiceSettings.NullIfWhiteSpace(_configuration["Clinic:BaseUrl"]);
        }

        return new TenantClinicSettings(
            baseUrl,
            apiKey,
            InstalledServiceSettings.TryParseGuid(tenant.CustomerId));
    }
}
