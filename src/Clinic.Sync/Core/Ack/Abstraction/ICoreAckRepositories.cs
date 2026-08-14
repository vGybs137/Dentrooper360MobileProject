using Clinic.Domain.Enums;
using Clinic.Sync.Core.Pull.Records;

namespace Clinic.Sync.Core.Ack.Abstraction;

public interface ICoreAckOutboxRepository
{
    Task<IReadOnlyList<CorePullOutboxItem>> LoadBatchAsync(
        Guid customerId,
        Guid batchId,
        CancellationToken cancellationToken);

    void Mark(
        Guid outboxId,
        SyncOperationStatus status,
        DateTimeOffset timestamp,
        string? errorCode,
        string? errorMessage);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface ICoreAckLiveEntityRepository
{
    Task PrefetchAsync(
        Guid customerId,
        IReadOnlyList<CorePullOutboxItem> items,
        CancellationToken cancellationToken);

    bool SetCoreId(
        SyncEntityType entityType,
        Guid mobileId,
        string coreId,
        DateTimeOffset lastSyncedAt);

    bool StampLastSyncedAt(
        SyncEntityType entityType,
        Guid mobileId,
        DateTimeOffset lastSyncedAt);
}
