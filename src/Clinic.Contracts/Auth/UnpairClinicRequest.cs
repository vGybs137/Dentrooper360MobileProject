using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class UnpairClinicRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("device_id")]
    public string? DeviceId { get; init; }

    /// <summary>
    /// When unpairing the active clinic session, pass the current refresh token so its family is revoked.
    /// </summary>
    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }
}
