using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;

public sealed class CoreAckRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("created")]
    public IReadOnlyList<CoreAckCreatedIdentity>? Created { get; init; }

    [JsonPropertyName("errors")]
    public IReadOnlyList<CoreAckIssue>? Errors { get; init; }

    [JsonPropertyName("conflicts")]
    public IReadOnlyList<CoreAckIssue>? Conflicts { get; init; }
}
