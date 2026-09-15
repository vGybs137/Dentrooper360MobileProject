using Clinic.Application.Auth.Tokens;
using Clinic.Application.Security.Tokens;

namespace Clinic.Application.Security.Bridging;

public sealed class LegacyRefreshTokenIssuerAdapter(IRefreshTokenService legacy) : IRefreshTokenIssuer
{
    private readonly IRefreshTokenService _legacy = legacy;

    public Task<IssuedRefreshToken> IssueAsync(
        string providerId,
        Guid customerId,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken,
        Guid? familyId = null,
        string? deviceId = null) =>
        _legacy.IssueAsync(providerId, customerId, issuedAt, cancellationToken, familyId, deviceId);

    public Task<IssuedRefreshToken?> ValidateAndRotateAsync(
        string rawToken,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        _legacy.ValidateAndRotateAsync(rawToken, now, cancellationToken);

    public Task RevokeAsync(string rawToken, DateTimeOffset revokedAt, CancellationToken cancellationToken) =>
        _legacy.RevokeAsync(rawToken, revokedAt, cancellationToken);
}
