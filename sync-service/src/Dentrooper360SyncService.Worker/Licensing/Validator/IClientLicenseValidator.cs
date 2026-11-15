namespace Dentrooper360SyncService.Licensing.Validator;

public interface IClientLicenseValidator
{
    Task<LicenseValidationResult> ValidateAsync(CancellationToken cancellationToken);
}
