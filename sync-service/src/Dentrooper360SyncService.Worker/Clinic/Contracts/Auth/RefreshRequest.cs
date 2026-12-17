using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;

public sealed class RefreshRequest
{
    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }
}
