using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Mobile.Push;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Context;
using Clinic.Sync.Mobile.Push.Helpers;
using Clinic.Sync.Mobile.Push.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Push;

public sealed class MobilePushSyncOutboxRepository(ClinicDbContext db) : IMobilePushSyncOutboxRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task EnqueueAsync(MobilePushSyncContext context, CancellationToken cancellationToken)
    {
        if (context.OutboxEntries.Count == 0)
            return;

        RequireTrustedAttribution(context);

        Dictionary<(SyncEntityType EntityType, string EntityId), SyncEntityOperation> merged = MergeEntries(context.OutboxEntries);

        string[] entityIds = [.. merged.Keys.Select(key => key.EntityId).Distinct()];
        SyncEntityType[] entityTypes = [.. merged.Keys.Select(key => key.EntityType).Distinct()];

        List<MobileSyncOutbox> existingOpen = await _db.MobileSyncOutbox
            .Where(item =>
                item.CustomerId == context.CustomerId &&
                (item.Status == SyncOperationStatus.Pending || item.Status == SyncOperationStatus.Processing) &&
                entityIds.Contains(item.EntityId) &&
                entityTypes.Contains(item.EntityType))
            .ToListAsync(cancellationToken);

        foreach (KeyValuePair<(SyncEntityType EntityType, string EntityId), SyncEntityOperation> entry in merged)
        {
            List<MobileSyncOutbox> matching = [.. existingOpen.Where(item =>
                item.EntityType == entry.Key.EntityType &&
                item.EntityId == entry.Key.EntityId)];

            foreach (MobileSyncOutbox existing in matching)
            {
                if (!IsSameAuthorizationContext(existing, context))
                {
                    throw new MobilePushAuthorConflictException(
                        entry.Key.EntityType.ToString(),
                        entry.Key.EntityId);
                }
            }

            MobileSyncOutbox? pendingSameAuthor = matching.Find(item =>
                item.Status == SyncOperationStatus.Pending);

            if (pendingSameAuthor is not null)
            {
                pendingSameAuthor.Operation = MobilePushOutboxOperationMerger.Merge(
                    pendingSameAuthor.Operation,
                    entry.Value);
                continue;
            }

            _db.MobileSyncOutbox.Add(new MobileSyncOutbox
            {
                Id = Guid.NewGuid(),
                CustomerId = context.CustomerId,
                EntityType = entry.Key.EntityType,
                EntityId = entry.Key.EntityId,
                Operation = entry.Value,
                Status = SyncOperationStatus.Pending,
                CreatedAt = context.SyncTimestamp,
                OperatorId = context.OperatorId,
                OperatorCoreId = context.OperatorCoreId,
                BranchId = context.BranchId,
                OperatorSessionId = context.OperatorSessionId
            });
        }
    }

    private static void RequireTrustedAttribution(MobilePushSyncContext context)
    {
        if (context.OperatorId == Guid.Empty ||
            context.OperatorSessionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(context.OperatorCoreId))
        {
            throw new MobilePushMissingAttributionException();
        }
    }

    private static bool IsSameAuthorizationContext(MobileSyncOutbox existing, MobilePushSyncContext context) =>
        existing.CustomerId == context.CustomerId &&
        existing.OperatorId == context.OperatorId &&
        !string.IsNullOrWhiteSpace(existing.OperatorCoreId) &&
        string.Equals(existing.OperatorCoreId, context.OperatorCoreId, StringComparison.Ordinal) &&
        existing.BranchId == context.BranchId &&
        existing.OperatorSessionId is not null &&
        existing.OperatorSessionId != Guid.Empty;

    private static Dictionary<(SyncEntityType EntityType, string EntityId), SyncEntityOperation> MergeEntries(
        IReadOnlyList<MobilePushSyncOutboxEntry> entries)
    {
        Dictionary<(SyncEntityType EntityType, string EntityId), SyncEntityOperation> merged = new();

        foreach (MobilePushSyncOutboxEntry entry in entries)
        {
            (SyncEntityType EntityType, string EntityId) key = (entry.EntityType, entry.EntityId);

            merged[key] = merged.TryGetValue(key, out SyncEntityOperation existing)
                ? MobilePushOutboxOperationMerger.Merge(existing, entry.Operation)
                : entry.Operation;
        }

        return merged;
    }
}
