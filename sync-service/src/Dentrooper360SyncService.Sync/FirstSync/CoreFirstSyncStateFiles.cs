using System.Text.Json;
using System.Text.Json.Serialization;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Sync.FirstSync;

/// <summary>
/// Writes the durable per-tenant first-sync marker used by the Worker.
/// JSON shape matches <c>FileCoreFirstSyncStateStore</c>.
/// </summary>
public static class CoreFirstSyncStateFiles
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string PathFor(string configDirectory) =>
        TenantLayout.FirstSyncStatePath(configDirectory);

    public static void MarkPending(string configDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configDirectory);

        Directory.CreateDirectory(configDirectory);
        var path = PathFor(configDirectory);
        var payload = new MarkerPayload
        {
            Status = "pending",
            UpdatedAt = DateTimeOffset.UtcNow,
        };

        File.WriteAllText(path, JsonSerializer.Serialize(payload, JsonOptions) + Environment.NewLine);
    }

    public static bool Exists(string configDirectory) =>
        File.Exists(PathFor(configDirectory));

    private sealed class MarkerPayload
    {
        [JsonPropertyName("status")]
        public string Status { get; init; } = "pending";

        [JsonPropertyName("updated_at")]
        public DateTimeOffset UpdatedAt { get; init; }

        [JsonPropertyName("last_error")]
        public string? LastError { get; init; }
    }
}
