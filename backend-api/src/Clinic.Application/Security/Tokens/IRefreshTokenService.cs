namespace Clinic.Application.Security.Tokens;

public interface IRefreshTokenService
{
    Task<IssuedRefreshToken> IssueAsync(
        string providerId,
        Guid customerId,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken,
        Guid? familyId = null,
        string? deviceId = null);

    /// <summary>
    /// Rotates a valid refresh token. Returns null when invalid.
    /// When a previously rotated token is presented again, revokes the whole family and returns null.
    /// </summary>
    Task<IssuedRefreshToken?> ValidateAndRotateAsync(
        string rawToken,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task RevokeAsync(string rawToken, DateTimeOffset revokedAt, CancellationToken cancellationToken);

    /// <summary>
    /// Revokes every refresh token in the family that owns <paramref name="rawToken"/> (including revoked rows).
    /// </summary>
    Task RevokeFamilyByRawTokenAsync(
        string rawToken,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken);
}
