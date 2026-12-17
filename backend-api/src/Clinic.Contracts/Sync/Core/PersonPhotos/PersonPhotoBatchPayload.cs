using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.PersonPhotos;

public sealed class PersonPhotoBatchPayload
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("photos")]
    public List<PersonPhotoPayload> Photos { get; init; } = [];
}

public sealed class PersonPhotoPayload
{
    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("profile_photo")]
    public string? ProfilePhoto { get; init; }

    [JsonPropertyName("source_updated_at")]
    public DateTimeOffset? SourceUpdatedAt { get; init; }
}

public sealed class PersonPhotoBatchResponsePayload
{
    public Guid CustomerId { get; set; }

    public Guid BatchId { get; set; }

    public int AppliedCount { get; set; }

    public int SkippedCount { get; set; }

    public IReadOnlyList<Clinic.Contracts.Common.ResponseError> Errors { get; set; } = [];
}
