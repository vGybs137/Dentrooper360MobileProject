namespace Dentrooper360SyncService.Licensing.Validator;

public sealed record LicenseValidationResult(LicenseValidationStatus Status, string? CustomerKey);
