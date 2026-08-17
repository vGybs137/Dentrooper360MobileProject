using Clinic.Sync.Common.Records;

namespace Clinic.Sync.Mobile.Push.Context;

public sealed class MobilePushSyncContext
{
    public Guid CustomerId { get; set; }

    public DateTimeOffset LastPulledSince { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public DateTimeOffset LastModifiedCursor { get; set; }

    public Dictionary<string, SyncTableChanges> Changes { get; set; } = [];
}
