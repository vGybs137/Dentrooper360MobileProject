using Clinic.Application.Auth.Tokens;
using Clinic.Application.Security.Tokens;

namespace Clinic.Application.Security.Tokens;

/// <summary>
/// Issues and rotates opaque refresh tokens with family reuse detection.
/// </summary>
public interface IRefreshTokenIssuer
{
    Task<IssuedRefreshToken> IssueAsync(
        string providerId,
        Guid customerId,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken,
        Guid? familyId = null,
        string? deviceId = null);

    Task<IssuedRefreshToken?> ValidateAndRotateAsync(
        string rawToken,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task RevokeAsync(string rawToken, DateTimeOffset revokedAt, CancellationToken cancellationToken);
}
