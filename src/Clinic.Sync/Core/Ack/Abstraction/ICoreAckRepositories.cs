using Clinic.Domain.Enums;
using Clinic.Sync.Core.Ack.Context;
using Clinic.Sync.Core.Pull.Records;

namespace Clinic.Sync.Core.Ack.Abstraction;

public interface ICoreAckOutboxRepository
{
    Task<IReadOnlyList<CorePullOutboxItem>> LoadBatchAsync(
        Guid customerId,
        Guid batchId,
        CancellationToken cancellationToken);

    Task MarkAsync(
        Guid outboxId,
        SyncOperationStatus status,
        DateTimeOffset timestamp,
        string? errorCode,
        string? errorMessage,
        CancellationToken cancellationToken);
}

public interface ICoreAckLiveEntityRepository
{
    Task<bool> SetCoreIdAsync(
        Guid customerId,
        SyncEntityType entityType,
        Guid mobileId,
        string coreId,
        DateTimeOffset lastSyncedAt,
        CancellationToken cancellationToken);

    Task<bool> StampLastSyncedAtAsync(
        Guid customerId,
        SyncEntityType entityType,
        Guid mobileId,
        DateTimeOffset lastSyncedAt,
        CancellationToken cancellationToken);
}
