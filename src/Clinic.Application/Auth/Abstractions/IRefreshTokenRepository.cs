namespace Clinic.Application.Auth.Abstractions;

public interface IRefreshTokenRepository
{
    Task CreateAsync(RefreshTokenRecord token, CancellationToken cancellationToken);

    Task<RefreshTokenRecord?> FindValidByHashAsync(
        string tokenHash,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    /// <summary>Any row with this hash, including revoked/expired (for reuse detection).</summary>
    Task<RefreshTokenRecord?> FindByHashAsync(
        string tokenHash,
        CancellationToken cancellationToken);

    Task RevokeAsync(
        Guid tokenId,
        DateTimeOffset revokedAt,
        Guid? replacedByTokenId,
        CancellationToken cancellationToken);

    Task RevokeFamilyAsync(
        Guid familyId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);

    Task RevokeAllForProviderAsync(
        string providerId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);
}
