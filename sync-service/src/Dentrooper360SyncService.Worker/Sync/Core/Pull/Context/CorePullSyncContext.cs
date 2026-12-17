using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Context;

public sealed class CorePullSyncContext
{
    public required Guid CustomerId { get; init; }

    public CorePullResponse Batch { get; set; } = new();

    public List<CoreAckCreatedIdentity> Created { get; } = [];

    public List<CoreAckIssue> Errors { get; } = [];

    public List<CoreAckIssue> Conflicts { get; } = [];

    public int CreatedCount { get; set; }

    public int UpdatedCount { get; set; }

    public int DeletedCount { get; set; }
}
