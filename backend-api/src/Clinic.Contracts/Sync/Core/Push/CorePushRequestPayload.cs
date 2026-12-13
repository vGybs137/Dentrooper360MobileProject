using Clinic.Contracts.Sync.Common;
using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Push;

public sealed class CorePushRequestPayload
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("changes")]
    public Dictionary<string, SyncTableChanges>? Changes { get; init; }
}
