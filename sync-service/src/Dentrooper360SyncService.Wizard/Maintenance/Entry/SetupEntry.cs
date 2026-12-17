using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance.Entry;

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
