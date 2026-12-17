namespace Dentrooper360SyncService.Worker.Configuration;

public sealed class InstalledServiceConfigDto
{
    public string? DeploymentMode { get; set; }

    public string? Server { get; set; }

    public string? Database { get; set; }

    public string? RuntimeSqlLogin { get; set; }

    public int ProvisioningSchemaVersion { get; set; }

    public string? ClinicApiUrl { get; set; }

    public string? ClinicCustomerId { get; set; }

    /// <summary>
    /// Maximum number of tenants that may synchronize concurrently in Cloud mode.
    /// </summary>
    public int? MaxConcurrentTenants { get; set; }

    /// <summary>
    /// Seconds between multi-tenant synchronization rounds.
    /// </summary>
    public int? SyncIntervalSeconds { get; set; }
}
