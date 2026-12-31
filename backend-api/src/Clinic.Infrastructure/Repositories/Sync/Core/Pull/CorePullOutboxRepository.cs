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

    public async Task<IReadOnlyList<CorePullOutboxItem>> LoadOpenBatchAsync(
        Guid customerId,
        IReadOnlyList<SyncEntityType> entityTypes,
        int limit,
        CancellationToken cancellationToken)
    {
        int pageSize = limit > 0 ? limit : Clinic.Sync.Core.Pull.Validation.CorePullRequestPayloadValidator.MaxLimit;
        IQueryable<MobileSyncOutbox> openRows = _db.MobileSyncOutbox
            .AsNoTracking()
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
                entityTypes.Contains(item.EntityType) &&
                item.OperatorId != null &&
                item.OperatorCoreId != null &&
                item.OperatorCoreId != "" &&
                item.OperatorCoreId != "-1" &&
                item.OperatorSessionId != null)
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

        if (rows.Count > 0)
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
            BatchId = row.BatchId,
            OperatorId = row.OperatorId,
            OperatorCoreId = row.OperatorCoreId,
            BranchId = row.BranchId,
            OperatorSessionId = row.OperatorSessionId
        };
    }
}
