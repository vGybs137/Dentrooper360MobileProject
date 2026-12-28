using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

/// <summary>
/// DPAPI-protected Core credential state for one tenant. Records written before format version 2 hold
/// only <c>refresh_token</c>, <c>customer_id</c> and <c>product_id</c> and are migrated on first use.
/// </summary>
public sealed class CoreAuthPersistedRefresh
{
    public const int CurrentFormatVersion = 2;

    public const string ActiveState = "active";

    /// <summary>Automatic provisioning is forbidden until an operator resets the tenant credentials.</summary>
    public const string BlockedState = "blocked";

    [JsonPropertyName("format_version")]
    public int FormatVersion { get; init; }

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }

    [JsonPropertyName("customer_id")]
    public required Guid CustomerId { get; init; }

    [JsonPropertyName("product_id")]
    public required string ProductId { get; init; }

    /// <summary>Installation identifier the Core session was provisioned with; null when the session predates it.</summary>
    [JsonPropertyName("installation_id")]
    public string? InstallationId { get; init; }

    [JsonPropertyName("state")]
    public string? State { get; init; }

    /// <summary>Backend error code that blocked automatic provisioning.</summary>
    [JsonPropertyName("blocked_reason")]
    public string? BlockedReason { get; init; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    [JsonIgnore]
    public bool IsLegacy => FormatVersion < CurrentFormatVersion;

    [JsonIgnore]
    public bool IsBlocked => !IsLegacy && string.Equals(State, BlockedState, StringComparison.Ordinal);
}
