using System.Text.Json.Serialization;

namespace Clinic.Sync.Mobile.Push.Records;

public sealed class MobilePushProviderWorkingHoursRecord
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("provider_id")]
    public string? ProviderId { get; init; }

    [JsonPropertyName("day_of_week")]
    public byte? DayOfWeek { get; init; }

    [JsonPropertyName("start_hour")]
    public TimeOnly? StartHour { get; init; }

    [JsonPropertyName("end_hour")]
    public TimeOnly? EndHour { get; init; }
}
