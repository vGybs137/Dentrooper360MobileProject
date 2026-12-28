using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class RecoverRegistrationRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("device_id")]
    public string? DeviceId { get; init; }

    [JsonPropertyName("recovery_token")]
    public string? RecoveryToken { get; init; }
}
