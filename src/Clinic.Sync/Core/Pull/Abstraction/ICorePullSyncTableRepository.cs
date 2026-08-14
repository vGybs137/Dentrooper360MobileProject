using Clinic.Domain.Enums;
using Clinic.Sync.Core.Pull.Context;

namespace Clinic.Sync.Core.Pull.Abstraction;

public interface ICorePullSyncTableRepository<TPayload>
{
    SyncEntityType EntityType { get; }

    Task<IReadOnlyList<(SyncEntityOperation Operation, TPayload Payload)>> LoadAsync(
        CorePullSyncContext context,
        CancellationToken cancellationToken);
}
