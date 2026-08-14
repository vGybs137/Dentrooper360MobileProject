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

    public async Task<Guid?> FindOpenBatchIdAsync(
        Guid customerId,
        IReadOnlyList<SyncEntityType> entityTypes,
        CancellationToken cancellationToken)
    {
        return await _db.MobileSyncOutbox
            .AsNoTracking()
            .Where(item =>
                item.CustomerId == customerId &&
                item.Status == SyncOperationStatus.Processing &&
                item.BatchId != null &&
                entityTypes.Contains(item.EntityType))
            .OrderBy(item => item.CreatedAt)
            .Select(item => item.BatchId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CorePullOutboxItem>> LoadBatchAsync(
        Guid customerId,
        Guid batchId,
        IReadOnlyList<SyncEntityType> entityTypes,
        CancellationToken cancellationToken)
    {
        List<MobileSyncOutbox> rows = await _db.MobileSyncOutbox
            .AsNoTracking()
            .Where(item =>
                item.CustomerId == customerId &&
                item.BatchId == batchId &&
                item.Status == SyncOperationStatus.Processing &&
                entityTypes.Contains(item.EntityType))
            .OrderBy(item => item.EntityType)
            .ThenBy(item => item.CreatedAt)
            .ToListAsync(cancellationToken);

        return [.. rows.Select(Map)];
    }

    public async Task<IReadOnlyList<CorePullOutboxItem>> ClaimPendingAsync(
        Guid customerId,
        Guid batchId,
        IReadOnlyList<SyncEntityType> entityTypes,
        int limit,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken)
    {
        List<MobileSyncOutbox> rows = await _db.MobileSyncOutbox
            .Where(item =>
                item.CustomerId == customerId &&
                item.Status == SyncOperationStatus.Pending &&
                entityTypes.Contains(item.EntityType))
            .OrderBy(item => item.EntityType)
            .ThenBy(item => item.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        foreach (MobileSyncOutbox row in rows)
        {
            row.Status = SyncOperationStatus.Processing;
            row.BatchId = batchId;
            row.ProcessedAt = timestamp;
        }

        await _db.SaveChangesAsync(cancellationToken);

        return [.. rows.Select(Map)];
    }

    private static CorePullOutboxItem Map(MobileSyncOutbox row)
    {
        return new CorePullOutboxItem
        {
            Id = row.Id,
            EntityType = row.EntityType,
            EntityId = row.EntityId,
            Operation = row.Operation,
            BatchId = row.BatchId
        };
    }
}
