using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.Push.Abstraction;
using Dentrooper360SyncService.Sync.Core.Push.Context;
using Dentrooper360SyncService.Sync.Core.Push.Sql;

namespace Dentrooper360SyncService.Sync.Core.Push.Orchestration;

public sealed class CorePushSyncOrchestrator(
    IClinicApiClient clinicApi,
    IEnumerable<ICorePushTableHandler> handlers,
    ICorePushOutboxAcknowledger outboxAcknowledger,
    ILogger<CorePushSyncOrchestrator> logger) : ICorePushSyncOrchestrator
{
    private readonly Dictionary<string, ICorePushTableHandler> handlersByTable =
        handlers.ToDictionary(handler => handler.TableName, StringComparer.OrdinalIgnoreCase);

    public async Task<CorePushSyncResult> HandleAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var batchId = Guid.NewGuid();
        var remaining = SyncTableNames.CorePushLimit;
        var changes = new Dictionary<string, SyncTableChanges>(StringComparer.OrdinalIgnoreCase);
        var claimedCount = 0;

        foreach (var tableName in SyncTableNames.CorePush)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (remaining <= 0)
            {
                break;
            }

            if (!handlersByTable.TryGetValue(tableName, out var handler))
            {
                continue;
            }

            IReadOnlyList<CorePushClaimedChange> claimed;
            try
            {
                claimed = await handler.ClaimAsync(batchId, remaining, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(
                    exception,
                    "Core push claim failed for table {TableName} in batch {BatchId}.",
                    tableName,
                    batchId);
                return new CorePushSyncResult(
                    false,
                    claimedCount > 0,
                    batchId,
                    claimedCount,
                    null,
                    $"Core push claim failed for table {tableName}.");
            }

            if (claimed.Count == 0)
            {
                continue;
            }

            changes[tableName] = ToTableChanges(claimed);
            claimedCount += claimed.Count;
            remaining -= claimed.Count;
        }

        if (claimedCount == 0)
        {
            logger.LogInformation("Core push found no pending outbox changes.");
            return new CorePushSyncResult(true, false, null, 0, null, null);
        }

        var push = await clinicApi.PushAsync(
            new CorePushRequest
            {
                CustomerId = customerId.ToString(),
                BatchId = batchId.ToString(),
                Changes = changes,
            },
            cancellationToken);

        if (!push.Succeeded || push.Data is null)
        {
            logger.LogWarning(
                "Clinic push failed for batch {BatchId}. {ErrorMessage}",
                batchId,
                push.ErrorMessage);
            return new CorePushSyncResult(
                false,
                true,
                batchId,
                claimedCount,
                push.Data,
                push.ErrorMessage ?? "Clinic API push failed.");
        }

        try
        {
            await outboxAcknowledger.AcknowledgeAsync(batchId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(
                exception,
                "Core push outbox ack failed for batch {BatchId} after Clinic accepted the push.",
                batchId);
            return new CorePushSyncResult(
                false,
                true,
                batchId,
                claimedCount,
                push.Data,
                "Core push outbox acknowledge failed.");
        }

        if (push.Data.Errors is { Count: > 0 })
        {
            logger.LogWarning(
                "Clinic push for batch {BatchId} completed with {ErrorCount} soft error(s).",
                batchId,
                push.Data.Errors.Count);
            return new CorePushSyncResult(
                false,
                true,
                batchId,
                claimedCount,
                push.Data,
                push.Data.Errors[0].Message ?? "Clinic push returned row errors.");
        }

        logger.LogInformation(
            "Clinic push for batch {BatchId} succeeded with {ClaimedCount} change(s).",
            batchId,
            claimedCount);

        return new CorePushSyncResult(true, true, batchId, claimedCount, push.Data, null);
    }

    internal static SyncTableChanges ToTableChanges(IReadOnlyList<CorePushClaimedChange> claimed)
    {
        var changes = new SyncTableChanges();

        foreach (var row in claimed)
        {
            switch (row.Operation)
            {
                case 0:
                    changes.Created.Add(row.Payload);
                    break;
                case 1:
                    changes.Updated.Add(row.Payload);
                    break;
                case 2:
                    changes.Deleted.Add(row.Payload);
                    break;
                default:
                    changes.Updated.Add(row.Payload);
                    break;
            }
        }

        return changes;
    }
}
