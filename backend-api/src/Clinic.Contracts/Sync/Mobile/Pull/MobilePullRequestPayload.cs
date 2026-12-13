using System.Text.Json;
using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Mobile.Pull;

public sealed class MobilePullRequestPayload
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("last_pulled_at")]
    public long? LastPulledAt { get; init; }

    [JsonPropertyName("schema_version")]
    public int? SchemaVersion { get; init; }

    [JsonPropertyName("migration")]
    public JsonElement? Migration { get; init; }

    /// <summary>
    /// Optional client hint. Server always decides and echoes the applied scope.
    /// </summary>
    [JsonPropertyName("sync_scope")]
    public string? SyncScope { get; init; }

    [JsonPropertyName("limit")]
    public int? Limit { get; init; }

    [JsonPropertyName("patient_after_id")]
    public string? PatientAfterId { get; init; }

    /// <summary>
    /// Older clients omit this and still receive photos. A paged client sets it to false.
    /// </summary>
    [JsonPropertyName("include_profile_photos")]
    public bool? IncludeProfilePhotos { get; init; }
}
