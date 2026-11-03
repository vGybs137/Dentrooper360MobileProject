namespace Dentrooper360SyncService.Configuration.Tenant;

/// <summary>
/// On-disk layout for host and per-tenant configuration under ProgramData.
/// Stable contract for the future cloud management GUI.
/// </summary>
public static class TenantLayout
{
    public const string TenantsDirectoryName = "tenants";
    public const string TenantsIndexFileName = "tenants.json";
    public const string TenantConfigFileName = "tenant-config.json";

    public static string TenantsDirectory(string rootDirectory) =>
        Path.Combine(rootDirectory, TenantsDirectoryName);

    public static string TenantsIndexPath(string rootDirectory) =>
        Path.Combine(rootDirectory, TenantsIndexFileName);

    public static string TenantDirectory(string rootDirectory, string directoryName) =>
        Path.Combine(TenantsDirectory(rootDirectory), directoryName);

    public static string TenantConfigPath(string tenantDirectory) =>
        Path.Combine(tenantDirectory, TenantConfigFileName);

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
