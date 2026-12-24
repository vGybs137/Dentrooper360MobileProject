using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;

public sealed class LogoutRequest
{
    [JsonPropertyName("refresh_token")]
    public required string RefreshToken { get; init; }
}
