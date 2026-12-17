namespace Dentrooper360SyncService.Worker.Configuration.Tenant;

internal sealed class TenantConfigDto
{
    public string? Server { get; set; }

    public string? Database { get; set; }

    public string? RuntimeSqlLogin { get; set; }

    public string? ClinicApiUrl { get; set; }

    public string? ProductId { get; set; }

    public string? ClinicCustomerId { get; set; }
}
