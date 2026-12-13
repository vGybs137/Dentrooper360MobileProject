using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Mobile.Pull;

public sealed class MobilePullRecallRecord
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("provider_id")]
    public required string ProviderId { get; init; }

    [JsonPropertyName("patient_id")]
    public required Guid PatientId { get; init; }

    [JsonPropertyName("appointment_id")]
    public Guid? AppointmentId { get; init; }

    [JsonPropertyName("service_code")]
    public string? ServiceCode { get; init; }

    [JsonPropertyName("service_name_en")]
    public required string ServiceNameEn { get; init; }

    [JsonPropertyName("service_name_ar")]
    public string? ServiceNameAr { get; init; }

    [JsonPropertyName("service_name_fr")]
    public string? ServiceNameFr { get; init; }

    [JsonPropertyName("interval")]
    public int Interval { get; init; }

    [JsonPropertyName("reminder_interval")]
    public int ReminderInterval { get; init; }

    [JsonPropertyName("date")]
    public DateTimeOffset Date { get; init; }

    [JsonPropertyName("due_date")]
    public DateTimeOffset DueDate { get; init; }

    [JsonPropertyName("note")]
    public string? Note { get; init; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; init; }
}
