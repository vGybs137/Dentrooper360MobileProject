using Dentrooper360SyncService.Licensing.Validator;

namespace Dentrooper360SyncService.Licensing.Activation;

public sealed class UserLicenseActivation(IClientLicenseValidator licenseValidator, ILogger<UserLicenseActivation> logger)
{
    private readonly Dictionary<string, LicenseValidationResult> _activeUsers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _activeUsersLock = new();

    public async Task<LicenseValidationResult> ValidateOnceWhenUserBecomesActiveAsync(string customerId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);

        lock (_activeUsersLock)
        {
            if (_activeUsers.TryGetValue(customerId, out var alreadyValidated))
            {
                logger.LogDebug("Customer {customerId} is already active. License validation was not repeated.", customerId);
                return alreadyValidated;
            }
        }

        var result = await licenseValidator.ValidateAsync(cancellationToken);
        lock (_activeUsersLock)
        {
            _activeUsers[customerId] = result;
        }

        if (result.Status == LicenseValidationStatus.Valid)
        {
            logger.LogInformation("License validated for active customer {customerId}.", customerId);
        }
        else if (result.Status == LicenseValidationStatus.Unavailable)
        {
            logger.LogWarning("License validation is unavailable for customer {customerId}. Synchronization for this user has not started.", customerId);
        }
        else
        {
            logger.LogWarning(
                "License is not valid for customer {customerId}. Synchronization for this user has stopped. The service remains running.",
                customerId);
        }

        return result;
    }

    public void UserBecameInactive(string customerId)
    {
        lock (_activeUsersLock)
        {
            if (_activeUsers.Remove(customerId))
            {
                logger.LogDebug("Customer {customerId} is inactive. The next activation will validate the license again.", customerId);
            }
        }
    }
}
