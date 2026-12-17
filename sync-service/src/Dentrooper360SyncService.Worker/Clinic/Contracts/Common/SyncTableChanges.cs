using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Common;

public sealed class SyncTableChanges
{
    [JsonPropertyName("created")]
    public List<JsonElement> Created { get; init; } = [];

    [JsonPropertyName("updated")]
    public List<JsonElement> Updated { get; init; } = [];

    [JsonPropertyName("deleted")]
    public List<JsonElement> Deleted { get; init; } = [];
}
