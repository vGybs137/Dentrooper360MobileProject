namespace Dentrooper360SyncService.Worker.Configuration;

public enum ServiceDeploymentMode
{
    OnPremise,
    Cloud,
}

public sealed class ServiceDeployment
{
    public const string ConfigPath = @"C:\ProgramData\Dentrooper360\SyncService\service-config.json";

    public ServiceDeployment(IConfiguration configuration)
        : this(configuration, InstalledServiceSettings.DefaultDirectory)
    {
    }

    internal ServiceDeployment(IConfiguration configuration, string configDirectory)
    {
        Mode = Read(configuration, configDirectory);
    }

    public ServiceDeploymentMode Mode { get; }

    private static ServiceDeploymentMode Read(IConfiguration configuration, string configDirectory)
    {
        var installed = InstalledServiceSettings.Read(configDirectory);
        if (installed is not null)
        {
            return installed.Mode;
        }

        var configured = configuration["Deployment:Mode"];
        return InstalledServiceSettings.TryParseMode(configured, out var mode) && mode == ServiceDeploymentMode.Cloud
            ? ServiceDeploymentMode.Cloud
            : ServiceDeploymentMode.OnPremise;
    }
}
