namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Persons;

public sealed record CorePullPersonRow(
    byte Operation,
    string OperationId,
    string MobileId,
    string? CoreId,
    string? GenderId,
    string? BloodTypeId,
    string? TitleId,
    string? FirstName,
    string? FatherName,
    string? LastName,
    DateTime? BirthDate,
    string? Address,
    string? CountryCode,
    string? PhoneNumber,
    string? EmailAddress,
    bool? IsActive,
    string? ProfilePhoto);
