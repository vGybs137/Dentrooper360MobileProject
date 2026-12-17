using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Completion;

internal static class FreshInstallCompletionPolicy
{
    public static FreshInstallCompletion AfterApply(int applyStatus, InstallationValidationResult validation)
    {
        if (applyStatus < 0)
        {
            return new FreshInstallCompletion(false, false, true, "Installation failed.");
        }

        if (!validation.Succeeded)
        {
            return new FreshInstallCompletion(false, true, true, validation.Message);
        }

        return new FreshInstallCompletion(true, false, false, "");
    }
}
