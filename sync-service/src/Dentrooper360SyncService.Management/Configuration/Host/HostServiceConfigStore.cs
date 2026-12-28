using System.Text.Json;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Security;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Management.Configuration.Host;

public sealed class HostServiceConfigStore
{
    private readonly string _rootDirectory;
    private readonly string _serviceName;
    private readonly bool _applyAcl;

    public HostServiceConfigStore(
        string? rootDirectory = null,
        string serviceName = SyncServicePaths.WindowsServiceName,
        bool applyAcl = true)
    {
        _rootDirectory = string.IsNullOrWhiteSpace(rootDirectory)
            ? SyncServicePaths.DefaultRootDirectory
            : rootDirectory;
        _serviceName = serviceName;
        _applyAcl = applyAcl;
    }

    public string RootDirectory => _rootDirectory;

    public HostServiceConfig? TryRead()
    {
        var path = SyncServicePaths.ServiceConfigPath(_rootDirectory);
        if (!File.Exists(path))
        {
            return null;
        }

        HostServiceConfigDto dto;
        try
        {
            dto = JsonSerializer.Deserialize<HostServiceConfigDto>(File.ReadAllText(path), JsonConfig.Options)
                ?? throw new InvalidOperationException("The installed service configuration is empty.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new InvalidOperationException("The installed service configuration could not be read.", ex);
        }

        if (!TryParseMode(dto.DeploymentMode, out var mode))
        {
            throw new InvalidOperationException(
                "The installed service configuration does not contain a deployment mode of OnPremise or Cloud.");
        }

        return new HostServiceConfig
        {
            DeploymentMode = mode,
            Server = dto.Server?.Trim() ?? "",
            Database = dto.Database?.Trim() ?? "",
            RuntimeSqlLogin = dto.RuntimeSqlLogin?.Trim() ?? "",
            ProvisioningSchemaVersion = dto.ProvisioningSchemaVersion,
            ClinicApiUrl = NullIfWhiteSpace(dto.ClinicApiUrl),
            ClinicCustomerId = NullIfWhiteSpace(dto.ClinicCustomerId),
            MaxConcurrentTenants = dto.MaxConcurrentTenants is int max && max > 0 ? max : null,
            SyncIntervalSeconds = dto.SyncIntervalSeconds is int seconds && seconds > 0 ? seconds : null,
            RuntimeSqlSecretPresent = DpapiSecretStore.RuntimeSqlSecretExists(_rootDirectory),
            ClinicApiSecretPresent = DpapiSecretStore.ClinicApiSecretExists(_rootDirectory),
        };
    }

    public void Save(HostServiceConfig config, string? runtimeSqlPassword = null, string? clinicApiKey = null)
    {
        ArgumentNullException.ThrowIfNull(config);

        HostServiceConfig? existing = null;
        try
        {
            existing = TryRead();
        }
        catch (InvalidOperationException)
        {
        }

        Directory.CreateDirectory(_rootDirectory);
        if (config.DeploymentMode == HostDeploymentMode.Cloud)
        {
            TenantLayout.EnsureCloudLayout(_rootDirectory);
        }

        var path = SyncServicePaths.ServiceConfigPath(_rootDirectory);
        var dto = new HostServiceConfigDto
        {
            DeploymentMode = config.DeploymentMode == HostDeploymentMode.Cloud ? "Cloud" : "OnPremise",
            Server = NullIfWhiteSpace(config.Server),
            Database = NullIfWhiteSpace(config.Database),
            RuntimeSqlLogin = NullIfWhiteSpace(config.RuntimeSqlLogin),
            ProvisioningSchemaVersion = config.ProvisioningSchemaVersion,
            ClinicApiUrl = NullIfWhiteSpace(config.ClinicApiUrl),
            ClinicCustomerId = NullIfWhiteSpace(config.ClinicCustomerId),
            MaxConcurrentTenants = config.MaxConcurrentTenants is int max && max > 0 ? max : null,
            SyncIntervalSeconds = config.SyncIntervalSeconds is int seconds && seconds > 0 ? seconds : null,
        };

        var clinicSettingsChanged = existing is null
            || !string.IsNullOrWhiteSpace(clinicApiKey)
            || !string.Equals(existing.ClinicApiUrl ?? "", dto.ClinicApiUrl ?? "", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(existing.ClinicCustomerId ?? "", dto.ClinicCustomerId ?? "", StringComparison.OrdinalIgnoreCase);

        File.WriteAllText(path, JsonSerializer.Serialize(dto, JsonConfig.Options));

        if (!string.IsNullOrWhiteSpace(runtimeSqlPassword))
        {
            DpapiSecretStore.WriteRuntimeSqlPassword(_rootDirectory, runtimeSqlPassword, _serviceName, _applyAcl);
        }

        if (!string.IsNullOrWhiteSpace(clinicApiKey))
        {
            DpapiSecretStore.WriteClinicApiKey(_rootDirectory, clinicApiKey, _serviceName, _applyAcl);
        }

        ClinicRefreshStateStore.ResetIfBlockedOrChanged(_rootDirectory, clinicSettingsChanged);

        if (_applyAcl)
        {
            ProgramDataAcl.Protect(_rootDirectory, isDirectory: true, _serviceName, serviceWritable: true);
            ProgramDataAcl.Protect(path, isDirectory: false, _serviceName);
            ProgramDataAcl.ProtectIfExists(SyncServicePaths.RuntimeSqlSecretPath(_rootDirectory), isDirectory: false, _serviceName);
            ProgramDataAcl.ProtectIfExists(SyncServicePaths.ClinicApiSecretPath(_rootDirectory), isDirectory: false, _serviceName);
            ProgramDataAcl.ProtectIfExists(
                SyncServicePaths.FirstSyncStatePath(_rootDirectory),
                isDirectory: false,
                _serviceName,
                serviceWritable: true);
            ProgramDataAcl.ProtectIfExists(
                SyncServicePaths.TenantsDirectory(_rootDirectory),
                isDirectory: true,
                _serviceName,
                serviceWritable: true);
            ProgramDataAcl.ProtectIfExists(SyncServicePaths.TenantsIndexPath(_rootDirectory), isDirectory: false, _serviceName);
        }
    }

    private static bool TryParseMode(string? value, out HostDeploymentMode mode)
    {
        if (value?.Equals("Cloud", StringComparison.OrdinalIgnoreCase) is true)
        {
            mode = HostDeploymentMode.Cloud;
            return true;
        }

        if (value?.Equals("OnPremise", StringComparison.OrdinalIgnoreCase) is true)
        {
            mode = HostDeploymentMode.OnPremise;
            return true;
        }

        mode = HostDeploymentMode.OnPremise;
        return false;
    }

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
