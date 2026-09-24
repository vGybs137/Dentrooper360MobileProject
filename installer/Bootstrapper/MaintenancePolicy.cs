using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard;

internal enum WizardApply
{
    Fresh,
    Upgrade,
    Reconfigure,
}

internal enum SetupEntry
{
    FreshInstall,
    Maintenance,
    Upgrade,
    Repair,
    Reconfigure,
    Uninstall,
    BlockedDowngrade,
    NotInstalled,
}

internal enum UpgradeSqlPath
{
    RetestStoredLogin,
    Reprovision,
    ConfigMissing,
    PackageInvalid,
}

internal enum RepairSqlPath
{
    RetestStoredLogin,
    ReconfigureRequired,
}

internal readonly record struct MaintenanceCompletion(bool Succeeded, bool DropLoginCreatedThisRun, bool RestorePreviousConfig, bool DeleteRuntimeFiles, string Message);

internal static class SetupEntryPolicy
{
    public static SetupEntry Decide(
        LaunchAction launchAction,
        bool servicePackagePresent,
        RelatedOperation relatedMsiOperation,
        Version? installedBundleVersion,
        Version currentVersion)
    {
        var newerInstalled = installedBundleVersion is not null && installedBundleVersion > currentVersion;
        if (relatedMsiOperation == RelatedOperation.Downgrade || newerInstalled)
        {
            return SetupEntry.BlockedDowngrade;
        }

        var upgrade = relatedMsiOperation is RelatedOperation.MajorUpgrade or RelatedOperation.MinorUpdate
            || (installedBundleVersion is not null && installedBundleVersion < currentVersion);
        var installed = servicePackagePresent || upgrade || installedBundleVersion is not null;
        if (launchAction is LaunchAction.Uninstall or LaunchAction.UnsafeUninstall)
        {
            return installed ? SetupEntry.Uninstall : SetupEntry.NotInstalled;
        }

        if (launchAction == LaunchAction.Repair && installed)
        {
            return SetupEntry.Repair;
        }

        if (upgrade && launchAction is LaunchAction.Install or LaunchAction.Modify or LaunchAction.UpdateReplace or LaunchAction.Unknown)
        {
            return SetupEntry.Upgrade;
        }

        if ((servicePackagePresent || installedBundleVersion == currentVersion) && launchAction is LaunchAction.Install or LaunchAction.Modify or LaunchAction.Unknown)
        {
            return SetupEntry.Maintenance;
        }

        return SetupEntry.FreshInstall;
    }
}

internal static class UpgradeSqlPolicy
{
    public static UpgradeSqlPath Decide(bool configValid, int storedSchemaVersion, SqlPackageState packageState, int packageSchemaVersion)
    {
        if (!configValid)
        {
            return UpgradeSqlPath.ConfigMissing;
        }

        if (packageState is SqlPackageState.Invalid or SqlPackageState.NotSupplied)
        {
            return UpgradeSqlPath.PackageInvalid;
        }

        if (packageState == SqlPackageState.Ready && packageSchemaVersion > storedSchemaVersion)
        {
            return UpgradeSqlPath.Reprovision;
        }

        return UpgradeSqlPath.RetestStoredLogin;
    }
}

internal static class RepairSqlPolicy
{
    public static RepairSqlPath Decide(bool configValid, bool secretPresent) =>
        configValid && secretPresent ? RepairSqlPath.RetestStoredLogin : RepairSqlPath.ReconfigureRequired;
}

internal static class MaintenanceCompletionPolicy
{
    public const string StoredLoginFailedMessage = "The stored runtime SQL login could not connect. Reconfigure the Core database. The existing runtime secret was left in place.";
    public const string UpgradeFailedMessage = "Upgrade failed. The previous installation was restored. The existing runtime secret was left in place.";
    public const string ReconfigureRequiredMessage = "Files were repaired. The runtime SQL configuration is missing or could not be used. Reconfigure is required.";
    public const string RepairSucceededMessage = "Dentrooper 360 Synchronization Service was repaired.";
    public const string UpgradeSucceededMessage = "Dentrooper 360 Synchronization Service was upgraded.";
    public const string ReconfigureSucceededMessage = "The Core database configuration was updated.";
    public const string UninstallSucceededMessage = "Dentrooper 360 Synchronization Service was uninstalled. The database and its data were left in place.";
    public const string DowngradeMessage = "A newer version of Dentrooper 360 Synchronization Service is already installed.";

    public static MaintenanceCompletion AfterUpgrade(int applyStatus, bool runtimeVerified, bool createdLoginThisRun)
    {
        if (applyStatus < 0)
        {
            return new MaintenanceCompletion(false, createdLoginThisRun, createdLoginThisRun, false, UpgradeFailedMessage);
        }

        if (!runtimeVerified)
        {
            return new MaintenanceCompletion(false, false, false, false, StoredLoginFailedMessage);
        }

        return new MaintenanceCompletion(true, false, false, false, UpgradeSucceededMessage);
    }

    public static MaintenanceCompletion AfterRepair(int applyStatus, bool runtimeVerified, bool reconfigureRequired)
    {
        if (applyStatus < 0)
        {
            return new MaintenanceCompletion(false, false, false, false, "Repair failed.");
        }

        if (reconfigureRequired || !runtimeVerified)
        {
            return new MaintenanceCompletion(false, false, false, false, ReconfigureRequiredMessage);
        }

        return new MaintenanceCompletion(true, false, false, false, RepairSucceededMessage);
    }

    public static MaintenanceCompletion AfterReconfigure(int applyStatus, bool runtimeVerified)
    {
        if (applyStatus < 0 || !runtimeVerified)
        {
            return new MaintenanceCompletion(false, true, true, false, "Reconfigure failed. The previous runtime SQL login was left in place.");
        }

        return new MaintenanceCompletion(true, false, false, false, ReconfigureSucceededMessage);
    }

    public static MaintenanceCompletion AfterUninstall(int applyStatus, bool dropLoginRequested, bool loginDropped)
    {
        if (applyStatus < 0)
        {
            return new MaintenanceCompletion(false, false, false, false, "Uninstall failed. The database was not changed.");
        }

        if (dropLoginRequested && !loginDropped)
        {
            return new MaintenanceCompletion(false, false, false, true, "The service was removed, but the generated SQL login could not be removed. The database was not changed.");
        }

        return new MaintenanceCompletion(true, false, false, true, UninstallSucceededMessage);
    }
}

internal sealed class StoredServiceConfig
{
    public DeploymentMode DeploymentMode { get; init; }

    public string Server { get; init; } = "";

    public string Database { get; init; } = "";

    public string RuntimeSqlLogin { get; init; } = "";

    public int SchemaVersion { get; init; }

    public bool SecretPresent { get; init; }

    public bool IsValid { get; init; }

    public void ApplyTo(SetupRequest request)
    {
        request.DeploymentMode = DeploymentMode;
        request.SqlServer = Server;
        request.DatabaseName = Database;
        request.RuntimeSqlLogin = RuntimeSqlLogin;
    }

    public static StoredServiceConfig Read()
    {
        var secretPresent = File.Exists(Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin"));
        var configPath = Path.Combine(CoreSql.ConfigDirectory, "service-config.json");
        if (!File.Exists(configPath))
        {
            return Missing(secretPresent);
        }

        try
        {
            return Parse(File.ReadAllText(configPath), secretPresent);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return Missing(secretPresent);
        }
    }

    public static StoredServiceConfig Parse(string json, bool secretPresent)
    {
        try
        {
            var dto = JsonSerializer.Deserialize<StoredServiceConfigDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (dto is null
                || string.IsNullOrWhiteSpace(dto.Server)
                || string.IsNullOrWhiteSpace(dto.Database)
                || string.IsNullOrWhiteSpace(dto.RuntimeSqlLogin)
                || dto.DeploymentMode is not ("OnPremise" or "Cloud"))
            {
                return Missing(secretPresent);
            }

            return new StoredServiceConfig
            {
                DeploymentMode = dto.DeploymentMode == "Cloud" ? DeploymentMode.Cloud : DeploymentMode.OnPremise,
                Server = dto.Server,
                Database = dto.Database,
                RuntimeSqlLogin = dto.RuntimeSqlLogin,
                SchemaVersion = dto.SchemaVersion,
                SecretPresent = secretPresent,
                IsValid = true,
            };
        }
        catch (JsonException)
        {
            return Missing(secretPresent);
        }
    }

    private static StoredServiceConfig Missing(bool secretPresent) => new() { SecretPresent = secretPresent };

    private sealed class StoredServiceConfigDto
    {
        public string? DeploymentMode { get; set; }

        public string? Server { get; set; }

        public string? Database { get; set; }

        public string? RuntimeSqlLogin { get; set; }

        public int SchemaVersion { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("provisioningSchemaVersion")]
        public int ProvisioningSchemaVersion
        {
            get => SchemaVersion;
            set => SchemaVersion = value;
        }
    }
}
