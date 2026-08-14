using System.Text.Json.Serialization;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.AppointmentTypes;

public sealed class CorePushAppointmentTypePayload : ICorePushSyncTablePayload
{
    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("name_en")]
    public string? NameEn { get; init; }

    [JsonPropertyName("name_ar")]
    public string? NameAr { get; init; }

    [JsonPropertyName("name_fr")]
    public string? NameFr { get; init; }

    [JsonPropertyName("color")]
    public int? Color { get; init; }
}
