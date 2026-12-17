namespace Clinic.Application.Security.Tokens;

public interface ISessionRefreshTokenRepository
{
    Task CreateAsync(SessionRefreshTokenRecord token, CancellationToken cancellationToken);

    Task<SessionRefreshTokenRecord?> FindByIdAsync(Guid tokenId, CancellationToken cancellationToken);

    Task RevokeAsync(
        Guid tokenId,
        DateTimeOffset revokedAt,
        Guid? replacedByTokenId,
        CancellationToken cancellationToken);

    Task RevokeFamilyAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);
}
