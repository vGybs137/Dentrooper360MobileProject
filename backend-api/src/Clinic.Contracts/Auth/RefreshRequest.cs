using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class RefreshRequest
{
    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }

    [JsonPropertyName("device_id")]
    public string? DeviceId { get; init; }
}
