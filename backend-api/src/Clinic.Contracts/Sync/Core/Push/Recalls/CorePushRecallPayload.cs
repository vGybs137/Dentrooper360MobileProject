using Clinic.Contracts.Sync.Core.Push;
using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Push.Recalls;

public sealed class CorePushRecallPayload : ICorePushSyncTablePayload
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

    [JsonPropertyName("patient_id")]
    public string? PatientId { get; init; }

    [JsonPropertyName("appointment_id")]
    public string? AppointmentId { get; init; }

    [JsonPropertyName("service_code")]
    public string? ServiceCode { get; init; }

    [JsonPropertyName("service_name_en")]
    public string? ServiceNameEn { get; init; }

    [JsonPropertyName("service_name_ar")]
    public string? ServiceNameAr { get; init; }

    [JsonPropertyName("service_name_fr")]
    public string? ServiceNameFr { get; init; }

    [JsonPropertyName("interval")]
    public int? Interval { get; init; }

    [JsonPropertyName("reminder_interval")]
    public int? ReminderInterval { get; init; }

    [JsonPropertyName("date")]
    public DateTimeOffset? Date { get; init; }

    [JsonPropertyName("due_date")]
    public DateTimeOffset? DueDate { get; init; }

    [JsonPropertyName("note")]
    public string? Note { get; init; }

    [JsonPropertyName("is_active")]
    public bool? IsActive { get; init; }
}
