using Clinic.Domain.Enums;
using Clinic.Sync.Core.Pull.Records;

namespace Clinic.Sync.Core.Pull.Abstraction;

public interface ICorePullOutboxRepository
{
    Task<IReadOnlyList<CorePullOutboxItem>> LoadOpenBatchAsync(
        Guid customerId,
        IReadOnlyList<SyncEntityType> entityTypes,
        int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CorePullOutboxItem>> ClaimPendingAsync(
        Guid customerId,
        Guid batchId,
        IReadOnlyList<SyncEntityType> entityTypes,
        int limit,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken);
}
