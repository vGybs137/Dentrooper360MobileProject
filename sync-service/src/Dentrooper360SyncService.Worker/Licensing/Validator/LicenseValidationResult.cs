namespace Dentrooper360SyncService.Worker.Licensing.Validator;

public sealed record LicenseValidationResult(LicenseValidationStatus Status, string? CustomerId, string? ProductId);
