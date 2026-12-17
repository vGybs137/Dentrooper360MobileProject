using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Sync.Common.Tables;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Context;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Orchestration;

public sealed class CorePullSyncOrchestrator(
    IClinicApiClient clinicApi,
    IEnumerable<ICorePullTableHandler> handlers,
    ILogger<CorePullSyncOrchestrator> logger) : ICorePullSyncOrchestrator
{
    private readonly Dictionary<string, ICorePullTableHandler> handlersByTable =
        handlers.ToDictionary(handler => handler.TableName, StringComparer.OrdinalIgnoreCase);

    public async Task<CorePullSyncResult> HandleAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var pull = await clinicApi.PullAsync(
            new CorePullRequest
            {
                CustomerId = customerId.ToString(),
                Tables = SyncTableNames.CorePull,
                Limit = SyncTableNames.CorePullLimit,
            },
            cancellationToken);

        if (!pull.Succeeded || pull.Data is null)
        {
            logger.LogWarning("Clinic pull failed. {ErrorMessage}", pull.ErrorMessage);

            return new CorePullSyncResult(false, false, null, pull.ErrorMessage ?? "Clinic API pull failed.");
        }

        var batch = pull.Data;

        if (batch.BatchId == Guid.Empty || !HasChanges(batch))
        {
            logger.LogInformation("Clinic pull returned no changes.");

            return new CorePullSyncResult(true, false, null, null);
        }

        var context = new CorePullSyncContext
        {
            CustomerId = customerId,
            Batch = batch,
        };

        foreach (var tableName in OrderedTables(batch))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!handlersByTable.TryGetValue(tableName, out var handler))
            {
                context.Errors.Add(new CoreAckIssue
                {
                    Table = tableName,
                    Code = "CORE_PULL_SYNC_TABLE_HANDLER_NOT_REGISTERED",
                    Message = $"No core pull table handler registered for table {tableName}",
                });
                continue;
            }

            await handler.ProcessAsync(context, cancellationToken);
        }

        return new CorePullSyncResult(true, true, context, null);
    }

    private static IEnumerable<string> OrderedTables(CorePullResponse batch)
    {
        var remaining = new HashSet<string>(batch.Changes.Keys, StringComparer.OrdinalIgnoreCase);
        foreach (var tableName in SyncTableNames.CorePull)
        {
            if (remaining.Remove(tableName))
            {
                yield return tableName;
            }
        }

        foreach (var tableName in remaining)
        {
            yield return tableName;
        }
    }

    private static bool HasChanges(CorePullResponse batch) =>
        batch.Changes.Values.Any(changes =>
            changes.Created.Count > 0 || changes.Updated.Count > 0 || changes.Deleted.Count > 0);
}
