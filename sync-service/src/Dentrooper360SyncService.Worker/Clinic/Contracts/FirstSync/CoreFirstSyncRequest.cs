using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;

public sealed class CoreFirstSyncRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    /// <summary>
    /// Flat table → records map (no created/updated/deleted wrappers).
    /// </summary>
    [JsonPropertyName("changes")]
    public Dictionary<string, List<JsonElement>>? Changes { get; init; }
}
