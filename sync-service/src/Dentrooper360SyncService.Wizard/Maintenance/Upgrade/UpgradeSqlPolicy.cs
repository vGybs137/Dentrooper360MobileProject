using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance.Upgrade;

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
