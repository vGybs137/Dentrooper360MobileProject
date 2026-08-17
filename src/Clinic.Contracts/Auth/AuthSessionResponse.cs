using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public class AuthSessionResponse
{
    [JsonPropertyName("access_token")]
    public required string AccessToken { get; init; }

    [JsonPropertyName("refresh_token")]
    public required string RefreshToken { get; init; }

    [JsonPropertyName("expires_at")]
    public required DateTimeOffset ExpiresAt { get; init; }

    [JsonPropertyName("user")]
    public required AuthUserResponse User { get; init; }
}
