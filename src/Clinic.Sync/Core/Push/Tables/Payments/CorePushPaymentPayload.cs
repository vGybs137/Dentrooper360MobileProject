using System.Text.Json.Serialization;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.Payments;

public sealed class CorePushPaymentPayload : ICorePushSyncTablePayload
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

    [JsonPropertyName("type_id")]
    public string? TypeId { get; init; }

    [JsonPropertyName("method_id")]
    public string? MethodId { get; init; }

    [JsonPropertyName("currency_id")]
    public string? CurrencyId { get; init; }

    [JsonPropertyName("status_id")]
    public string? StatusId { get; init; }

    [JsonPropertyName("amount")]
    public int? Amount { get; init; }

    [JsonPropertyName("date")]
    public DateTimeOffset? Date { get; init; }

    [JsonPropertyName("posted_date")]
    public DateTimeOffset? PostedDate { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("is_posted")]
    public bool? IsPosted { get; init; }

    [JsonPropertyName("is_active")]
    public bool? IsActive { get; init; }
}
