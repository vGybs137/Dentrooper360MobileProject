using Dentrooper360SyncService.Cryptography;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Licensing.Evaluation;
using Dentrooper360SyncService.Licensing.Failure;
using Dentrooper360SyncService.Licensing.Reader;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Licensing.Validator;

public sealed class ClientLicenseValidator(
    ITripleDesCipher cipher,
    ILicenseDataReader reader,
    IServerDate serverDate,
    ILogger<ClientLicenseValidator> logger) : IClientLicenseValidator
{
    public async Task<LicenseValidationResult> ValidateAsync(CancellationToken cancellationToken)
    {
        logger.LogDebug("License validation started.");

        IReadOnlyList<EncryptedLicenseDataRecord> data;
        try
        {
            data = await reader.ReadAsync(cancellationToken);
        }
        catch (Exception exception) when (LicenseValidationFailure.IsReadUnavailable(exception))
        {
            logger.LogWarning(exception, "License data could not be read.");
            return new LicenseValidationResult(LicenseValidationStatus.Unavailable, null, null);
        }

        try
        {
            var facts = await LicenseEvaluation.InspectAsync(
                LicenseRecordDecryptor.Decrypt(cipher, data),
                serverDate,
                cancellationToken);
            var result = facts.ToResult();
            if (result.Status == LicenseValidationStatus.Valid)
            {
                logger.LogDebug("License is valid. Returning {CustomerKey}.", facts.CustomerId);
            }
            else
            {
                logger.LogDebug(
                    "License is not valid. LicenseValid={LicenseValid}, MaintenanceDue={MaintenanceDue}, CustomerId={CustomerId}, ProductId={ProductId}.",
                    facts.LicenseValid,
                    facts.MaintenanceDue,
                    facts.CustomerId,
                    facts.ProductId);
            }

            return result;
        }
        catch (Exception exception) when (exception is SqlException or TimeoutException)
        {
            logger.LogWarning(exception, "License data could not be read.");
            return new LicenseValidationResult(LicenseValidationStatus.Unavailable, null, null);
        }
        catch (Exception exception) when (LicenseValidationFailure.IsContentFailure(exception))
        {
            logger.LogWarning(exception, "License data could not be decrypted.");
            return new LicenseValidationResult(LicenseValidationStatus.Invalid, null, null);
        }
    }
}
