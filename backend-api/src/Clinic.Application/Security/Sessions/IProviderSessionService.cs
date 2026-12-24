namespace Clinic.Application.Security.Sessions;

public interface IProviderSessionService
{
    Task<IssuedProviderSession> IssueAsync(
        string providerId,
        Guid customerId,
        Guid devicePairingId,
        Guid deviceId,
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
