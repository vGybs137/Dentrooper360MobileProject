using System.Text.Json.Serialization;

namespace Clinic.Sync.Mobile.Pull.Records;

public sealed class MobilePullAppointmentTypeRecord
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("name_en")]
    public required string NameEn { get; init; }

    [JsonPropertyName("name_ar")]
    public string? NameAr { get; init; }

    [JsonPropertyName("name_fr")]
    public string? NameFr { get; init; }

    [JsonPropertyName("color")]
    public string? Color { get; init; }
}
