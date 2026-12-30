namespace Clinic.Application.Security.Sessions;

public interface IProviderSessionRepository
{
    /// <summary>
    /// Inserts the session under the registration lock only while <paramref name="deviceSessionId"/>
    /// is an active device session of the same registration and device, so issuance cannot
    /// outlive a concurrent registration-wide revocation.
    /// </summary>
    Task<bool> AddForActiveDeviceSessionAsync(
        ProviderSessionRecord session,
        Guid deviceSessionId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken);

    Task<ProviderSessionRecord?> GetByCredentialHashAsync(
        string credentialHash,
        CancellationToken cancellationToken);

    Task<ProviderSessionRecord?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken);

    Task<ProviderSessionRecord?> TouchActivityAsync(
        Guid sessionId,
        DateTimeOffset nowUtc,
        DateTimeOffset newExpiresAt,
        CancellationToken cancellationToken);

    Task<ProviderSessionRecord?> RevokeByCredentialHashAsync(
        string credentialHash,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);

    Task<bool> RevokeByIdAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);

    Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);

    Task<int> RevokeByProviderAndCustomerAsync(
        string providerId,
        Guid customerId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);

    Task<int> RevokeByOperatorAndCustomerAsync(
        Guid operatorId,
        Guid customerId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);
}
