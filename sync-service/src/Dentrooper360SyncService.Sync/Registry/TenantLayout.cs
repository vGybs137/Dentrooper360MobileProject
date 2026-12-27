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

    /// <summary>
    /// Resolves a tenant <c>directory</c> value to a canonical absolute path.
    /// Absolute values are kept; relative values stay under <c>tenants\</c>.
    /// </summary>
    public static string ResolveTenantDirectory(string rootDirectory, string directoryName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryName);

        var resolved = Path.IsPathRooted(directoryName)
            ? directoryName
            : TenantDirectory(rootDirectory, directoryName);
        return CanonicalDirectory(resolved);
    }

    public static string CanonicalDirectory(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        return Path.GetFullPath(directory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    /// <summary>
    /// True when two tenant configuration directories are the same folder or nested.
    /// Nested folders can share credential files through relative writes.
    /// </summary>
    public static bool DirectoriesOverlap(string left, string right)
    {
        var canonicalLeft = CanonicalDirectory(left);
        var canonicalRight = CanonicalDirectory(right);
        if (string.Equals(canonicalLeft, canonicalRight, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var leftPrefix = canonicalLeft + Path.DirectorySeparatorChar;
        var rightPrefix = canonicalRight + Path.DirectorySeparatorChar;
        return canonicalLeft.StartsWith(rightPrefix, StringComparison.OrdinalIgnoreCase)
            || canonicalRight.StartsWith(leftPrefix, StringComparison.OrdinalIgnoreCase);
    }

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
