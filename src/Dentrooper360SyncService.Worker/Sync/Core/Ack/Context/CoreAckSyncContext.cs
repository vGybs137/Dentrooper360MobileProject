using Dentrooper360SyncService.Clinic;

namespace Dentrooper360SyncService.Sync.Core.Ack.Context;

public sealed class CoreAckSyncContext
{
    public required Guid CustomerId { get; init; }

    public required Guid BatchId { get; init; }

    public required IReadOnlyList<CoreAckCreatedIdentity> Created { get; init; }

    public required IReadOnlyList<CoreAckIssue> Errors { get; init; }

    public required IReadOnlyList<CoreAckIssue> Conflicts { get; init; }
}
