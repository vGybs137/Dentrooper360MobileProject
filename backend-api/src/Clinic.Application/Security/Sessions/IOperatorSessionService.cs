namespace Clinic.Application.Security.Sessions;

public interface IOperatorSessionService
{
    /// <summary>
    /// Issues an operator session bound to the registration, or returns <c>null</c> when the
    /// authenticating device session is no longer active (revoked or expired concurrently).
    /// </summary>
    Task<IssuedOperatorSession?> IssueAsync(
        string providerId,
        Guid customerId,
        Guid devicePairingId,
        Guid deviceId,
        Guid deviceSessionId,
        Guid operatorId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Issues an operator session and records login success in one database transaction.
    /// </summary>
    Task<IssuedOperatorSession?> IssueAndCompleteLoginAsync(
        string providerId,
        Guid customerId,
        Guid devicePairingId,
        Guid deviceId,
        Guid deviceSessionId,
        Guid operatorId,
        string expectedPasswordHash,
        CancellationToken cancellationToken);

    Task<int> RevokeByOperatorAndCustomerAsync(
        Guid operatorId,
        Guid customerId,
        string reason,
        CancellationToken cancellationToken);

    Task<OperatorSessionValidationResult> ValidateAndTouchAsync(
        string? rawCredential,
        DeviceAuthContext deviceContext,
        CancellationToken cancellationToken);

    Task<OperatorSessionRecord?> RevokeByCredentialAsync(
        string? rawCredential,
        string reason,
        CancellationToken cancellationToken);

    Task<bool> RevokeByIdAsync(
        Guid sessionId,
        string reason,
        CancellationToken cancellationToken);

    Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        string reason,
        CancellationToken cancellationToken);

    Task<int> RevokeByProviderAndCustomerAsync(
        string providerId,
        Guid customerId,
        string reason,
        CancellationToken cancellationToken);
}
