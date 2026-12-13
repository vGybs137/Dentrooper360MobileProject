using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Mobile.Push;

public sealed class MobilePushAppointmentTypeRecord
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("name_en")]
    public string? NameEn { get; init; }

    [JsonPropertyName("name_ar")]
    public string? NameAr { get; init; }

    [JsonPropertyName("name_fr")]
    public string? NameFr { get; init; }

    [JsonPropertyName("color")]
    public string? Color { get; init; }
}
