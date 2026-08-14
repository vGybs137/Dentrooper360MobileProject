using Clinic.Contracts.Common;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Pull.Context;

namespace Clinic.Sync.Core.Pull.Orchestration;

public interface ICorePullSyncOrchestrator
{
    Task HandleAsync(CorePullSyncContext context, CancellationToken cancellationToken);
}

public sealed class CorePullSyncOrchestrator(
    ICorePullOutboxRepository outboxRepository,
    IEnumerable<ICorePullSyncTableHandler> handlers) : ICorePullSyncOrchestrator
{
    private readonly ICorePullOutboxRepository _outboxRepository = outboxRepository;
    private readonly Dictionary<string, ICorePullSyncTableHandler> _handlersByTableName =
        handlers.ToDictionary(handler => handler.TableName, StringComparer.OrdinalIgnoreCase);

    public async Task HandleAsync(CorePullSyncContext context, CancellationToken cancellationToken)
    {
        Guid? openBatchId = await _outboxRepository.FindOpenBatchIdAsync(
            context.CustomerId,
            context.RequestedEntityTypes,
            cancellationToken);

        if (openBatchId is Guid existingBatchId)
        {
            context.BatchId = existingBatchId;
            context.OutboxItems = [.. await _outboxRepository.LoadBatchAsync(
                context.CustomerId,
                existingBatchId,
                context.RequestedEntityTypes,
                cancellationToken)];
        }
        else
        {
            context.BatchId = Guid.NewGuid();
            context.OutboxItems = [.. await _outboxRepository.ClaimPendingAsync(
                context.CustomerId,
                context.BatchId,
                context.RequestedEntityTypes,
                context.Limit,
                context.SyncTimestamp,
                cancellationToken)];
        }

        if (context.OutboxItems.Count == 0)
        {
            context.BatchId = Guid.Empty;
            return;
        }

        foreach (string tableName in context.RequestedEntityTypes.Select(CorePullTableMap.GetTableName))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_handlersByTableName.TryGetValue(tableName, out ICorePullSyncTableHandler? handler))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PULL_SYNC_TABLE_HANDLER_NOT_REGISTERED",
                    Message = $"No core pull table handler registered for table {tableName}"
                });
                continue;
            }

            await handler.ProcessAsync(context, cancellationToken);
        }
    }
}
