using Clinic.Contracts.Sync.Core.Push;
using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Core.Push.Persons;

public sealed class CorePushPersonPayload : ICorePushSyncTablePayload
{
    [JsonPropertyName("operation_id")]
    public string? OperationId { get; init; }

    [JsonPropertyName("mobile_id")]
    public string? MobileId { get; init; }

    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    [JsonPropertyName("deleted_at")]
    public DateTimeOffset? DeletedAt { get; init; }

    [JsonPropertyName("gender_id")]
    public string? GenderId { get; init; }

    [JsonPropertyName("blood_type_id")]
    public string? BloodTypeId { get; init; }

    [JsonPropertyName("title_id")]
    public string? TitleId { get; init; }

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
    public bool? IsActive { get; init; }

    [JsonPropertyName("profile_photo")]
    public string? ProfilePhoto { get; init; }

    /// <summary>
    /// True when the sender is deciding the photo, including an explicit clear.
    /// Absent on demographic first sync, which must not erase a stored photo.
    /// </summary>
    [JsonPropertyName("profile_photo_specified")]
    public bool ProfilePhotoSpecified { get; init; }

    [JsonPropertyName("operator_id")]
    public string? OperatorId { get; init; }

    [JsonPropertyName("operator_core_id")]
    public string? OperatorCoreId { get; init; }

    [JsonPropertyName("operator_session_id")]
    public string? OperatorSessionId { get; init; }

    [JsonPropertyName("branch_id")]
    public string? BranchId { get; init; }
}
