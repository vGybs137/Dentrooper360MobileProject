using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance.Entry;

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
