using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Tenant;
using Microsoft.Extensions.Logging;

namespace Dentrooper360SyncService.Sync.Engine;

public sealed class NoOpSyncEngine(ILogger<NoOpSyncEngine> logger) : ISyncEngine
{
    public Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        logger.LogInformation(
            "No sync engine is attached. Sync run {SyncRunId} for customer {CustomerId} completed without work.",
            context.SyncRunId,
            context.CustomerId);

        var completedAt = DateTimeOffset.UtcNow;
        
        return Task.FromResult(new SyncRunResult(
            SyncRunStatus.Succeeded,
            context.CustomerId,
            context.TenantCode,
            context.SyncRunId,
            completedAt,
            completedAt,
            null));
    }
}
