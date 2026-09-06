using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class LogoutRequest
{
    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }
}
