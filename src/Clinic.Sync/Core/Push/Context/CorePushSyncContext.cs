using Clinic.Sync.Core.Push.Records;

namespace Clinic.Sync.Core.Push.Context;

public sealed class CorePushSyncContext
{
    public Guid BatchId { get; set; }

    public Guid CustomerId { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public Dictionary<string, CorePushTableChanges> Changes { get; set; } = [];

    public CorePushSyncContextResults Results { get; set; } = new();
}
