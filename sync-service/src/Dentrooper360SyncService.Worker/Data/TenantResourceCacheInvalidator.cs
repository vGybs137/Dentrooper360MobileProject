using Dentrooper360SyncService.Worker.Clinic.Auth;
using Microsoft.Extensions.Logging;

namespace Dentrooper360SyncService.Worker.Data;

/// <summary>
/// Clears cached SQL / auth resources after secrets or tenant connectivity settings change.
/// </summary>
public sealed class TenantResourceCacheInvalidator(
    ITenantCoreDatabaseFactory databases,
    ITenantAuthSessionProvider authSessions,
    ILogger<TenantResourceCacheInvalidator> logger)
{
    public void Invalidate(string? customerId = null)
    {
        if (string.IsNullOrWhiteSpace(customerId))
        {
            databases.InvalidateAll();
            authSessions.Clear();
            logger.LogInformation("Invalidated all tenant database and auth caches.");
            return;
        }

        var id = customerId.Trim();
        databases.Invalidate(id);
        authSessions.Remove(id);
        logger.LogInformation("Invalidated database and auth caches for customer {CustomerId}.", id);
    }
}
