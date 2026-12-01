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
public sealed class MultiTenantSyncScheduler
{
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromMinutes(2);

    public static readonly TimeSpan IdleBackoff = TimeSpan.FromMinutes(5);
    public const int DefaultMaxConcurrentTenants = 4;

    private readonly ITenantRegistry _registry;
    private readonly TenantSyncCoordinator _coordinator;
    private readonly ITenantSyncEligibility _eligibility;
    private readonly ILogger<MultiTenantSyncScheduler> _logger;
    private readonly ISyncStatusStore? _statusStore;
    private readonly ManualSyncQueue? _manualSync;
    private readonly SchedulerRuntimeSettings _settings;
    private readonly Dictionary<string, DateTimeOffset> _idleUntil = new(StringComparer.OrdinalIgnoreCase);

    public MultiTenantSyncScheduler(
        ITenantRegistry registry,
        TenantSyncCoordinator coordinator,
        ITenantSyncEligibility eligibility,
        ILogger<MultiTenantSyncScheduler> logger,
        ISyncStatusStore? statusStore = null,
        ManualSyncQueue? manualSync = null,
        SchedulerRuntimeSettings? runtimeSettings = null)
    {
        _registry = registry;
        _coordinator = coordinator;
        _eligibility = eligibility;
        _logger = logger;
        _statusStore = statusStore;
        _manualSync = manualSync;
        _settings = runtimeSettings ?? new SchedulerRuntimeSettings();
    }

    public TimeSpan Interval
    {
        get => _settings.Interval;
        set => _settings.Interval = value;
    }

    public int MaxConcurrentTenants
    {
        get => _settings.MaxConcurrentTenants;
        set => _settings.MaxConcurrentTenants = value;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Multi-tenant synchronization scheduler started. Interval is {IntervalSeconds} seconds. Max concurrent tenants is {MaxConcurrentTenants}.",
            Interval.TotalSeconds,
            MaxConcurrentTenants);

        var concurrency = new DynamicConcurrencyGate(() => MaxConcurrentTenants);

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
                _logger.LogError(exception, "Multi-tenant synchronization round failed. The service remains running.");
            }

            try
            {
                var interval = Interval;
                if (_manualSync is null)
                {
                    await Task.Delay(interval, cancellationToken);
                }
                else
                {
                    await _manualSync.WaitAsync(interval, cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation("Multi-tenant synchronization scheduler stopped.");
    }

    private async Task RunManualRequestsAsync(DynamicConcurrencyGate concurrency, CancellationToken cancellationToken)
    {
        if (_manualSync is null)
        {
            return;
        }

        var requested = _manualSync.Drain();
        if (requested.Count == 0)
        {
            return;
        }

        var byId = _registry.GetAllTenants()
            .ToDictionary(tenant => tenant.CustomerId, StringComparer.OrdinalIgnoreCase);

        var tasks = new List<Task>(requested.Count);
        foreach (var customerId in requested)
        {
            if (!byId.TryGetValue(customerId, out var tenant))
            {
                _logger.LogWarning(
                    "Manual sync requested for unknown customer {CustomerId}.",
                    customerId);
                _statusStore?.RecordEligibility(customerId, canSync: false, reason: "Tenant is not registered.");
                continue;
            }

            tasks.Add(RunTenantAsync(tenant, concurrency, cancellationToken));
        }

        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks);
        }
    }

    private async Task RunRoundAsync(DynamicConcurrencyGate concurrency, CancellationToken cancellationToken)
    {
        var tenants = _registry.GetEnabledTenants();
        if (tenants.Count == 0)
        {
            _logger.LogDebug("No enabled tenants are available for synchronization.");
            return;
        }

        var tasks = new List<Task>(tenants.Count);
        var now = DateTimeOffset.UtcNow;
        foreach (var tenant in tenants)
        {
            if (SyncIdleSchedule.ShouldSkipAutomaticRound(IdleUntil(tenant.CustomerId), now))
            {
                _logger.LogDebug(
                    "Skipping idle customer {CustomerId} until the backoff elapses.",
                    tenant.CustomerId);
                continue;
            }

            tasks.Add(RunTenantAsync(tenant, concurrency, cancellationToken));
        }

        await Task.WhenAll(tasks);
    }

    private async Task RunTenantAsync(
        TenantRegistration tenant,
        DynamicConcurrencyGate concurrency,
        CancellationToken cancellationToken)
    {
        await concurrency.WaitAsync(cancellationToken);
        try
        {
            TenantEligibilityResult gate;
            try
            {
                gate = await _eligibility.EvaluateAsync(tenant, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Eligibility check failed for customer {CustomerId}. The tenant was skipped.",
                    tenant.CustomerId);
                _statusStore?.RecordEligibility(
                    tenant.CustomerId,
                    canSync: false,
                    reason: "Eligibility check failed: " + exception.Message);
                return;
            }

            _statusStore?.RecordEligibility(
                tenant.CustomerId,
                gate.CanSync,
                gate.Reason,
                gate.LicensedCustomerId,
                gate.LicensedProductId);

            if (!gate.CanSync)
            {
                _logger.LogWarning(
                    "Skipping customer {CustomerId}. {Reason}",
                    tenant.CustomerId,
                    gate.Reason ?? "Tenant is not eligible for synchronization.");
                return;
            }

            var context = TenantSyncContext.ForTenant(
                string.IsNullOrWhiteSpace(gate.LicensedCustomerId) ? tenant.CustomerId : gate.LicensedCustomerId,
                string.IsNullOrWhiteSpace(gate.LicensedProductId) ? tenant.TenantCode : gate.LicensedProductId);

            var startedAt = DateTimeOffset.UtcNow;
            _statusStore?.MarkStarted(tenant.CustomerId, context.TenantCode, startedAt);

            try
            {
                var result = await _coordinator.RunAsync(context, cancellationToken);
                _statusStore?.RecordResult(result with { CustomerId = tenant.CustomerId });
                RememberIdle(tenant.CustomerId, result);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _statusStore?.RecordResult(new SyncRunResult(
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
                _logger.LogError(
                    exception,
                    "Synchronization for customer {CustomerId} failed. Other tenants continue.",
                    context.CustomerId);
                _statusStore?.RecordResult(new SyncRunResult(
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

    private DateTimeOffset? IdleUntil(string customerId) =>
        _idleUntil.TryGetValue(customerId, out DateTimeOffset until) ? until : null;

    private void RememberIdle(string customerId, SyncRunResult result)
    {
        DateTimeOffset? until = SyncIdleSchedule.NextIdleUntil(result, DateTimeOffset.UtcNow, IdleBackoff);
        if (until is null)
            _idleUntil.Remove(customerId);
        else
            _idleUntil[customerId] = until.Value;
    }
}
