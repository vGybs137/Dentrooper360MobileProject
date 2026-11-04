using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Tenant;
using Microsoft.Extensions.Logging;

namespace Dentrooper360SyncService.Sync.Scheduling;

/// <summary>
/// Schedules sync across all enabled tenants: parallel between tenants (capped),
/// serialized within a tenant via <see cref="TenantSyncCoordinator"/>.
/// </summary>
public sealed class MultiTenantSyncScheduler(
    ITenantRegistry registry,
    TenantSyncCoordinator coordinator,
    ITenantSyncEligibility eligibility,
    ILogger<MultiTenantSyncScheduler> logger)
{
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(30);
    public const int DefaultMaxConcurrentTenants = 4;

    public TimeSpan Interval { get; init; } = DefaultInterval;

    public int MaxConcurrentTenants { get; init; } = DefaultMaxConcurrentTenants;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var limit = Math.Max(1, MaxConcurrentTenants);

        logger.LogInformation(
            "Multi-tenant synchronization scheduler started. Interval is {IntervalSeconds} seconds. Max concurrent tenants is {MaxConcurrentTenants}.",
            Interval.TotalSeconds,
            limit);

        using var concurrency = new SemaphoreSlim(limit, limit);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await RunRoundAsync(concurrency, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Multi-tenant synchronization round failed. The service remains running.");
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

        logger.LogInformation("Multi-tenant synchronization scheduler stopped.");
    }

    private async Task RunRoundAsync(SemaphoreSlim concurrency, CancellationToken cancellationToken)
    {
        var tenants = registry.GetEnabledTenants();
        if (tenants.Count == 0)
        {
            logger.LogDebug("No enabled tenants are available for synchronization.");
            return;
        }

        var tasks = new List<Task>(tenants.Count);
        foreach (var tenant in tenants)
        {
            tasks.Add(RunTenantAsync(tenant, concurrency, cancellationToken));
        }

        await Task.WhenAll(tasks);
    }

    private async Task RunTenantAsync(
        TenantRegistration tenant,
        SemaphoreSlim concurrency,
        CancellationToken cancellationToken)
    {
        await concurrency.WaitAsync(cancellationToken);
        try
        {
            TenantEligibilityResult gate;
            try
            {
                gate = await eligibility.EvaluateAsync(tenant, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Eligibility check failed for customer {CustomerId}. The tenant was skipped.",
                    tenant.CustomerId);
                return;
            }

            if (!gate.CanSync)
            {
                logger.LogWarning(
                    "Skipping customer {CustomerId}. {Reason}",
                    tenant.CustomerId,
                    gate.Reason ?? "Tenant is not eligible for synchronization.");
                return;
            }

            var context = TenantSyncContext.ForTenant(
                string.IsNullOrWhiteSpace(gate.LicensedCustomerId) ? tenant.CustomerId : gate.LicensedCustomerId,
                string.IsNullOrWhiteSpace(gate.LicensedProductId) ? tenant.TenantCode : gate.LicensedProductId);

            try
            {
                await coordinator.RunAsync(context, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Synchronization for customer {CustomerId} failed. Other tenants continue.",
                    context.CustomerId);
            }
        }
        finally
        {
            concurrency.Release();
        }
    }
}
