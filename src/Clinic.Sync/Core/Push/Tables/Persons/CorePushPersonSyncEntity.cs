using Clinic.Domain.Enums;

namespace Clinic.Sync.Core.Push.Tables.Persons;

public sealed class CorePushPersonSyncEntity
{
    public required Guid Id { get; set; }

    public required string CoreId { get; set; }

    public string? GenderId { get; set; }

    public string? BloodTypeId { get; set; }

    public string? TitleId { get; set; }

    public string? FirstName { get; set; }

    public string? FatherName { get; set; }

    public string? LastName { get; set; }

    public DateOnly? BirthDate { get; set; }

    public string? Address { get; set; }

    public string? CountryCode { get; set; }

    public string? PhoneNumber { get; set; }

    public string? EmailAddress { get; set; }

    public bool IsActive { get; set; }

    public byte[]? ProfilePhoto { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
