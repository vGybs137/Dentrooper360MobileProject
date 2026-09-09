using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class ClinicsResponse
{
    [JsonPropertyName("active_customer_id")]
    public required string ActiveCustomerId { get; init; }

    [JsonPropertyName("clinics")]
    public required IReadOnlyList<ClinicMembershipResponse> Clinics { get; init; }
}
