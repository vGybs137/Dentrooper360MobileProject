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

    /// <summary>Linked clinical provider used for existing provider audit stamps.</summary>
    public string? ProviderId { get; set; }

    /// <summary>Authenticated operator resolved from the server session. Never a client body value.</summary>
    public Guid OperatorId { get; set; }

    /// <summary>Trusted Core operator identifier resolved from tenant-scoped persistence.</summary>
    public string? OperatorCoreId { get; set; }

    /// <summary>Originating clinical session. Traceability metadata only.</summary>
    public Guid OperatorSessionId { get; set; }

    /// <summary>Original session branch. Null until P3-02 and P3-07.</summary>
    public Guid? BranchId { get; set; }

    public List<MobilePushSyncOutboxEntry> OutboxEntries { get; } = [];
}
