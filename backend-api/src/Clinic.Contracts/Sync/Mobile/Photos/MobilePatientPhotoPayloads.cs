using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Mobile.Photos;

public sealed class MobilePatientPhotoRequestPayload
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("limit")]
    public int? Limit { get; init; }

    [JsonPropertyName("after_patient_id")]
    public string? AfterPatientId { get; init; }

    [JsonPropertyName("updated_after")]
    public long? UpdatedAfter { get; init; }
}

public sealed class MobilePatientPhotoResponsePayload
{
    public List<MobilePatientPhotoRecord> Photos { get; init; } = [];

    public bool HasMore { get; set; }

    public Guid? NextPatientId { get; set; }

    public long? UpdatedAfter { get; set; }
}

public sealed class MobilePatientPhotoRecord
{
    public Guid Id { get; init; }

    public string? ProfilePhoto { get; init; }
}
