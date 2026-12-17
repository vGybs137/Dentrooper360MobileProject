namespace Dentrooper360SyncService.Worker.Licensing.Validator;

public interface IClientLicenseValidator
{
    Task<LicenseValidationResult> ValidateAsync(CancellationToken cancellationToken);
}
