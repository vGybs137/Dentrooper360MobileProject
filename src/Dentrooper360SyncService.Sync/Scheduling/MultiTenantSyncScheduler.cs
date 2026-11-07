using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Status;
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
    ILogger<MultiTenantSyncScheduler> logger,
    ISyncStatusStore? statusStore = null,
    ManualSyncQueue? manualSync = null)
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
                await RunManualRequestsAsync(concurrency, cancellationToken);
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
                if (manualSync is null)
                {
                    await Task.Delay(Interval, cancellationToken);
                }
                else
                {
                    await manualSync.WaitAsync(Interval, cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }

        logger.LogInformation("Multi-tenant synchronization scheduler stopped.");
    }

    private async Task RunManualRequestsAsync(SemaphoreSlim concurrency, CancellationToken cancellationToken)
    {
        if (manualSync is null)
        {
            return;
        }

        var requested = manualSync.Drain();
        if (requested.Count == 0)
        {
            return;
        }

        var byId = registry.GetAllTenants()
            .ToDictionary(tenant => tenant.CustomerId, StringComparer.OrdinalIgnoreCase);

        var tasks = new List<Task>(requested.Count);
        foreach (var customerId in requested)
        {
            if (!byId.TryGetValue(customerId, out var tenant))
            {
                logger.LogWarning(
                    "Manual sync requested for unknown customer {CustomerId}.",
                    customerId);
                statusStore?.RecordEligibility(customerId, canSync: false, reason: "Tenant is not registered.");
                continue;
            }

            tasks.Add(RunTenantAsync(tenant, concurrency, cancellationToken));
        }

        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks);
        }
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
                statusStore?.RecordEligibility(
                    tenant.CustomerId,
                    canSync: false,
                    reason: "Eligibility check failed: " + exception.Message);
                return;
            }

            statusStore?.RecordEligibility(
                tenant.CustomerId,
                gate.CanSync,
                gate.Reason,
                gate.LicensedCustomerId,
                gate.LicensedProductId);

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

            var startedAt = DateTimeOffset.UtcNow;
            // Status keys use the registry customer id so GUI tenant rows stay stable.
            statusStore?.MarkStarted(tenant.CustomerId, context.TenantCode, startedAt);

            try
            {
                var result = await coordinator.RunAsync(context, cancellationToken);
                statusStore?.RecordResult(result with { CustomerId = tenant.CustomerId });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                statusStore?.RecordResult(new SyncRunResult(
                    SyncRunStatus.Cancelled,
                    tenant.CustomerId,
                    context.TenantCode,
                    Guid.Empty,
                    startedAt,
                    DateTimeOffset.UtcNow,
                    null));
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Synchronization for customer {CustomerId} failed. Other tenants continue.",
                    context.CustomerId);
                statusStore?.RecordResult(new SyncRunResult(
                    SyncRunStatus.Failed,
                    tenant.CustomerId,
                    context.TenantCode,
                    Guid.Empty,
                    startedAt,
                    DateTimeOffset.UtcNow,
                    exception.Message));
            }
        }
        finally
        {
            concurrency.Release();
        }
    }
}
