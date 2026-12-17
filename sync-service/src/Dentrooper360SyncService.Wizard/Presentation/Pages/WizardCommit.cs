namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal static class WizardCommit
{
    public static bool TryApply(int page, SetupRequest request, LocationPage location, ModePage mode, DatabasePage database, Action applyDatabase, out string error)
    {
        error = "";
        switch (page)
        {
            case WizardPages.Location:
                if (!SetupValidation.TryValidateInstallFolder(location.Folder.Text, out error))
                {
                    return false;
                }

                request.InstallFolder = Path.GetFullPath(location.Folder.Text.Trim());
                return true;
            case WizardPages.Mode:
                if (!mode.OnPremise.Checked && !mode.Cloud.Checked)
                {
                    error = "Select On-Premise or Cloud.";
                    return false;
                }

                request.DeploymentMode = mode.OnPremise.Checked ? DeploymentMode.OnPremise : DeploymentMode.Cloud;
                return true;
            case WizardPages.Database:
                applyDatabase();
                return SetupValidation.TryValidateCoreDatabase(request, out error);
            default:
                return true;
        }
    }
}
