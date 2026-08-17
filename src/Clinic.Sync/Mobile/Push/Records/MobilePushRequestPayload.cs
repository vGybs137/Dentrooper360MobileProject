using System.Text.Json.Serialization;
using Clinic.Sync.Common.Records;

namespace Clinic.Sync.Mobile.Push.Records;

public sealed class MobilePushRequestPayload
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("last_pulled_at")]
    public long? LastPulledAt { get; init; }

    [JsonPropertyName("changes")]
    public Dictionary<string, SyncTableChanges>? Changes { get; init; }
}
