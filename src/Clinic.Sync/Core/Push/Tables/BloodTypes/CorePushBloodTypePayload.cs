using System.Text.Json.Serialization;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.BloodTypes;

public sealed class CorePushBloodTypePayload : ICorePushSyncTablePayload
{
    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    [JsonPropertyName("deleted_at")]
    public DateTimeOffset? DeletedAt { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }
}
