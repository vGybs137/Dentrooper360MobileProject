using System.Text.Json.Serialization;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.Currencies;

public sealed class CorePushCurrencyPayload : ICorePushSyncTablePayload
{
    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("symbol")]
    public string? Symbol { get; init; }

    [JsonPropertyName("decimals")]
    public int? Decimals { get; init; }
}
