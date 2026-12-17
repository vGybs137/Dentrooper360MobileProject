using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Mobile.Pull;

public sealed class MobilePullAppointmentRecord
{
    [JsonPropertyName("id")]
    public required Guid Id { get; init; }

    [JsonPropertyName("provider_id")]
    public required string ProviderId { get; init; }

    [JsonPropertyName("patient_id")]
    public Guid? PatientId { get; init; }

    [JsonPropertyName("type_id")]
    public string? TypeId { get; init; }

    [JsonPropertyName("location_id")]
    public string? LocationId { get; init; }

    [JsonPropertyName("subject")]
    public required string Subject { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("start_time")]
    public DateTimeOffset StartTime { get; init; }

    [JsonPropertyName("end_time")]
    public DateTimeOffset EndTime { get; init; }
}
