namespace Clinic.Application.Security.Sessions;

public interface IProviderSessionRepository
{
    Task AddAsync(ProviderSessionRecord session, CancellationToken cancellationToken);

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
}
