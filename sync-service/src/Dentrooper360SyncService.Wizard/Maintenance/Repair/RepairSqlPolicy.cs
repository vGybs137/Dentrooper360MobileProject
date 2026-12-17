using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance.Repair;

internal static class RepairSqlPolicy
{
    public static RepairSqlPath Decide(bool configValid, bool secretPresent) =>
        configValid && secretPresent ? RepairSqlPath.RetestStoredLogin : RepairSqlPath.ReconfigureRequired;
}
