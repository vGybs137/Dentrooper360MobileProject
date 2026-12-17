using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Rules;

internal static class InstallationValidator
{
    public static InstallationValidationResult Validate(SetupRequest request, IInstallationInspection? inspection = null, bool verifyRuntimeSql = true)
    {
        var facts = inspection is null
            ? new WindowsInstallationInspection(verifyRuntimeSql).Inspect(request)
            : inspection.Inspect(request);
        return InstallationRules.Evaluate(facts);
    }
}
