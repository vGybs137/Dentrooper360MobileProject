using System.Text.Json;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Sync.Core.Pull.Context;

namespace Dentrooper360SyncService.Sync.Core.Pull.Abstraction;

public abstract class CorePullRowTableHandlerBase(
    ISyncChangeApplicator applicator,
    ILogger logger) : ICorePullTableHandler
{
    public abstract string TableName { get; }

    public async Task ProcessAsync(CorePullSyncContext context, CancellationToken cancellationToken)
    {
        if (!context.Batch.Changes.TryGetValue(TableName, out var changes))
        {
            return;
        }

        context.CreatedCount += await ApplyRows(
            context,
            "created",
            changes.Created,
            cancellationToken);

        context.UpdatedCount += await ApplyRows(
            context,
            "updated",
            changes.Updated,
            cancellationToken);

        context.DeletedCount += await ApplyRows(
            context,
            "deleted",
            changes.Deleted,
            cancellationToken);
    }

    private async Task<int> ApplyRows(
        CorePullSyncContext context,
        string operation,
        IReadOnlyList<JsonElement> rows,
        CancellationToken cancellationToken)
    {
        var applied = 0;

        foreach (var payload in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var mobileId = ReadString(payload, "mobile_id");
            var coreId = ReadString(payload, "core_id");
            ApplySyncChangeResult result;

            try
            {
                result = await applicator.ApplyAsync(
                    context.CustomerId,
                    TableName,
                    operation,
                    payload,
                    mobileId,
                    coreId,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "SP_ApplySyncChange failed for table {Table} operation {Operation}.",
                    TableName,
                    operation);

                context.Errors.Add(new CoreAckIssue
                {
                    Table = TableName,
                    MobileId = mobileId,
                    CoreId = coreId,
                    Code = "APPLY_FAILED",
                    Message = exception.Message,
                });
                continue;
            }

            if (!result.Succeeded)
            {
                var issue = new CoreAckIssue
                {
                    Table = TableName,
                    MobileId = mobileId,
                    CoreId = result.CoreId ?? coreId,
                    Code = result.ErrorCode ?? "APPLY_FAILED",
                    Message = result.ErrorMessage ?? "SP_ApplySyncChange failed.",
                };
                if (string.Equals(result.ErrorCode, "CONFLICT", StringComparison.Ordinal))
                {
                    context.Conflicts.Add(issue);
                }
                else
                {
                    context.Errors.Add(issue);
                }

                continue;
            }

            applied++;

            if (operation == "created")
            {
                context.Created.Add(new CoreAckCreatedIdentity
                {
                    Table = TableName,
                    MobileId = mobileId,
                    CoreId = result.CoreId ?? coreId ?? mobileId,
                });
            }
        }

        return applied;
    }

    private static string? ReadString(JsonElement payload, string name)
    {
        if (payload.ValueKind != JsonValueKind.Object || !payload.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }
}
