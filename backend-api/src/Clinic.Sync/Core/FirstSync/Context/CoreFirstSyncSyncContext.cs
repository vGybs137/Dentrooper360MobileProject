using System.Text.Json;
using Clinic.Sync.Core.Push.Context;

namespace Clinic.Sync.Core.FirstSync.Context;

public sealed class CoreFirstSyncSyncContext
{
    public Guid BatchId { get; set; }

    public Guid CustomerId { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public DateTimeOffset LastModifiedCursor { get; set; }

    public Dictionary<string, List<JsonElement>> Changes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public CorePushSyncContextResults Results { get; set; } = new();
}
