using Clinic.Domain.Enums;
using Clinic.Sync.Core.Pull.Context;
using Clinic.Sync.Core.Pull.Records;

namespace Clinic.Sync.Core.Pull.Abstraction;

public interface ICorePullOutboxRepository
{
    Task<Guid?> FindOpenBatchIdAsync(
        Guid customerId,
        IReadOnlyList<SyncEntityType> entityTypes,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CorePullOutboxItem>> LoadBatchAsync(
        Guid customerId,
        Guid batchId,
        IReadOnlyList<SyncEntityType> entityTypes,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CorePullOutboxItem>> ClaimPendingAsync(
        Guid customerId,
        Guid batchId,
        IReadOnlyList<SyncEntityType> entityTypes,
        int limit,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken);
}
