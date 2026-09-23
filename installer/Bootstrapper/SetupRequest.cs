namespace Dentrooper360SyncService.Wizard;

internal enum DeploymentMode
{
    Unspecified,
    OnPremise,
    Cloud,
}

internal enum ProvisioningAuthentication
{
    SqlServer,
    Windows,
}

internal sealed class SetupRequest
{
    public const string DefaultInstallFolder = @"C:\Program Files\Dentrooper360\SyncService";

    public string InstallFolder { get; set; } = DefaultInstallFolder;

    public DeploymentMode DeploymentMode { get; set; } = DeploymentMode.Unspecified;

    public string SqlServer { get; set; } = "";

    public string DatabaseName { get; set; } = "";

    public ProvisioningAuthentication ProvisioningAuthentication { get; set; } = ProvisioningAuthentication.SqlServer;

    public string ProvisioningUser { get; set; } = "";

    private string _provisioningPassword = "";

    public string ProvisioningPassword
    {
        get => _provisioningPassword;
        set => _provisioningPassword = value ?? "";
    }

    public void ClearProvisioningPassword()
    {
        _provisioningPassword = "";
    }
}
