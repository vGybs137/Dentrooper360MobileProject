using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Management.Configuration;

/// <summary>
/// Well-known ProgramData paths for the Sync Service host and tenant registry.
/// Matches the on-disk contract used by the Worker and Wizard.
/// </summary>
public static class SyncServicePaths
{
    public const string DefaultRootDirectory = @"C:\ProgramData\Dentrooper360\SyncService";
    public const string ServiceConfigFileName = "service-config.json";
    public const string WindowsServiceName = "Dentrooper360SyncService";

    public static string ServiceConfigPath(string rootDirectory) =>
        Path.Combine(rootDirectory, ServiceConfigFileName);

    public static string TenantsIndexPath(string rootDirectory) =>
        TenantLayout.TenantsIndexPath(rootDirectory);

    public static string TenantsDirectory(string rootDirectory) =>
        TenantLayout.TenantsDirectory(rootDirectory);

    public static string TenantDirectory(string rootDirectory, string directoryName) =>
        TenantLayout.TenantDirectory(rootDirectory, directoryName);

    public static string TenantConfigPath(string tenantDirectory) =>
        TenantLayout.TenantConfigPath(tenantDirectory);
}
