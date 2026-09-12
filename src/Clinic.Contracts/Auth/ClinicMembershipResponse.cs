using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class ClinicMembershipResponse
{
    [JsonPropertyName("customer_id")]
    public required string CustomerId { get; init; }

    [JsonPropertyName("provider_id")]
    public required string ProviderId { get; init; }

    [JsonPropertyName("clinic_display_name")]
    public string? ClinicDisplayName { get; init; }

    /// <summary>One of <see cref="MobileSyncScopeCodes"/>.</summary>
    [JsonPropertyName("sync_scope")]
    public required string SyncScope { get; init; }

    [JsonPropertyName("scope_version")]
    public required int ScopeVersion { get; init; }

    /// <summary>Normalized role name for this clinic membership (e.g. RECEPTION).</summary>
    [JsonPropertyName("role_name")]
    public string? RoleName { get; init; }

    [JsonPropertyName("is_active")]
    public required bool IsActive { get; init; }
}
