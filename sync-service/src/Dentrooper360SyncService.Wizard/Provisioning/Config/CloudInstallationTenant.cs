using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dentrooper360SyncService.Sync.FirstSync;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Wizard.Provisioning.Config;

/// <summary>
/// Registers the database provisioned at install as the first cloud tenant.
/// Later provisioning updates that same tenant when its runtime login is the one being replaced.
/// </summary>
internal static class CloudInstallationTenant
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// Adds the installation database when the registry is empty.
    /// Returns the tenant directory when a tenant was created or its SQL credentials were updated.
    /// </summary>
    public static string? EnsureRegistered(
        string rootDirectory,
        string server,
        string database,
        string runtimeSqlLogin,
        string runtimePassword,
        string? previousRuntimeSqlLogin)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(server);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(runtimeSqlLogin);
        ArgumentException.ThrowIfNullOrWhiteSpace(runtimePassword);

        TenantLayout.EnsureCloudLayout(rootDirectory);
        var index = ReadIndex(rootDirectory);
        var entries = (index.Tenants ?? [])
            .Where(entry => !string.IsNullOrWhiteSpace(entry.CustomerId))
            .ToList();

        var match = FindByLogin(rootDirectory, entries, previousRuntimeSqlLogin)
            ?? FindByLogin(rootDirectory, entries, runtimeSqlLogin);
        if (match is not null)
        {
            var tenantDirectory = ResolveTenantDirectory(rootDirectory, match);
            WriteSqlConfiguration(tenantDirectory, server, database, runtimeSqlLogin, runtimePassword, preserveExisting: true);
            return tenantDirectory;
        }

        if (entries.Count > 0)
        {
            return null;
        }

        var customerId = Guid.NewGuid().ToString("D");
        var createdDirectory = TenantLayout.TenantDirectory(rootDirectory, customerId);
        WriteSqlConfiguration(createdDirectory, server, database, runtimeSqlLogin, runtimePassword, preserveExisting: false);
        CoreFirstSyncStateFiles.MarkPending(createdDirectory);
        index.Tenants =
        [
            new TenantIndexItem
            {
                CustomerId = customerId,
                Enabled = true,
            },
        ];
        WriteIndex(rootDirectory, index);
        return createdDirectory;
    }

    private static TenantIndexItem? FindByLogin(string rootDirectory, List<TenantIndexItem> entries, string? login)
    {
        if (string.IsNullOrWhiteSpace(login))
        {
            return null;
        }

        foreach (var entry in entries)
        {
            var tenantDirectory = ResolveTenantDirectory(rootDirectory, entry);
            var configPath = TenantLayout.TenantConfigPath(tenantDirectory);
            if (!File.Exists(configPath))
            {
                continue;
            }

            var config = JsonSerializer.Deserialize<TenantConfigFile>(File.ReadAllText(configPath), JsonOptions);
            if (string.Equals(config?.RuntimeSqlLogin?.Trim(), login.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return entry;
            }
        }

        return null;
    }

    private static void WriteSqlConfiguration(
        string tenantDirectory,
        string server,
        string database,
        string runtimeSqlLogin,
        string runtimePassword,
        bool preserveExisting)
    {
        Directory.CreateDirectory(tenantDirectory);
        var config = preserveExisting ? ReadConfig(tenantDirectory) ?? new TenantConfigFile() : new TenantConfigFile();
        config.Server = server.Trim();
        config.Database = database.Trim();
        config.RuntimeSqlLogin = runtimeSqlLogin.Trim();
        File.WriteAllText(
            TenantLayout.TenantConfigPath(tenantDirectory),
            JsonSerializer.Serialize(config, JsonOptions) + Environment.NewLine);

        var protectedPassword = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(runtimePassword),
            null,
            DataProtectionScope.LocalMachine);
        File.WriteAllBytes(Path.Combine(tenantDirectory, TenantLayout.RuntimeSqlSecretFileName), protectedPassword);
    }

    private static TenantConfigFile? ReadConfig(string tenantDirectory)
    {
        var path = TenantLayout.TenantConfigPath(tenantDirectory);
        if (!File.Exists(path))
        {
            return null;
        }

        return JsonSerializer.Deserialize<TenantConfigFile>(File.ReadAllText(path), JsonOptions);
    }

    private static TenantIndexFile ReadIndex(string rootDirectory)
    {
        var path = TenantLayout.TenantsIndexPath(rootDirectory);
        if (!File.Exists(path))
        {
            return new TenantIndexFile { Tenants = [] };
        }

        try
        {
            return JsonSerializer.Deserialize<TenantIndexFile>(File.ReadAllText(path), JsonOptions)
                ?? new TenantIndexFile { Tenants = [] };
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("The tenant index could not be read.", exception);
        }
    }

    private static void WriteIndex(string rootDirectory, TenantIndexFile index)
    {
        index.Tenants ??= [];
        File.WriteAllText(
            TenantLayout.TenantsIndexPath(rootDirectory),
            JsonSerializer.Serialize(index, JsonOptions) + Environment.NewLine);
    }

    private static string ResolveTenantDirectory(string rootDirectory, TenantIndexItem entry)
    {
        var directoryName = string.IsNullOrWhiteSpace(entry.Directory) ? entry.CustomerId!.Trim() : entry.Directory.Trim();
        return Path.IsPathRooted(directoryName)
            ? directoryName
            : TenantLayout.TenantDirectory(rootDirectory, directoryName);
    }

    private sealed class TenantIndexFile
    {
        public List<TenantIndexItem>? Tenants { get; set; }
    }

    private sealed class TenantIndexItem
    {
        public string? CustomerId { get; set; }

        public bool? Enabled { get; set; }

        public string? Directory { get; set; }

        public string? ProductId { get; set; }
    }

    private sealed class TenantConfigFile
    {
        public string? Server { get; set; }

        public string? Database { get; set; }

        public string? RuntimeSqlLogin { get; set; }

        public string? ClinicApiUrl { get; set; }

        public string? ProductId { get; set; }

        public string? ClinicCustomerId { get; set; }
    }
}
