using Clinic.Sync.Common.Records;

namespace Clinic.Sync.Core.Push.Context;

public sealed class CorePushSyncContext
{
    public Guid BatchId { get; set; }

    public Guid CustomerId { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public DateTimeOffset LastModifiedCursor { get; set; }

    public Dictionary<string, SyncTableChanges> Changes { get; set; } = [];

    public CorePushSyncContextResults Results { get; set; } = new();
}
