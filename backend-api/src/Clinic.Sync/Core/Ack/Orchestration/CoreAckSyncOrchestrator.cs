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

        await _liveEntityRepository.PrefetchAsync(context.CustomerId, context.OutboxItems, cancellationToken);

        Dictionary<(SyncEntityType Type, string Id), CorePullOutboxItem> itemsByKey = context.OutboxItems
            .GroupBy(item => (item.EntityType, item.EntityId))
            .ToDictionary(group => group.Key, group => group.First());

        HashSet<(SyncEntityType Type, string Id)> failed = [];
        HashSet<(SyncEntityType Type, string Id)> createdKeys = [];

        foreach (var issue in context.Errors)
            ApplyIssue(context, issue, SyncOperationStatus.Error, itemsByKey, failed);

        foreach (var issue in context.Conflicts)
            ApplyIssue(context, issue, SyncOperationStatus.Conflict, itemsByKey, failed);

        foreach (var created in context.Created)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!CorePullTableMap.TryGetEntityType(created.Table, out SyncEntityType entityType) ||
                string.IsNullOrWhiteSpace(created.MobileId) ||
                !Guid.TryParse(created.MobileId, out Guid mobileId))
            {
                continue;
            }

            var key = (entityType, created.MobileId);
            if (failed.Contains(key))
                continue;

            if (!itemsByKey.TryGetValue(key, out CorePullOutboxItem? item))
            {
                context.Results.AddWarning(new ResponseError
                {
                    Code = "ACK_CREATED_OUTBOX_NOT_FOUND",
                    Message = $"No outbox item in this batch for {created.Table} {created.MobileId}."
                });
                continue;
            }

            bool updated = _liveEntityRepository.SetCoreId(
                entityType,
                mobileId,
                created.CoreId!,
                context.SyncTimestamp);

            if (!updated)
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "ACK_LIVE_ROW_MISSING",
                    Message = $"No live {created.Table} row found for mobile_id {created.MobileId}."
                });

                _outboxRepository.Mark(
                    item.Id,
                    SyncOperationStatus.Error,
                    context.SyncTimestamp,
                    "ACK_LIVE_ROW_MISSING",
                    $"No live {created.Table} row found for mobile_id {created.MobileId}.");

                failed.Add(key);
                context.ErrorCount++;
                continue;
            }

            _outboxRepository.Mark(
                item.Id,
                SyncOperationStatus.Completed,
                context.SyncTimestamp,
                null,
                null);

            createdKeys.Add(key);
            context.CreatedCount++;
            context.AckedCount++;
        }

        foreach (CorePullOutboxItem item in context.OutboxItems)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var key = (item.EntityType, item.EntityId);
            if (failed.Contains(key) || createdKeys.Contains(key))
                continue;

            if (Guid.TryParse(item.EntityId, out Guid mobileId))
            {
                _liveEntityRepository.StampLastSyncedAt(
                    item.EntityType,
                    mobileId,
                    context.SyncTimestamp);
            }

            _outboxRepository.Mark(
                item.Id,
                SyncOperationStatus.Completed,
                context.SyncTimestamp,
                null,
                null);

            context.AckedCount++;
        }

        await _outboxRepository.SaveChangesAsync(cancellationToken);
    }

    private void ApplyIssue(
        CoreAckSyncContext context,
        Records.CoreAckIssue issue,
        SyncOperationStatus status,
        Dictionary<(SyncEntityType Type, string Id), CorePullOutboxItem> itemsByKey,
        HashSet<(SyncEntityType Type, string Id)> failed)
    {
        if (!CorePullTableMap.TryGetEntityType(issue.Table, out SyncEntityType entityType) ||
            string.IsNullOrWhiteSpace(issue.MobileId))
        {
            return;
        }

        var key = (entityType, issue.MobileId);
        failed.Add(key);

        if (!itemsByKey.TryGetValue(key, out CorePullOutboxItem? item))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "ACK_ISSUE_OUTBOX_NOT_FOUND",
                Message = $"No outbox item in this batch for {issue.Table} {issue.MobileId}."
            });
            return;
        }

        _outboxRepository.Mark(
            item.Id,
            status,
            context.SyncTimestamp,
            issue.Code,
            issue.Message);

        if (status == SyncOperationStatus.Error)
            context.ErrorCount++;
        else
            context.ConflictCount++;
    }
}
