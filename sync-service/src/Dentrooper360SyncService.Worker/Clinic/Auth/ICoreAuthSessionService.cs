namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public interface ICoreAuthSessionService
{
    bool HasSession { get; }

    Task<CoreAuthSessionResult> EstablishAsync(
        Guid customerId,
        string productId,
        CancellationToken cancellationToken);

    Task<CoreAuthTokenResult> GetAccessTokenAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Handles a <c>401</c> for a request sent with <paramref name="rejectedAccessToken"/>.
    /// Returns the access token to retry with once, or a failure when no retry is allowed.
    /// </summary>
    Task<CoreAuthTokenResult> RenewAfterRejectionAsync(
        string rejectedAccessToken,
        IReadOnlyList<string> errorCodes,
        CancellationToken cancellationToken);

    /// <summary>Deletes stored credentials and permanently disables this instance.</summary>
    void Invalidate();

    /// <summary>
    /// Quiesces in-flight renewals, deletes stored credentials, and returns the
    /// refresh token that should be revoked on the server, if one was still active.
    /// </summary>
    string? InvalidateAndTakeRefreshToken();
}
