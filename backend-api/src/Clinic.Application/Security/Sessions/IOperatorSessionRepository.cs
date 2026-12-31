namespace Clinic.Application.Security.Sessions;

public interface IOperatorSessionRepository
{
    /// <summary>
    /// Inserts the session under the registration, operator and provider locks only while
    /// <paramref name="deviceSessionId"/> is an active device session of the same registration
    /// and device, so issuance cannot outlive a concurrent registration-wide, operator-wide
    /// or provider-wide revocation.
    /// </summary>
    Task<bool> AddForActiveDeviceSessionAsync(
        OperatorSessionRecord session,
        Guid deviceSessionId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Issues a clinical session and records operator login success in one transaction.
    /// Returns <c>false</c> when device, operator eligibility, credential or lockout checks fail.
    /// </summary>
    Task<bool> AddForActiveDeviceSessionAndRecordLoginSuccessAsync(
        OperatorSessionRecord session,
        Guid deviceSessionId,
        string expectedPasswordHash,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken);

    Task<OperatorSessionRecord?> GetByCredentialHashAsync(
        string credentialHash,
        CancellationToken cancellationToken);

    Task<OperatorSessionRecord?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken);

    Task<OperatorSessionRecord?> TouchActivityAsync(
        Guid sessionId,
        DateTimeOffset nowUtc,
        DateTimeOffset newExpiresAt,
        CancellationToken cancellationToken);

    Task<OperatorSessionRecord?> RevokeByCredentialHashAsync(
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
