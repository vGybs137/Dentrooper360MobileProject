using System.Text.Json.Serialization;
namespace Clinic.Sync.Core.Push.Records;

public sealed class CorePushRequestPayload
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("changes")]
    public Dictionary<string, CorePushTableChanges>? Changes { get; init; }
}
