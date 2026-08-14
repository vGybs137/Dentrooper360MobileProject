using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Ack.Abstraction;
using Clinic.Sync.Core.Ack.Context;
using Clinic.Sync.Core.Pull.Records;

namespace Clinic.Sync.Core.Ack.Orchestration;

public interface ICoreAckSyncOrchestrator
{
    Task HandleAsync(CoreAckSyncContext context, CancellationToken cancellationToken);
}

public sealed class CoreAckSyncOrchestrator(
    ICoreAckOutboxRepository outboxRepository,
    ICoreAckLiveEntityRepository liveEntityRepository) : ICoreAckSyncOrchestrator
{
    private readonly ICoreAckOutboxRepository _outboxRepository = outboxRepository;
    private readonly ICoreAckLiveEntityRepository _liveEntityRepository = liveEntityRepository;

    public async Task HandleAsync(CoreAckSyncContext context, CancellationToken cancellationToken)
    {
        context.OutboxItems = [.. await _outboxRepository.LoadBatchAsync(
            context.CustomerId,
            context.BatchId,
            cancellationToken)];

        if (context.OutboxItems.Count == 0)
        {
            context.Results.AddError(new ResponseError
            {
                Code = "ACK_BATCH_NOT_FOUND",
                Message = "batch_id does not match an open pull batch for this customer."
            });
            return;
        }

        HashSet<(SyncEntityType Type, Guid Id)> failed = [];

        foreach (var issue in context.Errors)
            await ApplyIssueAsync(context, issue, SyncOperationStatus.Error, failed, cancellationToken);

        foreach (var issue in context.Conflicts)
            await ApplyIssueAsync(context, issue, SyncOperationStatus.Conflict, failed, cancellationToken);

        foreach (var created in context.Created)
        {
            if (!CorePullTableMap.TryGetEntityType(created.Table, out SyncEntityType entityType) ||
                !Guid.TryParse(created.MobileId, out Guid mobileId))
            {
                continue;
            }

            if (failed.Contains((entityType, mobileId)))
                continue;

            CorePullOutboxItem? item = FindItem(context, entityType, mobileId);
            if (item is null)
            {
                context.Results.AddWarning(new ResponseError
                {
                    Code = "ACK_CREATED_OUTBOX_NOT_FOUND",
                    Message = $"No outbox item in this batch for {created.Table} {created.MobileId}."
                });
                continue;
            }

            bool updated = await _liveEntityRepository.SetCoreIdAsync(
                context.CustomerId,
                entityType,
                mobileId,
                created.CoreId!,
                context.SyncTimestamp,
                cancellationToken);

            if (!updated)
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "ACK_LIVE_ROW_MISSING",
                    Message = $"No live {created.Table} row found for mobile_id {created.MobileId}."
                });

                await _outboxRepository.MarkAsync(
                    item.Id,
                    SyncOperationStatus.Error,
                    context.SyncTimestamp,
                    "ACK_LIVE_ROW_MISSING",
                    $"No live {created.Table} row found for mobile_id {created.MobileId}.",
                    cancellationToken);

                failed.Add((entityType, mobileId));
                context.ErrorCount++;
                continue;
            }

            await _outboxRepository.MarkAsync(
                item.Id,
                SyncOperationStatus.Completed,
                context.SyncTimestamp,
                null,
                null,
                cancellationToken);

            context.CreatedCount++;
            context.AckedCount++;
        }

        foreach (CorePullOutboxItem item in context.OutboxItems)
        {
            if (failed.Contains((item.EntityType, item.EntityId)))
                continue;

            bool alreadyHandled = context.Created.Any(created =>
                CorePullTableMap.TryGetEntityType(created.Table, out SyncEntityType type) &&
                type == item.EntityType &&
                Guid.TryParse(created.MobileId, out Guid id) &&
                id == item.EntityId);

            if (alreadyHandled)
                continue;

            await _liveEntityRepository.StampLastSyncedAtAsync(
                context.CustomerId,
                item.EntityType,
                item.EntityId,
                context.SyncTimestamp,
                cancellationToken);

            await _outboxRepository.MarkAsync(
                item.Id,
                SyncOperationStatus.Completed,
                context.SyncTimestamp,
                null,
                null,
                cancellationToken);

            context.AckedCount++;
        }
    }

    private async Task ApplyIssueAsync(
        CoreAckSyncContext context,
        Records.CoreAckIssue issue,
        SyncOperationStatus status,
        HashSet<(SyncEntityType Type, Guid Id)> failed,
        CancellationToken cancellationToken)
    {
        if (!CorePullTableMap.TryGetEntityType(issue.Table, out SyncEntityType entityType) ||
            !Guid.TryParse(issue.MobileId, out Guid mobileId))
        {
            return;
        }

        failed.Add((entityType, mobileId));

        CorePullOutboxItem? item = FindItem(context, entityType, mobileId);
        if (item is null)
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "ACK_ISSUE_OUTBOX_NOT_FOUND",
                Message = $"No outbox item in this batch for {issue.Table} {issue.MobileId}."
            });
            return;
        }

        await _outboxRepository.MarkAsync(
            item.Id,
            status,
            context.SyncTimestamp,
            issue.Code,
            issue.Message,
            cancellationToken);

        if (status == SyncOperationStatus.Error)
            context.ErrorCount++;
        else
            context.ConflictCount++;
    }

    private static CorePullOutboxItem? FindItem(
        CoreAckSyncContext context,
        SyncEntityType entityType,
        Guid mobileId)
    {
        return context.OutboxItems.FirstOrDefault(item =>
            item.EntityType == entityType && item.EntityId == mobileId);
    }
}
