namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public interface ICoreAuthSessionService
{
    bool HasSession { get; }

    Task<CoreAuthSessionResult> EstablishAsync(
        Guid customerId,
        string productId,
        CancellationToken cancellationToken);

    Task<CoreAuthTokenResult> GetAccessTokenAsync(CancellationToken cancellationToken);

    Task<CoreAuthSessionResult> ForceReauthenticateAsync(CancellationToken cancellationToken);

    void Invalidate();
}
