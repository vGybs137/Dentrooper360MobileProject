using Clinic.Domain.Enums;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Records;

namespace Clinic.Sync.Core.Pull.Context;

public sealed class CorePullSyncContext
{
    public Guid CustomerId { get; set; }

    public Guid BatchId { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public int Limit { get; set; }

    public IReadOnlyList<SyncEntityType> RequestedEntityTypes { get; set; } = [];

    public List<CorePullOutboxItem> OutboxItems { get; set; } = [];

    public Dictionary<string, CorePushTableChanges> Changes { get; set; } = [];

    public CorePushSyncContextResults Results { get; set; } = new();
}
