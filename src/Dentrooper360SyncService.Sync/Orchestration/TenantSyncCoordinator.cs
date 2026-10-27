using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Tenant;
using Microsoft.Extensions.Logging;

namespace Dentrooper360SyncService.Sync.Orchestration;

public sealed class TenantSyncCoordinator(
    ISyncEngine engine,
    TenantExecutionLock executionLock,
    ILogger<TenantSyncCoordinator> logger)
{
    public async Task<SyncRunResult> RunAsync(TenantSyncContext tenant, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        ArgumentException.ThrowIfNullOrWhiteSpace(tenant.CustomerId);

        var context = tenant.BeginRun();
        var startedAt = DateTimeOffset.UtcNow;

        if (!executionLock.TryAcquire(context.CustomerId))
        {
            logger.LogInformation(
                "Customer {CustomerId} is already synchronizing. Sync run {SyncRunId} was skipped.",
                context.CustomerId,
                context.SyncRunId);

            return new SyncRunResult(
                SyncRunStatus.Skipped,
                context.CustomerId,
                context.TenantCode,
                context.SyncRunId,
                startedAt,
                DateTimeOffset.UtcNow,
                null);
        }

        try
        {
            logger.LogInformation(
                "Starting sync run {SyncRunId} for customer {CustomerId}.",
                context.SyncRunId,
                context.CustomerId);

            var result = await engine.RunAsync(context, cancellationToken);

            if (result.Status == SyncRunStatus.Failed)
            {
                logger.LogWarning(
                    "Sync run {SyncRunId} for customer {CustomerId} failed. {ErrorMessage}",
                    context.SyncRunId,
                    context.CustomerId,
                    result.ErrorMessage);
            }
            else
            {
                logger.LogInformation(
                    "Sync run {SyncRunId} for customer {CustomerId} completed with status {Status}.",
                    context.SyncRunId,
                    context.CustomerId,
                    result.Status);
            }

            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation(
                "Sync run {SyncRunId} for customer {CustomerId} was cancelled.",
                context.SyncRunId,
                context.CustomerId);

            return new SyncRunResult(
                SyncRunStatus.Cancelled,
                context.CustomerId,
                context.TenantCode,
                context.SyncRunId,
                startedAt,
                DateTimeOffset.UtcNow,
                null);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Sync run {SyncRunId} for customer {CustomerId} failed. The service remains running.",
                context.SyncRunId,
                context.CustomerId);

            return new SyncRunResult(
                SyncRunStatus.Failed,
                context.CustomerId,
                context.TenantCode,
                context.SyncRunId,
                startedAt,
                DateTimeOffset.UtcNow,
                exception.Message);
        }
        finally
        {
            executionLock.Release(context.CustomerId);
        }
    }
}
