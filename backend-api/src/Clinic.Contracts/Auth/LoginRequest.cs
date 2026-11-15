using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class LoginRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("username")]
    public string? Username { get; init; }

    [JsonPropertyName("password")]
    public string? Password { get; init; }

    [JsonPropertyName("device_id")]
    public string? DeviceId { get; init; }
}
