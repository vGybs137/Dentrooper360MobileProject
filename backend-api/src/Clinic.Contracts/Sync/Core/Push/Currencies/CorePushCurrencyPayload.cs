using Clinic.Contracts.Sync.Core.Push;
using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Push.Currencies;

public sealed class CorePushCurrencyPayload : ICorePushSyncTablePayload
{
    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    [JsonPropertyName("deleted_at")]
    public DateTimeOffset? DeletedAt { get; init; }

    [JsonPropertyName("symbol")]
    public string? Symbol { get; init; }

    [JsonPropertyName("decimals")]
    public int? Decimals { get; init; }
}
