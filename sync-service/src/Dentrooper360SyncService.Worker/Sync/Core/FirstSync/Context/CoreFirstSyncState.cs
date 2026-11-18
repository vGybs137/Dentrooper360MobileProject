using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Sync.Core.FirstSync.Context;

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

    [JsonPropertyName("last_offset")]
    public int? LastOffset { get; set; }
}
