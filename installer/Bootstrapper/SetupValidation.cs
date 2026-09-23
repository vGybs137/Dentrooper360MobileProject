namespace Dentrooper360SyncService.Wizard;

internal static class SetupValidation
{
    public static bool TryValidateInstallFolder(string? folder, out string error)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Path.IsPathRooted(folder))
        {
            error = "Enter an absolute installation folder.";
            return false;
        }

        var fullPath = Path.GetFullPath(folder);
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (fullPath.StartsWith(userProfile, StringComparison.OrdinalIgnoreCase))
        {
            error = "Choose a folder outside your user profile.";
            return false;
        }

        var root = Path.GetPathRoot(fullPath);
        if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
        {
            error = "The drive for this folder is not available.";
            return false;
        }

        error = "";
        return true;
    }

    public static bool TryValidateCoreDatabase(SetupRequest request, out string error)
    {
        if (string.IsNullOrWhiteSpace(request.SqlServer) || request.SqlServer.Contains(';'))
        {
            error = "Enter the SQL Server name or instance.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(request.DatabaseName) || request.DatabaseName.Contains(';'))
        {
            error = "Enter the Core database name.";
            return false;
        }

        if (request.ProvisioningAuthentication == ProvisioningAuthentication.SqlServer)
        {
            if (string.IsNullOrWhiteSpace(request.ProvisioningUser) || request.ProvisioningUser.Contains(';'))
            {
                error = "Enter the provisioning username.";
                return false;
            }

            if (string.IsNullOrEmpty(request.ProvisioningPassword))
            {
                error = "Enter the provisioning password.";
                return false;
            }
        }

        error = "";
        return true;
    }
}
