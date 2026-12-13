using Clinic.Contracts.Sync.Common;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Context;

public sealed class MobilePushSyncContext
{
    public Guid CustomerId { get; set; }

    public DateTimeOffset LastPulledSince { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public DateTimeOffset LastModifiedCursor { get; set; }

    public Dictionary<string, SyncTableChanges> Changes { get; set; } = [];

    public string? ProviderId { get; set; }

    public List<MobilePushSyncOutboxEntry> OutboxEntries { get; } = [];
}
