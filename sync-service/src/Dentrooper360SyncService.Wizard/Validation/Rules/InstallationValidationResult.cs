using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Rules;

internal readonly record struct InstallationValidationResult(bool Succeeded, InstallationCheck? FailedCheck, string Message)
{
    public static InstallationValidationResult Ok() => new(true, null, "");

    public static InstallationValidationResult Fail(InstallationCheck check, string message) => new(false, check, message);
}
