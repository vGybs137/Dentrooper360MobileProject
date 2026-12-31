using Clinic.Contracts.Sync.Core.Ack;
using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Sync.Common;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Ack.Abstraction;
using Clinic.Sync.Core.Ack.Context;
using Clinic.Sync.Core.Pull.Records;

namespace Clinic.Sync.Core.Ack.Orchestration;

public sealed class CoreAckSyncOrchestrator(
    ICoreAckOutboxRepository outboxRepository,
    ICoreAckLiveEntityRepository liveEntityRepository) : ICoreAckSyncOrchestrator
{
    public const string TemporaryUnavailabilityCode = "CORE_APPLY_ATTRIBUTION_PENDING";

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

        Dictionary<Guid, CorePullOutboxItem> itemsByOperationId = context.OutboxItems
            .ToDictionary(item => item.Id);

        if (!TryBindAcknowledgements(context, itemsByOperationId))
        {
            throw new SyncBatchRejectedException();
        }

        await _liveEntityRepository.PrefetchAsync(context.CustomerId, context.OutboxItems, cancellationToken);

        HashSet<Guid> failed = [];
        HashSet<Guid> createdIds = [];
        HashSet<Guid> heldOpen = [];

        foreach (var issue in context.Errors)
            ApplyIssue(context, issue, SyncOperationStatus.Error, itemsByOperationId, failed, heldOpen);

        foreach (var issue in context.Conflicts)
            ApplyIssue(context, issue, SyncOperationStatus.Conflict, itemsByOperationId, failed, heldOpen);

        foreach (var created in context.Created)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!TryParseOperationId(created.OperationId, out Guid operationId) ||
                !itemsByOperationId.TryGetValue(operationId, out CorePullOutboxItem? item))
            {
                continue;
            }

            if (failed.Contains(item.Id) || heldOpen.Contains(item.Id))
                continue;

            if (!Guid.TryParse(created.MobileId, out Guid mobileId))
                continue;

            bool updated = _liveEntityRepository.SetCoreId(
                item.EntityType,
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

                failed.Add(item.Id);
                context.ErrorCount++;
                continue;
            }

            _outboxRepository.Mark(
                item.Id,
                SyncOperationStatus.Completed,
                context.SyncTimestamp,
                null,
                null);

            createdIds.Add(item.Id);
            context.CreatedCount++;
            context.AckedCount++;
        }

        foreach (CorePullOutboxItem item in context.OutboxItems)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (failed.Contains(item.Id) || createdIds.Contains(item.Id) || heldOpen.Contains(item.Id))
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

    private static bool TryBindAcknowledgements(
        CoreAckSyncContext context,
        Dictionary<Guid, CorePullOutboxItem> itemsByOperationId)
    {
        HashSet<Guid> seen = [];
        bool valid = true;

        foreach (CoreAckCreatedIdentity created in context.Created)
        {
            valid &= Bind(
                context,
                itemsByOperationId,
                seen,
                created.OperationId,
                created.Table,
                created.MobileId);
        }

        foreach (CoreAckIssue issue in context.Errors.Concat(context.Conflicts))
        {
            valid &= Bind(
                context,
                itemsByOperationId,
                seen,
                issue.OperationId,
                issue.Table,
                issue.MobileId);
        }

        return valid;
    }

    private static bool Bind(
        CoreAckSyncContext context,
        Dictionary<Guid, CorePullOutboxItem> itemsByOperationId,
        HashSet<Guid> seen,
        string? operationIdValue,
        string? table,
        string? mobileId)
    {
        if (!TryParseOperationId(operationIdValue, out Guid operationId))
        {
            context.Results.AddError(new ResponseError
            {
                Code = "ACK_OPERATION_ID_REQUIRED",
                Message = "operation_id is required to acknowledge a clinical operation."
            });
            return false;
        }

        if (!seen.Add(operationId))
        {
            context.Results.AddError(new ResponseError
            {
                Code = "ACK_OPERATION_AMBIGUOUS",
                Message = $"operation_id {operationIdValue} was acknowledged more than once."
            });
            return false;
        }

        if (!itemsByOperationId.TryGetValue(operationId, out CorePullOutboxItem? item))
        {
            context.Results.AddError(new ResponseError
            {
                Code = "ACK_OPERATION_FORGED",
                Message = $"operation_id {operationIdValue} does not belong to this tenant batch."
            });
            return false;
        }

        if (!CorePullTableMap.TryGetEntityType(table, out SyncEntityType entityType) ||
            entityType != item.EntityType ||
            !string.Equals(item.EntityId, mobileId, StringComparison.OrdinalIgnoreCase))
        {
            context.Results.AddError(new ResponseError
            {
                Code = "ACK_OPERATION_MISMATCH",
                Message = $"operation_id {operationIdValue} does not match {table} {mobileId}."
            });
            return false;
        }

        return true;
    }

    private void ApplyIssue(
        CoreAckSyncContext context,
        CoreAckIssue issue,
        SyncOperationStatus status,
        Dictionary<Guid, CorePullOutboxItem> itemsByOperationId,
        HashSet<Guid> failed,
        HashSet<Guid> heldOpen)
    {
        if (!TryParseOperationId(issue.OperationId, out Guid operationId) ||
            !itemsByOperationId.TryGetValue(operationId, out CorePullOutboxItem? item))
        {
            return;
        }

        if (string.Equals(issue.Code, TemporaryUnavailabilityCode, StringComparison.Ordinal))
        {
            heldOpen.Add(item.Id);
            context.Results.AddWarning(new ResponseError
            {
                Code = TemporaryUnavailabilityCode,
                Message = "Core apply is temporarily unavailable. The operation remains Processing."
            });
            return;
        }

        failed.Add(item.Id);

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

    private static bool TryParseOperationId(string? value, out Guid operationId) =>
        Guid.TryParse(value, out operationId) && operationId != Guid.Empty;
}
