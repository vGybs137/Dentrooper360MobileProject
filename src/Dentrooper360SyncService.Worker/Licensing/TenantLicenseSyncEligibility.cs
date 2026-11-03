using Dentrooper360SyncService.Cryptography;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Licensing.Reader;
using Dentrooper360SyncService.Licensing.Validator;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Scheduling;

namespace Dentrooper360SyncService.Licensing;

/// <summary>
/// Validates each tenant's license against that tenant's Core database before sync.
/// </summary>
public sealed class TenantLicenseSyncEligibility(
    ITenantCoreDatabaseFactory databaseFactory,
    ITripleDesCipher cipher,
    ILoggerFactory loggerFactory) : ITenantSyncEligibility
{
    public async Task<TenantEligibilityResult> EvaluateAsync(
        TenantRegistration tenant,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tenant);

        CoreDatabase database;
        try
        {
            database = databaseFactory.GetDatabase(tenant);
        }
        catch (Exception exception)
        {
            return TenantEligibilityResult.Deny(
                $"Tenant database is unavailable. {exception.Message}");
        }

        var validator = new ClientLicenseValidator(
            cipher,
            new LicenseDataReader(database),
            new ServerDate(database),
            loggerFactory.CreateLogger<ClientLicenseValidator>());

        LicenseValidationResult result;
        try
        {
            result = await validator.ValidateAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return TenantEligibilityResult.Deny(
                $"License validation failed unexpectedly. {exception.Message}");
        }

        return result.Status switch
        {
            LicenseValidationStatus.Valid => TenantEligibilityResult.Allow(
                result.CustomerId,
                result.ProductId),
            LicenseValidationStatus.Invalid => TenantEligibilityResult.Deny("License is not valid."),
            LicenseValidationStatus.Unavailable => TenantEligibilityResult.Deny(
                "License validation is temporarily unavailable."),
            _ => TenantEligibilityResult.Deny($"Unexpected license status {result.Status}."),
        };
    }
}
