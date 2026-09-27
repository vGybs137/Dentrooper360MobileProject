using System.Text.Json;

namespace Dentrooper360SyncService.Data;

public enum ServiceDeploymentMode
{
    OnPremise,
    Cloud,
}

public sealed class ServiceDeployment(IConfiguration configuration)
{
    public const string ConfigPath = @"C:\ProgramData\Dentrooper360\SyncService\service-config.json";

    private static readonly JsonSerializerOptions ConfigJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public ServiceDeploymentMode Mode { get; } = Read(configuration);

    private static ServiceDeploymentMode Read(IConfiguration configuration)
    {
        var installed = ReadInstalledMode();
        if (installed is not null)
        {
            return installed.Value;
        }

        var configured = configuration["Deployment:Mode"];
        return configured?.Equals("Cloud", StringComparison.OrdinalIgnoreCase) is true
            ? ServiceDeploymentMode.Cloud
            : ServiceDeploymentMode.OnPremise;
    }

    private static ServiceDeploymentMode? ReadInstalledMode()
    {
        if (!File.Exists(ConfigPath))
        {
            return null;
        }

        try
        {
            var dto = JsonSerializer.Deserialize<InstalledServiceConfig>(
                File.ReadAllText(ConfigPath),
                ConfigJsonOptions);
            if (dto?.DeploymentMode?.Equals("Cloud", StringComparison.OrdinalIgnoreCase) is true)
            {
                return ServiceDeploymentMode.Cloud;
            }

            if (dto?.DeploymentMode?.Equals("OnPremise", StringComparison.OrdinalIgnoreCase) is true)
            {
                return ServiceDeploymentMode.OnPremise;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }

        return null;
    }

    private sealed class InstalledServiceConfig
    {
        public string? DeploymentMode { get; set; }
    }
}
