using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Pull;

public sealed class CorePullRequestPayload
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("tables")]
    public List<string>? Tables { get; init; }

    [JsonPropertyName("limit")]
    public int? Limit { get; init; }
}
