using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Tenant;
using Microsoft.Extensions.Logging;

namespace Dentrooper360SyncService.Sync.Scheduling;

public sealed class SyncScheduler(
    TenantSyncCoordinator coordinator,
    ILogger<SyncScheduler> logger)
{
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(30);

    public TimeSpan Interval { get; init; } = DefaultInterval;

    public async Task RunAsync(TenantSyncContext tenant, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        ArgumentException.ThrowIfNullOrWhiteSpace(tenant.CustomerId);

        logger.LogInformation(
            "Synchronization scheduler started for customer {CustomerId}. Interval is {IntervalSeconds} seconds.",
            tenant.CustomerId,
            Interval.TotalSeconds);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await coordinator.RunAsync(tenant, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Synchronization for customer {CustomerId} failed. The service remains running.",
                    tenant.CustomerId);
            }

            try
            {
                await Task.Delay(Interval, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }

        logger.LogInformation("Synchronization scheduler stopped for customer {CustomerId}.", tenant.CustomerId);
    }
}
