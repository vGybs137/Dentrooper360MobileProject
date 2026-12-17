using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;

public sealed class RefreshResponse
{
    [JsonPropertyName("access_token")]
    public required string AccessToken { get; init; }

    [JsonPropertyName("refresh_token")]
    public required string RefreshToken { get; init; }

    [JsonPropertyName("expires_at")]
    public required DateTimeOffset ExpiresAt { get; init; }
}
