using Clinic.Application.Auth.Tokens;

namespace Clinic.Application.Security.Tokens;

/// <summary>
/// Issues and rotates opaque refresh tokens. Phase 1 adds family reuse detection.
/// </summary>
public interface IRefreshTokenIssuer
{
    Task<IssuedRefreshToken> IssueAsync(
        string providerId,
        Guid customerId,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken);

    Task<IssuedRefreshToken?> ValidateAndRotateAsync(
        string rawToken,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task RevokeAsync(string rawToken, DateTimeOffset revokedAt, CancellationToken cancellationToken);
}
