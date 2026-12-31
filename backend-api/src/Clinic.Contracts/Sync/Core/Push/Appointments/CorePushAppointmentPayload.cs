using Clinic.Contracts.Sync.Core.Push;
using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Push.Appointments;

public sealed class CorePushAppointmentPayload : ICorePushSyncTablePayload
{
    [JsonPropertyName("operation_id")]
    public string? OperationId { get; init; }

    [JsonPropertyName("mobile_id")]
    public string? MobileId { get; init; }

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

    [JsonPropertyName("type_id")]
    public string? TypeId { get; init; }

    [JsonPropertyName("location_id")]
    public string? LocationId { get; init; }

    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("start_time")]
    public DateTimeOffset? StartTime { get; init; }

    [JsonPropertyName("end_time")]
    public DateTimeOffset? EndTime { get; init; }

    [JsonPropertyName("operator_id")]
    public string? OperatorId { get; init; }

    [JsonPropertyName("operator_core_id")]
    public string? OperatorCoreId { get; init; }

    [JsonPropertyName("operator_session_id")]
    public string? OperatorSessionId { get; init; }

    [JsonPropertyName("branch_id")]
    public string? BranchId { get; init; }
}
