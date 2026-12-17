using System.Text.Json.Serialization;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Push;

public sealed class CorePushRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("changes")]
    public Dictionary<string, SyncTableChanges>? Changes { get; init; }
}
