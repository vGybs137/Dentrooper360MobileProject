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

    /// <summary>
    /// <see cref="PairKinds.First"/> or <see cref="PairKinds.Additional"/>.
    /// </summary>
    [JsonPropertyName("pair_kind")]
    public required string PairKind { get; init; }

    /// <summary>
    /// Rotated device API key returned once. Use for pairing-authenticated calls
    /// (e.g. core sync / bootstrap). The QR registration key is not the long-term key.
    /// </summary>
    [JsonPropertyName("device_api_key")]
    public required string DeviceApiKey { get; init; }
}
