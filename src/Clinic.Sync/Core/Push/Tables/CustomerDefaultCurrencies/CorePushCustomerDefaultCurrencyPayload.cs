using System.Text.Json.Serialization;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.CustomerDefaultCurrencies;

public sealed class CorePushCustomerDefaultCurrencyPayload : ICorePushSyncTablePayload
{
    [JsonIgnore]
    public string? CoreId { get; init; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    [JsonPropertyName("deleted_at")]
    public DateTimeOffset? DeletedAt { get; init; }

    [JsonPropertyName("currency_id")]
    public string? CurrencyId { get; init; }
}
