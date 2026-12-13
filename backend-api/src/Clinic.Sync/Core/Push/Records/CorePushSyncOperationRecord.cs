using Clinic.Contracts.Sync.Core.Push;
using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Records;

public sealed record CorePushSyncOperationRecord<TPayload>
    where TPayload : ICorePushSyncTablePayload
{
    public required SyncEntityOperation Operation { get; init; }

    public required TPayload Payload { get; init; }
}
