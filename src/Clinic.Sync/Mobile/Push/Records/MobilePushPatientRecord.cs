using System.Text.Json.Serialization;

namespace Clinic.Sync.Mobile.Push.Records;

public sealed class MobilePushPatientRecord
{
    [JsonPropertyName("id")]
    public required Guid Id { get; init; }

    [JsonPropertyName("currency")]
    public string? Currency { get; init; }

    [JsonPropertyName("is_vip")]
    public bool IsVip { get; init; }

    [JsonPropertyName("vip_status_date")]
    public DateTimeOffset? VipStatusDate { get; init; }

    [JsonPropertyName("file_date")]
    public DateTimeOffset? FileDate { get; init; }

    [JsonPropertyName("balance")]
    public int Balance { get; init; }

    [JsonPropertyName("gender")]
    public string? Gender { get; init; }

    [JsonPropertyName("blood_type")]
    public string? BloodType { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("first_name")]
    public string? FirstName { get; init; }

    [JsonPropertyName("father_name")]
    public string? FatherName { get; init; }

    [JsonPropertyName("last_name")]
    public string? LastName { get; init; }

    [JsonPropertyName("birth_date")]
    public DateOnly? BirthDate { get; init; }

    [JsonPropertyName("address")]
    public string? Address { get; init; }

    [JsonPropertyName("country_code")]
    public string? CountryCode { get; init; }

    [JsonPropertyName("phone_number")]
    public string? PhoneNumber { get; init; }

    [JsonPropertyName("email_address")]
    public string? EmailAddress { get; init; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; init; }

    [JsonPropertyName("profile_photo")]
    public string? ProfilePhoto { get; init; }
}
