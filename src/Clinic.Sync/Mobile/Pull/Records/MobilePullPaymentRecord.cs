using System.Text.Json.Serialization;

namespace Clinic.Sync.Mobile.Pull.Records;

public sealed class MobilePullPaymentRecord
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("provider_id")]
    public required string ProviderId { get; init; }

    [JsonPropertyName("patient_id")]
    public required Guid PatientId { get; init; }

    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [JsonPropertyName("method")]
    public required string Method { get; init; }

    [JsonPropertyName("currency")]
    public required string Currency { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }

    [JsonPropertyName("amount")]
    public int Amount { get; init; }

    [JsonPropertyName("date")]
    public DateTimeOffset Date { get; init; }

    [JsonPropertyName("posted_date")]
    public DateTimeOffset? PostedDate { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("is_posted")]
    public bool IsPosted { get; init; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; init; }
}
