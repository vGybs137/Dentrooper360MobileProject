using Dentrooper360SyncService.Licensing.Validator;

namespace Dentrooper360SyncService.Licensing;

public sealed class UserLicenseActivation(IClientLicenseValidator licenseValidator, ILogger<UserLicenseActivation> logger)
{
    private readonly Dictionary<string, LicenseValidationResult> _activeUsers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _activeUsersLock = new();

    public async Task<LicenseValidationResult> ValidateOnceWhenUserBecomesActiveAsync(string customerKey, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerKey);

        lock (_activeUsersLock)
        {
            if (_activeUsers.TryGetValue(customerKey, out var alreadyValidated))
            {
                logger.LogDebug("Customer {CustomerKey} is already active. License validation was not repeated.", customerKey);
                return alreadyValidated;
            }
        }

        var result = await licenseValidator.ValidateAsync(cancellationToken);
        lock (_activeUsersLock)
        {
            _activeUsers[customerKey] = result;
        }

        if (result.Status == LicenseValidationStatus.Valid)
        {
            logger.LogInformation("License validated for active customer {CustomerKey}.", customerKey);
        }
        else if (result.Status == LicenseValidationStatus.Unavailable)
        {
            logger.LogWarning("License validation is unavailable for customer {CustomerKey}. Synchronization for this user has not started.", customerKey);
        }
        else
        {
            logger.LogWarning(
                "License is not valid for customer {CustomerKey}. Synchronization for this user has stopped. The service remains running.",
                customerKey);
        }

        return result;
    }

    public void UserBecameInactive(string customerKey)
    {
        lock (_activeUsersLock)
        {
            if (_activeUsers.Remove(customerKey))
            {
                logger.LogDebug("Customer {CustomerKey} is inactive. The next activation will validate the license again.", customerKey);
            }
        }
    }
}
