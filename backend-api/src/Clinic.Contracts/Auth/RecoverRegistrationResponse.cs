using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class RecoverRegistrationResponse : AuthSessionResponse
{
    [JsonPropertyName("registration_recovery_token")]
    public required string RegistrationRecoveryToken { get; init; }

    [JsonPropertyName("registration_recovery_expires_at")]
    public required DateTimeOffset RegistrationRecoveryExpiresAt { get; init; }
}
