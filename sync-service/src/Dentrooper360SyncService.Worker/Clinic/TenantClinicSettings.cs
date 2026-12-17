namespace Dentrooper360SyncService.Worker.Clinic;

/// <summary>
/// Per-tenant Clinic API settings resolved from the tenant config directory.
/// </summary>
public sealed record TenantClinicSettings(string? BaseUrl, string? ApiKey, Guid? CustomerId)
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(ApiKey);
}
