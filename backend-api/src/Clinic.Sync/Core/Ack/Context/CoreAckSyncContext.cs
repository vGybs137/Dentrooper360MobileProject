using Clinic.Contracts.Sync.Core.Ack;
using Clinic.Domain.Enums;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Push.Context;

namespace Clinic.Sync.Core.Ack.Context;

public sealed class CoreAckSyncContext
{
    public Guid CustomerId { get; set; }

    public Guid BatchId { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public List<CoreAckCreatedIdentity> Created { get; set; } = [];

    public List<CoreAckIssue> Errors { get; set; } = [];

    public List<CoreAckIssue> Conflicts { get; set; } = [];

    public List<CorePullOutboxItem> OutboxItems { get; set; } = [];

    public int AckedCount { get; set; }

    public int CreatedCount { get; set; }

    public int ErrorCount { get; set; }

    public int ConflictCount { get; set; }

    public CorePushSyncContextResults Results { get; set; } = new();
}
