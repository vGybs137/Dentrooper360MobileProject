using Clinic.Contracts.Sync.Core.Push;
using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Push.Providers;

public sealed class CorePushProviderPayload : ICorePushSyncTablePayload
{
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

    [JsonPropertyName("username")]
    public string? Username { get; init; }

    [JsonPropertyName("password")]
    public string? Password { get; init; }

    [JsonPropertyName("color")]
    public int? Color { get; init; }

    /// <summary>Desktop role code (the segment after '@' on roles.id), a roles.id, or a normalized name.</summary>
    [JsonPropertyName("role_id")]
    public string? RoleId { get; init; }
}
