namespace Dentrooper360SyncService.Wizard.Silent.Policy;

internal sealed record SilentArguments
{
    public string InstallDirectory { get; init; } = "";

    public string DeploymentMode { get; init; } = "";

    public string SqlServer { get; init; } = "";

    public string SqlDatabase { get; init; } = "";

    public string ProvisioningAuth { get; init; } = "";

    public string ProvisioningUser { get; init; } = "";

    public string PasswordFile { get; init; } = "";

    public bool PasswordOnCommandLine { get; init; }

    public bool Reconfigure { get; init; }

    public bool RemoveSqlLogin { get; init; }
}
