namespace Dentrooper360SyncService.Management.Configuration.Host;

public enum HostDeploymentMode
{
    OnPremise,
    Cloud,
}

public sealed class HostServiceConfig
{
    public required HostDeploymentMode DeploymentMode { get; init; }

    public string Server { get; init; } = "";

    public string Database { get; init; } = "";

    public string RuntimeSqlLogin { get; init; } = "";

    public int ProvisioningSchemaVersion { get; init; }

    public string? ClinicApiUrl { get; init; }

    public string? ClinicCustomerId { get; init; }

    public int? MaxConcurrentTenants { get; init; }

    public int? SyncIntervalSeconds { get; init; }

    public bool RuntimeSqlSecretPresent { get; init; }

    public bool ClinicApiSecretPresent { get; init; }
}

internal sealed class HostServiceConfigDto
{
    public string? DeploymentMode { get; set; }

    public string? Server { get; set; }

    public string? Database { get; set; }

    public string? RuntimeSqlLogin { get; set; }

    public int ProvisioningSchemaVersion { get; set; }

    public string? ClinicApiUrl { get; set; }

    public string? ClinicCustomerId { get; set; }

    public int? MaxConcurrentTenants { get; set; }

    public int? SyncIntervalSeconds { get; set; }
}
