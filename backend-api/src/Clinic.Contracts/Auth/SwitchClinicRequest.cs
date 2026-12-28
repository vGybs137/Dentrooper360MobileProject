using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class SwitchClinicRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    /// <summary>
    /// Active device_refresh token bound to the target clinic registration.
    /// Required so clinic switching rotates only the target registration's own session
    /// and never issues cross-registration credentials.
    /// </summary>
    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }

    [JsonPropertyName("device_id")]
    public string? DeviceId { get; init; }
}
