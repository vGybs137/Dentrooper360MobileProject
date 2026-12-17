using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos;

public sealed class PersonPhotoSyncRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("photos")]
    public List<PersonPhotoSyncItem> Photos { get; init; } = [];
}
