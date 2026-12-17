using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Ack;

public sealed class CoreAckRequestPayload
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("created")]
    public List<CoreAckCreatedIdentity>? Created { get; init; }

    [JsonPropertyName("errors")]
    public List<CoreAckIssue>? Errors { get; init; }

    [JsonPropertyName("conflicts")]
    public List<CoreAckIssue>? Conflicts { get; init; }
}
