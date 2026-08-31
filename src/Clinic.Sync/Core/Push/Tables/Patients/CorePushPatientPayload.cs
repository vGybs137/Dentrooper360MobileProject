using System.Text.Json.Serialization;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.Patients;

public sealed class CorePushPatientPayload : ICorePushSyncTablePayload
{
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

    [JsonPropertyName("person_id")]
    public string? PersonId { get; init; }

    [JsonPropertyName("currency_id")]
    public string? CurrencyId { get; init; }

    [JsonPropertyName("is_vip")]
    public bool? IsVip { get; init; }

    [JsonPropertyName("vip_status_date")]
    public DateTimeOffset? VipStatusDate { get; init; }

    [JsonPropertyName("file_date")]
    public DateTimeOffset? FileDate { get; init; }

    [JsonPropertyName("balance")]
    public int? Balance { get; init; }
}
