using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class PairResponse
{
    [JsonPropertyName("device_id")]
    public required string DeviceId { get; init; }

    [JsonPropertyName("customer_id")]
    public required string CustomerId { get; init; }

    [JsonPropertyName("paired_at")]
    public required DateTimeOffset PairedAt { get; init; }
}
