using Dentrooper360SyncService.Worker.Clinic.Auth;

namespace Dentrooper360SyncService.Worker.Data;

/// <summary>
/// Clears cached SQL / auth resources after secrets or tenant connectivity settings change.
/// </summary>
public sealed class TenantResourceCacheInvalidator(
    ITenantCoreDatabaseFactory databases,
    ITenantAuthSessionProvider authSessions,
    ILogger<TenantResourceCacheInvalidator> logger)
{
    public void Invalidate(string? customerId = null) =>
        InvalidateAsync(customerId).GetAwaiter().GetResult();

    public async Task InvalidateAsync(
        string? customerId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(customerId))
        {
            databases.InvalidateAll();
            await authSessions.ClearAsync(cancellationToken);
            logger.LogInformation("Invalidated all tenant database and auth caches.");
            return;
        }

        var id = customerId.Trim();
        databases.Invalidate(id);
        await authSessions.RemoveAsync(id, cancellationToken);
        logger.LogInformation("Invalidated database and auth caches for customer {CustomerId}.", id);
    }
}
