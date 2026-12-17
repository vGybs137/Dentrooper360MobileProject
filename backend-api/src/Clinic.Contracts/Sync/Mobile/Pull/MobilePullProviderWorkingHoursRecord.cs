using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Mobile.Pull;

public sealed class MobilePullProviderWorkingHoursRecord
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("provider_id")]
    public required string ProviderId { get; init; }

    [JsonPropertyName("day_of_week")]
    public required byte DayOfWeek { get; init; }

    [JsonPropertyName("start_hour")]
    public required TimeOnly StartHour { get; init; }

    [JsonPropertyName("end_hour")]
    public required TimeOnly EndHour { get; init; }
}
