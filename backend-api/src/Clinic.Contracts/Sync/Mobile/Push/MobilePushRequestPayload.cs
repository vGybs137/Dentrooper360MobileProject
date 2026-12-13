using Clinic.Contracts.Sync.Common;
using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Mobile.Push;

public sealed class MobilePushRequestPayload
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("last_pulled_at")]
    public long? LastPulledAt { get; init; }

    [JsonPropertyName("changes")]
    public Dictionary<string, SyncTableChanges>? Changes { get; init; }
}
