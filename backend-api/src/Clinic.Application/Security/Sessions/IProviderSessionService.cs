namespace Clinic.Application.Security.Sessions;

public interface IProviderSessionService
{
    /// <summary>
    /// Issues a provider session bound to the registration, or returns <c>null</c> when the
    /// authenticating device session is no longer active (revoked or expired concurrently).
    /// </summary>
    Task<IssuedProviderSession?> IssueAsync(
        string providerId,
        Guid customerId,
        Guid devicePairingId,
        Guid deviceId,
        Guid deviceSessionId,
        Guid operatorId,
        CancellationToken cancellationToken);

    Task<int> RevokeByOperatorAndCustomerAsync(
        Guid operatorId,
        Guid customerId,
        string reason,
        CancellationToken cancellationToken);

    Task<ProviderSessionValidationResult> ValidateAndTouchAsync(
        string? rawCredential,
        DeviceAuthContext deviceContext,
        CancellationToken cancellationToken);

    Task<ProviderSessionRecord?> RevokeByCredentialAsync(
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
