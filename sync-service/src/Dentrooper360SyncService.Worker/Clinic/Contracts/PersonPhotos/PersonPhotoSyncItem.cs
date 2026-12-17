using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos;

public sealed class PersonPhotoSyncItem
{
    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("profile_photo")]
    public string? ProfilePhoto { get; init; }
}
