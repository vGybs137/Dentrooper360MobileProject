using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Rules;

internal enum InstallationCheck
{
    ServiceFiles,
    DevelopmentSettings,
    RuntimeConfiguration,
    ConfigurationAcl,
    InstallerLogs,
    DotNetRuntime,
    ServiceRegistration,
    ServiceBinary,
    DelayedAutoStart,
    ServiceAccount,
    ServiceRunning,
    ProcessImage,
    RuntimeSql,
}
