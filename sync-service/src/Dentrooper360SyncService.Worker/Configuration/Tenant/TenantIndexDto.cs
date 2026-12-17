namespace Dentrooper360SyncService.Worker.Configuration.Tenant;

internal sealed class TenantIndexDto
{
    public List<TenantIndexEntryDto>? Tenants { get; set; }
}

internal sealed class TenantIndexEntryDto
{
    public string? CustomerId { get; set; }

    public bool? Enabled { get; set; }

    /// <summary>
    /// Folder name under tenants/, or an absolute path to a tenant directory.
    /// Defaults to <see cref="CustomerId"/> when omitted.
    /// </summary>
    public string? Directory { get; set; }

    public string? ProductId { get; set; }
}
