using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;

public sealed class CorePullRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("tables")]
    public IReadOnlyList<string>? Tables { get; init; }

    [JsonPropertyName("limit")]
    public int? Limit { get; init; }
}
