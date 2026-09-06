using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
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

        Dictionary<(SyncEntityType EntityType, string EntityId), SyncEntityOperation> merged = MergeEntries(context.OutboxEntries);

        string[] entityIds = [.. merged.Keys.Select(key => key.EntityId).Distinct()];
        SyncEntityType[] entityTypes = [.. merged.Keys.Select(key => key.EntityType).Distinct()];

        List<MobileSyncOutbox> existingPending = await _db.MobileSyncOutbox
            .Where(item =>
                item.CustomerId == context.CustomerId &&
                item.Status == SyncOperationStatus.Pending &&
                entityIds.Contains(item.EntityId) &&
                entityTypes.Contains(item.EntityType))
            .ToListAsync(cancellationToken);

        Dictionary<(SyncEntityType EntityType, string EntityId), MobileSyncOutbox> existingByKey =
            existingPending.ToDictionary(item => (item.EntityType, item.EntityId));

        foreach (KeyValuePair<(SyncEntityType EntityType, string EntityId), SyncEntityOperation> entry in merged)
        {
            if (existingByKey.TryGetValue(entry.Key, out MobileSyncOutbox? existing))
            {
                existing.Operation = MobilePushOutboxOperationMerger.Merge(existing.Operation, entry.Value);
                existing.CreatedAt = context.SyncTimestamp;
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
                CreatedAt = context.SyncTimestamp
            });
        }
    }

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
