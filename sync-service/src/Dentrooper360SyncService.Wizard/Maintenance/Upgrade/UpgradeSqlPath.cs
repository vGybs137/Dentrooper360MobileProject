using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance.Upgrade;

internal enum UpgradeSqlPath
{
    RetestStoredLogin,
    Reprovision,
    ConfigMissing,
    PackageInvalid,
}
