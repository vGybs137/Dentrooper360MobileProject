using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class AuthUserResponse
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("operator_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OperatorId { get; init; }

    [JsonPropertyName("customer_id")]
    public required string CustomerId { get; init; }

    [JsonPropertyName("full_name")]
    public required string FullName { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("currency_symbol")]
    public string? CurrencySymbol { get; init; }

    [JsonPropertyName("color")]
    public int? Color { get; init; }

    /// <summary>One of <see cref="MobileSyncScopeCodes"/>.</summary>
    [JsonPropertyName("sync_scope")]
    public required string SyncScope { get; init; }

    [JsonPropertyName("scope_version")]
    public required int ScopeVersion { get; init; }

    /// <summary>Normalized role name (e.g. RECEPTION, PROVIDER).</summary>
    [JsonPropertyName("role_name")]
    public string? RoleName { get; init; }

    [JsonPropertyName("provider_session_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ProviderSessionId { get; init; }

    [JsonPropertyName("provider_session_token")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ProviderSessionToken { get; init; }

    [JsonPropertyName("provider_session_expires_at")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? ProviderSessionExpiresAt { get; init; }

    [JsonPropertyName("provider_session_absolute_expires_at")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? ProviderSessionAbsoluteExpiresAt { get; init; }
}
