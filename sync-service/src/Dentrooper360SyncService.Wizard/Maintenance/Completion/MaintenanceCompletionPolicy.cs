using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance.Completion;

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
