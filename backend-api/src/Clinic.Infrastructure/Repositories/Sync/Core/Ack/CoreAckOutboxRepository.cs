using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Core.Ack.Abstraction;
using Clinic.Sync.Core.Pull.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Ack;

public sealed class CoreAckOutboxRepository(ClinicDbContext db) : ICoreAckOutboxRepository
{
    private readonly ClinicDbContext _db = db;
    private readonly Dictionary<Guid, MobileSyncOutbox> _batchRows = [];

    public async Task<IReadOnlyList<CorePullOutboxItem>> LoadBatchAsync(
        Guid customerId,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        List<MobileSyncOutbox> rows = await _db.MobileSyncOutbox
            .Where(item =>
                item.CustomerId == customerId &&
                item.BatchId == batchId &&
                item.Status == SyncOperationStatus.Processing)
            .ToListAsync(cancellationToken);

        _batchRows.Clear();
        foreach (MobileSyncOutbox row in rows)
            _batchRows[row.Id] = row;

        return [.. rows.Select(row => new CorePullOutboxItem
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
        })];
    }

    public void Mark(
        Guid outboxId,
        SyncOperationStatus status,
        DateTimeOffset timestamp,
        string? errorCode,
        string? errorMessage)
    {
        if (!_batchRows.TryGetValue(outboxId, out MobileSyncOutbox? row))
            return;

        row.Status = status;
        row.ProcessedAt = timestamp;
        row.ErrorCode = errorCode;
        row.ErrorMessage = errorMessage;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}
