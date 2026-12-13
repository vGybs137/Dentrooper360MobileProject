namespace Clinic.Application.Security.Tokens;

public interface ISessionRefreshTokenService
{
    Task RegisterAsync(
        SessionRefreshIdentity identity,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken);

    /// <summary>
    /// Reads the server record for a signed refresh token.
    /// A revoked record is treated as reuse: the whole session family is revoked.
    /// </summary>
    Task<SessionRefreshInspection> InspectAsync(
        SessionRefreshIdentity presented,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task RevokeReplacedAsync(
        Guid tokenId,
        Guid replacedByTokenId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);

    /// <summary>Revokes every still-active refresh token in the session, including one the caller does not hold.</summary>
    Task RevokeFamilyAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);

    /// <summary>Logout. Revokes the session family that owns this token, even when the token itself was already rotated.</summary>
    Task RevokePresentedAsync(
        SessionRefreshIdentity presented,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);
}
