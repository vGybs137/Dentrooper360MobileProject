using Clinic.Contracts.Sync.Core.Push;
using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Push.ProviderWorkingHours;

public sealed class CorePushProviderWorkingHoursPayload : ICorePushSyncTablePayload
{
    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    [JsonPropertyName("deleted_at")]
    public DateTimeOffset? DeletedAt { get; init; }

    [JsonPropertyName("provider_id")]
    public string? ProviderId { get; init; }

    [JsonPropertyName("day_of_week")]
    public byte? DayOfWeek { get; init; }

    [JsonPropertyName("start_hour")]
    public TimeOnly? StartHour { get; init; }

    [JsonPropertyName("end_hour")]
    public TimeOnly? EndHour { get; init; }
}
