using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Ack;

public sealed class CoreAckCreatedIdentity
{
    [JsonPropertyName("table")]
    public string? Table { get; init; }

    [JsonPropertyName("mobile_id")]
    public string? MobileId { get; init; }

    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }
}
