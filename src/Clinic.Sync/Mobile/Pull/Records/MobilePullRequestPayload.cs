using System.Text.Json;
using System.Text.Json.Serialization;

namespace Clinic.Sync.Mobile.Pull.Records;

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
}
