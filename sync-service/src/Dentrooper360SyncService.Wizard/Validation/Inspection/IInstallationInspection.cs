using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation;

internal interface IInstallationInspection
{
    InstallationFacts Inspect(SetupRequest request);
}
