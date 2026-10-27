using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance;

internal enum UpgradeSqlPath
{
    RetestStoredLogin,
    Reprovision,
    ConfigMissing,
    PackageInvalid,
}
