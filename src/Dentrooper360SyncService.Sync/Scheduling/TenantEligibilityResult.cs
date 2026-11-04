namespace Dentrooper360SyncService.Sync.Scheduling;

public sealed record TenantEligibilityResult(
    bool CanSync,
    string? Reason = null,
    string? LicensedCustomerId = null,
    string? LicensedProductId = null)
{
    public static TenantEligibilityResult Allow(
        string? licensedCustomerId = null,
        string? licensedProductId = null) =>
        new(true, null, licensedCustomerId, licensedProductId);

    public static TenantEligibilityResult Deny(string reason) =>
        new(false, reason);
}
