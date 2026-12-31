using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Pull.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Pull;

public sealed class CorePullOutboxRepository(ClinicDbContext db) : ICorePullOutboxRepository
{
    private readonly ClinicDbContext _db = db;
    private readonly CorePullClaimedPayloadFreezer _freezer = new(db);

    public async Task<IReadOnlyList<CorePullOutboxItem>> LoadOpenBatchAsync(
        Guid customerId,
        IReadOnlyList<SyncEntityType> entityTypes,
        int limit,
        CancellationToken cancellationToken)
    {
        int pageSize = limit > 0 ? limit : Clinic.Sync.Core.Pull.Validation.CorePullRequestPayloadValidator.MaxLimit;
        IQueryable<MobileSyncOutbox> openRows = _db.MobileSyncOutbox
            .Where(item =>
                item.CustomerId == customerId &&
                item.Status == SyncOperationStatus.Processing &&
                item.BatchId != null &&
                entityTypes.Contains(item.EntityType) &&
                item.OperatorId != null &&
                item.OperatorCoreId != null &&
                item.OperatorCoreId != "" &&
                item.OperatorCoreId != "-1" &&
                item.OperatorSessionId != null);

        Guid? batchId = await openRows
            .AsNoTracking()
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.EntityType)
            .ThenBy(item => item.Id)
            .Select(item => item.BatchId)
            .FirstOrDefaultAsync(cancellationToken);

        if (batchId is null)
            return [];

        List<MobileSyncOutbox> rows = await openRows
            .Where(item => item.BatchId == batchId)
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.EntityType)
            .ThenBy(item => item.Id)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        await _freezer.FreezeAsync(customerId, rows, cancellationToken);
        if (rows.Any(row => _db.Entry(row).Property(item => item.ClaimedPayload).IsModified))
            await _db.SaveChangesAsync(cancellationToken);

        return [.. rows.Select(CorePullClaimedPayloadFreezer.ToItem)];
    }

    public async Task<IReadOnlyList<CorePullOutboxItem>> ClaimPendingAsync(
        Guid customerId,
        Guid batchId,
        IReadOnlyList<SyncEntityType> entityTypes,
        int limit,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken)
    {
        List<Guid> candidateIds = await _db.MobileSyncOutbox
            .AsNoTracking()
            .Where(item =>
                item.CustomerId == customerId &&
                item.Status == SyncOperationStatus.Pending &&
                entityTypes.Contains(item.EntityType) &&
                item.OperatorId != null &&
                item.OperatorCoreId != null &&
                item.OperatorCoreId != "" &&
                item.OperatorCoreId != "-1" &&
                item.OperatorSessionId != null)
            .OrderBy(item => item.EntityType)
            .ThenBy(item => item.CreatedAt)
            .Take(limit)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        if (candidateIds.Count == 0)
            return [];

        if (_db.Database.IsRelational())
        {
            await _db.MobileSyncOutbox
                .Where(item =>
                    candidateIds.Contains(item.Id) &&
                    item.CustomerId == customerId &&
                    item.Status == SyncOperationStatus.Pending)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.Status, SyncOperationStatus.Processing)
                        .SetProperty(item => item.BatchId, batchId)
                        .SetProperty(item => item.ProcessedAt, timestamp),
                    cancellationToken);
        }
        else
        {
            List<MobileSyncOutbox> pending = await _db.MobileSyncOutbox
                .Where(item =>
                    candidateIds.Contains(item.Id) &&
                    item.Status == SyncOperationStatus.Pending)
                .ToListAsync(cancellationToken);

            foreach (MobileSyncOutbox row in pending)
            {
                row.Status = SyncOperationStatus.Processing;
                row.BatchId = batchId;
                row.ProcessedAt = timestamp;
            }

            // InMemory queries read the store, not unsaved tracked changes.
            await _db.SaveChangesAsync(cancellationToken);
        }

        List<MobileSyncOutbox> claimed = await _db.MobileSyncOutbox
            .Where(item =>
                item.CustomerId == customerId &&
                item.BatchId == batchId &&
                item.Status == SyncOperationStatus.Processing &&
                candidateIds.Contains(item.Id))
            .OrderBy(item => item.EntityType)
            .ThenBy(item => item.CreatedAt)
            .ToListAsync(cancellationToken);

        await _freezer.FreezeAsync(customerId, claimed, cancellationToken);
        if (claimed.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);

        return [.. claimed.Select(CorePullClaimedPayloadFreezer.ToItem)];
    }
}
