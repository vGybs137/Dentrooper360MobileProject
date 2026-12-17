namespace Dentrooper360SyncService.Wizard.Validation.Folder;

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

    public static bool TryValidateCoreDatabase(SetupRequest request, out string error) =>
        TryValidateCoreDatabase(new CoreDatabaseConfiguration(request.SqlServer, request.DatabaseName, request.ProvisioningUser, request.ProvisioningPassword), out error);

    public static bool TryValidateCoreDatabase(CoreDatabaseConfiguration configuration, out string error)
    {
        if (string.IsNullOrWhiteSpace(configuration.Server) || configuration.Server.Contains(';'))
        {
            error = "Enter the SQL Server name or instance.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(configuration.Database) || configuration.Database.Contains(';'))
        {
            error = "Enter the Core database name.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(configuration.Username) || configuration.Username.Contains(';'))
        {
            error = "Enter the SQL Authentication admin login.";
            return false;
        }

        if (string.IsNullOrEmpty(configuration.Password))
        {
            error = "Enter the SQL Authentication admin password.";
            return false;
        }

        error = "";
        return true;
    }
}
