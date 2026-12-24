namespace Dentrooper360SyncService.Sync.Registry;

/// <summary>
/// On-disk layout for host and per-tenant configuration under ProgramData.
/// Stable contract for the future cloud management GUI.
/// </summary>
public static class TenantLayout
{
    public const string TenantsDirectoryName = "tenants";
    public const string TenantsIndexFileName = "tenants.json";
    public const string TenantConfigFileName = "tenant-config.json";
    public const string RuntimeSqlSecretFileName = "runtime-sql-secret.bin";
    public const string ClinicApiSecretFileName = "clinic-api-secret.bin";
    public const string ClinicRefreshTokenFileName = "clinic-core-refresh.bin";
    public const string CoreInstallationFileName = "core-installation.json";
    public const string FirstSyncStateFileName = "first-sync.state.json";

    public static string TenantsDirectory(string rootDirectory) =>
        Path.Combine(rootDirectory, TenantsDirectoryName);

    public static string TenantsIndexPath(string rootDirectory) =>
        Path.Combine(rootDirectory, TenantsIndexFileName);

    public static string TenantDirectory(string rootDirectory, string directoryName) =>
        Path.Combine(TenantsDirectory(rootDirectory), directoryName);

    public static string TenantConfigPath(string tenantDirectory) =>
        Path.Combine(tenantDirectory, TenantConfigFileName);

    public static string ClinicRefreshTokenPath(string directory) =>
        Path.Combine(directory, ClinicRefreshTokenFileName);

    public static string CoreInstallationPath(string directory) =>
        Path.Combine(directory, CoreInstallationFileName);

    public static string FirstSyncStatePath(string tenantDirectory) =>
        Path.Combine(tenantDirectory, FirstSyncStateFileName);

    /// <summary>
    /// Creates an empty cloud tenant registry layout under <paramref name="rootDirectory"/>.
    /// Does not overwrite an existing index.
    /// </summary>
    public static void EnsureCloudLayout(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        Directory.CreateDirectory(rootDirectory);
        Directory.CreateDirectory(TenantsDirectory(rootDirectory));

        var indexPath = TenantsIndexPath(rootDirectory);
        if (!File.Exists(indexPath))
        {
            File.WriteAllText(indexPath, """{"tenants":[]}""" + Environment.NewLine);
        }
    }
}
