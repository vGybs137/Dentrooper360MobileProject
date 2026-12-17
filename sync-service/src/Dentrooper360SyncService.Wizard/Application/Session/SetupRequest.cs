namespace Dentrooper360SyncService.Wizard.Application.Session;

internal enum DeploymentMode
{
    Unspecified,
    OnPremise,
    Cloud,
}

internal sealed class SetupRequest
{
    public const string DefaultInstallFolder = @"C:\Program Files\Dentrooper360\SyncService";

    public string InstallFolder { get; set; } = DefaultInstallFolder;

    public DeploymentMode DeploymentMode { get; set; } = DeploymentMode.Unspecified;

    public string SqlServer { get; set; } = "";

    public string DatabaseName { get; set; } = "";

    public string ProvisioningUser { get; set; } = "";

    public string RuntimeSqlLogin { get; set; } = "";

    public bool SynchronizationProceduresApplied { get; set; }

    public bool RuntimeConfigWritten { get; set; }

    public bool LoginCreatedThisRun { get; set; }

    public string PreviousRuntimeSqlLogin { get; set; } = "";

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

    public void ClearRuntimeSqlLogin()
    {
        RuntimeSqlLogin = "";
        SynchronizationProceduresApplied = false;
    }
}
