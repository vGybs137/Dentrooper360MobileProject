using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class AuthUserResponse
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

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
}
