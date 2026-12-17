using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;

public enum CoreFirstSyncStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Failed = 3,
}

public sealed class CoreFirstSyncState
{
    [JsonPropertyName("status")]
    public CoreFirstSyncStatus Status { get; set; } = CoreFirstSyncStatus.Pending;

    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    [JsonPropertyName("last_error")]
    public string? LastError { get; set; }

    [JsonPropertyName("last_table")]
    public string? LastTable { get; set; }

    /// <summary>
    /// core_id of the last row committed for <see cref="LastTable"/>. The next read seeks after this key.
    /// Null starts at the first row of that table. Older files stored a row count in <see cref="LastOffset"/>;
    /// that count is not a key, so a missing last_key restarts the current table.
    /// </summary>
    [JsonPropertyName("last_key")]
    public string? LastKey { get; set; }

    [JsonPropertyName("last_offset")]
    public int? LastOffset { get; set; }

    /// <summary>
    /// Lookup tables before persons were accepted. Later cycles do not post them again.
    /// </summary>
    [JsonPropertyName("lookups_acknowledged")]
    public bool LookupsAcknowledged { get; set; }

    /// <summary>
    /// Batch id of a post whose result was not confirmed. The next attempt reuses it.
    /// </summary>
    [JsonPropertyName("pending_batch_id")]
    public string? PendingBatchId { get; set; }

    /// <summary>
    /// The state file could not be recovered. Do not start the sync from the beginning.
    /// </summary>
    [JsonPropertyName("blocked")]
    public bool Blocked { get; set; }
}
