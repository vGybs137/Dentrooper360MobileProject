using System.Text.Json;
using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Security;
using Dentrooper360SyncService.Sync.FirstSync;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Management.Configuration.Tenant;

public sealed class TenantRegistryStore
{
    private readonly string _rootDirectory;
    private readonly string _serviceName;
    private readonly bool _applyAcl;

    public TenantRegistryStore(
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

    public IReadOnlyList<ManagedTenant> List()
    {
        var results = ReadIndexedTenants();
        var installation = TryReadInstallationDefault(results);
        if (installation is not null)
        {
            results.Add(installation);
        }

        return results;
    }

    private List<ManagedTenant> ReadIndexedTenants()
    {
        var index = ReadIndex();
        var results = new List<ManagedTenant>();
        foreach (var entry in index.Tenants ?? [])
        {
            var customerId = NullIfWhiteSpace(entry.CustomerId);
            if (customerId is null)
            {
                continue;
            }

            var directoryName = NullIfWhiteSpace(entry.Directory) ?? customerId;
            var tenantDirectory = TenantLayout.ResolveTenantDirectory(_rootDirectory, directoryName);
            var config = ReadTenantConfig(tenantDirectory) ?? new TenantConfig();
            results.Add(new ManagedTenant
            {
                Index = new TenantIndexEntry
                {
                    CustomerId = customerId,
                    Enabled = entry.Enabled ?? true,
                    Directory = NullIfWhiteSpace(entry.Directory),
                    ProductId = NullIfWhiteSpace(entry.ProductId) ?? NullIfWhiteSpace(config.ProductId),
                },
                Config = config,
                TenantDirectory = tenantDirectory,
                RuntimeSqlSecretPresent = DpapiSecretStore.RuntimeSqlSecretExists(tenantDirectory),
                ClinicApiSecretPresent = DpapiSecretStore.ClinicApiSecretExists(tenantDirectory),
            });
        }

        return results;
    }

    /// <summary>
    /// The worker maps an on-premise install with no tenants.json to one root tenant.
    /// Surface that same customer so a fresh install is visible on the tenants page.
    /// </summary>
    private ManagedTenant? TryReadInstallationDefault(List<ManagedTenant> indexed)
    {
        if (File.Exists(SyncServicePaths.TenantsIndexPath(_rootDirectory)))
        {
            return null;
        }

        var host = new HostServiceConfigStore(_rootDirectory, _serviceName, _applyAcl).TryRead();
        if (host is null || host.DeploymentMode != HostDeploymentMode.OnPremise)
        {
            return null;
        }

        var customerId = InstallationCustomerId(host.ClinicCustomerId);
        if (indexed.Any(tenant =>
            string.Equals(tenant.Index.CustomerId, customerId, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        return new ManagedTenant
        {
            Index = new TenantIndexEntry
            {
                CustomerId = customerId,
                Enabled = true,
            },
            Config = new TenantConfig
            {
                Server = host.Server,
                Database = host.Database,
                RuntimeSqlLogin = host.RuntimeSqlLogin,
                ClinicApiUrl = host.ClinicApiUrl,
                ClinicCustomerId = host.ClinicCustomerId,
            },
            TenantDirectory = _rootDirectory,
            RuntimeSqlSecretPresent = host.RuntimeSqlSecretPresent,
            ClinicApiSecretPresent = host.ClinicApiSecretPresent,
            IsInstallationDefault = true,
        };
    }

    private static string InstallationCustomerId(string? clinicCustomerId)
    {
        if (Guid.TryParse(clinicCustomerId, out var guid) && guid != Guid.Empty)
        {
            return guid.ToString("D");
        }

        return TenantRegistration.OnPremiseProvisionalCustomerId;
    }

    public ManagedTenant Upsert(TenantUpsertRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var customerId = RequireCustomerId(request.CustomerId);
        var existing = List().FirstOrDefault(tenant =>
            !tenant.IsInstallationDefault
            && string.Equals(tenant.Index.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));
        var isNew = existing is null;
        ValidateUpsert(request, isNew: isNew);

        var directoryName = NullIfWhiteSpace(request.Directory) ?? customerId;
        var tenantDirectory = TenantLayout.ResolveTenantDirectory(_rootDirectory, directoryName);
        EnsureDirectoryIsExclusive(customerId, tenantDirectory);
        Directory.CreateDirectory(SyncServicePaths.TenantsDirectory(_rootDirectory));
        Directory.CreateDirectory(tenantDirectory);

        var config = new TenantConfigDto
        {
            Server = request.Server.Trim(),
            Database = request.Database.Trim(),
            RuntimeSqlLogin = request.RuntimeSqlLogin.Trim(),
            ClinicApiUrl = NullIfWhiteSpace(request.ClinicApiUrl),
            ProductId = NullIfWhiteSpace(request.ProductId),
            ClinicCustomerId = NullIfWhiteSpace(request.ClinicCustomerId),
        };

        var clinicSettingsChanged = isNew
            || !string.IsNullOrWhiteSpace(request.ClinicApiKey)
            || !string.Equals(existing!.Config.ClinicApiUrl ?? "", config.ClinicApiUrl ?? "", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(existing.Index.ProductId ?? existing.Config.ProductId ?? "", config.ProductId ?? "", StringComparison.Ordinal)
            || !string.Equals(existing.Config.ClinicCustomerId ?? "", config.ClinicCustomerId ?? "", StringComparison.OrdinalIgnoreCase);

        var configPath = SyncServicePaths.TenantConfigPath(tenantDirectory);
        File.WriteAllText(configPath, JsonSerializer.Serialize(config, JsonConfig.Options));

        if (!string.IsNullOrWhiteSpace(request.RuntimeSqlPassword))
        {
            DpapiSecretStore.WriteRuntimeSqlPassword(tenantDirectory, request.RuntimeSqlPassword, _serviceName, _applyAcl);
        }
        else if (!DpapiSecretStore.RuntimeSqlSecretExists(tenantDirectory))
        {
            throw new InvalidOperationException("A runtime SQL password is required for new or incomplete tenants.");
        }

        if (!string.IsNullOrWhiteSpace(request.ClinicApiKey))
        {
            DpapiSecretStore.WriteClinicApiKey(tenantDirectory, request.ClinicApiKey, _serviceName, _applyAcl);
        }

        ClinicRefreshStateStore.ResetIfBlockedOrChanged(tenantDirectory, clinicSettingsChanged);

        UpsertIndexEntry(new TenantIndexEntryDto
        {
            CustomerId = customerId,
            Enabled = request.Enabled,
            Directory = string.Equals(directoryName, customerId, StringComparison.OrdinalIgnoreCase)
                ? null
                : directoryName,
            ProductId = NullIfWhiteSpace(request.ProductId),
        });

        if (isNew)
        {
            CoreFirstSyncStateFiles.MarkPending(tenantDirectory);
        }

        if (_applyAcl)
        {
            ProgramDataAcl.Protect(
                SyncServicePaths.TenantsDirectory(_rootDirectory),
                isDirectory: true,
                _serviceName,
                serviceWritable: true);
            ProgramDataAcl.Protect(tenantDirectory, isDirectory: true, _serviceName, serviceWritable: true);
            ProgramDataAcl.Protect(configPath, isDirectory: false, _serviceName);
            ProgramDataAcl.ProtectIfExists(SyncServicePaths.RuntimeSqlSecretPath(tenantDirectory), isDirectory: false, _serviceName);
            ProgramDataAcl.ProtectIfExists(SyncServicePaths.ClinicApiSecretPath(tenantDirectory), isDirectory: false, _serviceName);
            ProgramDataAcl.ProtectIfExists(
                SyncServicePaths.FirstSyncStatePath(tenantDirectory),
                isDirectory: false,
                _serviceName,
                serviceWritable: true);
        }

        return List().Single(tenant =>
            string.Equals(tenant.Index.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));
    }

    public void SetEnabled(string customerId, bool enabled)
    {
        var id = RequireCustomerId(customerId);
        var index = ReadIndex();
        var entry = (index.Tenants ?? []).FirstOrDefault(item =>
            string.Equals(item.CustomerId, id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Tenant '{id}' is not registered.");

        entry.Enabled = enabled;
        WriteIndex(index);
    }

    public void Remove(string customerId, bool deleteFiles = true)
    {
        var id = RequireCustomerId(customerId);
        var index = ReadIndex();
        var entry = (index.Tenants ?? []).FirstOrDefault(item =>
            string.Equals(item.CustomerId, id, StringComparison.OrdinalIgnoreCase));
        if (entry is null)
        {
            return;
        }

        var directoryName = NullIfWhiteSpace(entry.Directory) ?? id;
        var tenantDirectory = TenantLayout.ResolveTenantDirectory(_rootDirectory, directoryName);

        index.Tenants!.RemoveAll(item =>
            string.Equals(item.CustomerId, id, StringComparison.OrdinalIgnoreCase));
        WriteIndex(index);

        if (deleteFiles && Directory.Exists(tenantDirectory)
            && tenantDirectory.StartsWith(SyncServicePaths.TenantsDirectory(_rootDirectory), StringComparison.OrdinalIgnoreCase))
        {
            Directory.Delete(tenantDirectory, recursive: true);
        }
    }

    private void ValidateUpsert(TenantUpsertRequest request, bool isNew)
    {
        if (string.IsNullOrWhiteSpace(request.Server)
            || string.IsNullOrWhiteSpace(request.Database)
            || string.IsNullOrWhiteSpace(request.RuntimeSqlLogin))
        {
            throw new ArgumentException("Server, Database, and RuntimeSqlLogin are required.");
        }

        if (isNew && string.IsNullOrWhiteSpace(request.RuntimeSqlPassword))
        {
            throw new ArgumentException("Runtime SQL password is required when adding a tenant.");
        }
    }

    private bool IndexContains(string customerId) =>
        (ReadIndex().Tenants ?? []).Any(entry =>
            string.Equals(entry.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));

    private void UpsertIndexEntry(TenantIndexEntryDto entry)
    {
        var index = ReadIndex();
        index.Tenants ??= [];
        index.Tenants.RemoveAll(item =>
            string.Equals(item.CustomerId, entry.CustomerId, StringComparison.OrdinalIgnoreCase));
        index.Tenants.Add(entry);
        WriteIndex(index);
    }

    private TenantIndexDto ReadIndex()
    {
        var path = SyncServicePaths.TenantsIndexPath(_rootDirectory);
        if (!File.Exists(path))
        {
            return new TenantIndexDto { Tenants = [] };
        }

        try
        {
            return JsonSerializer.Deserialize<TenantIndexDto>(File.ReadAllText(path), JsonConfig.Options)
                ?? new TenantIndexDto { Tenants = [] };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new InvalidOperationException("The tenant index could not be read.", ex);
        }
    }

    private void WriteIndex(TenantIndexDto index)
    {
        Directory.CreateDirectory(_rootDirectory);
        Directory.CreateDirectory(SyncServicePaths.TenantsDirectory(_rootDirectory));
        TenantLayout.EnsureCloudLayout(_rootDirectory);

        var path = SyncServicePaths.TenantsIndexPath(_rootDirectory);
        index.Tenants ??= [];
        File.WriteAllText(path, JsonSerializer.Serialize(index, JsonConfig.Options));
        if (_applyAcl)
        {
            ProgramDataAcl.Protect(
                SyncServicePaths.TenantsDirectory(_rootDirectory),
                isDirectory: true,
                _serviceName,
                serviceWritable: true);
            ProgramDataAcl.Protect(path, isDirectory: false, _serviceName);
        }
    }

    private TenantConfig? ReadTenantConfig(string tenantDirectory)
    {
        var path = SyncServicePaths.TenantConfigPath(tenantDirectory);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var dto = JsonSerializer.Deserialize<TenantConfigDto>(File.ReadAllText(path), JsonConfig.Options);
            if (dto is null)
            {
                return null;
            }

            return new TenantConfig
            {
                Server = dto.Server?.Trim() ?? "",
                Database = dto.Database?.Trim() ?? "",
                RuntimeSqlLogin = dto.RuntimeSqlLogin?.Trim() ?? "",
                ClinicApiUrl = NullIfWhiteSpace(dto.ClinicApiUrl),
                ProductId = NullIfWhiteSpace(dto.ProductId),
                ClinicCustomerId = NullIfWhiteSpace(dto.ClinicCustomerId),
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new InvalidOperationException($"Tenant config under '{tenantDirectory}' could not be read.", ex);
        }
    }

    private void EnsureDirectoryIsExclusive(string customerId, string tenantDirectory)
    {
        foreach (var tenant in List())
        {
            if (tenant.IsInstallationDefault
                || string.Equals(tenant.Index.CustomerId, customerId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (TenantLayout.DirectoriesOverlap(tenant.TenantDirectory, tenantDirectory))
            {
                throw new InvalidOperationException(
                    $"Tenant directory '{tenantDirectory}' overlaps the configuration directory of customer '{tenant.Index.CustomerId}'.");
            }
        }
    }

    private static string RequireCustomerId(string customerId)
    {
        var trimmed = NullIfWhiteSpace(customerId)
            ?? throw new ArgumentException("CustomerId is required.", nameof(customerId));
        if (!Guid.TryParse(trimmed, out var guid) || guid == Guid.Empty)
        {
            throw new ArgumentException("CustomerId must be a non-empty GUID.", nameof(customerId));
        }

        return guid.ToString("D");
    }

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
