namespace Clinic.Application.Auth.Abstractions;

public interface IRefreshTokenRepository
{
    Task CreateAsync(RefreshTokenRecord token, CancellationToken cancellationToken);

    Task<RefreshTokenRecord?> FindValidByHashAsync(
        string tokenHash,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task RevokeAsync(
        Guid tokenId,
        DateTimeOffset revokedAt,
        Guid? replacedByTokenId,
        CancellationToken cancellationToken);

    Task RevokeAllForProviderAsync(
        string providerId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);
}
