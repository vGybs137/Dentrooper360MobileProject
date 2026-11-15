using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class SwitchClinicRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    /// <summary>
    /// Current refresh token to revoke after a successful switch.
    /// Optional so clients can still recover if the refresh was already rotated.
    /// </summary>
    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }

    [JsonPropertyName("device_id")]
    public string? DeviceId { get; init; }
}
