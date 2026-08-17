using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Options;
using Clinic.Application.Auth.Security;
using Microsoft.Extensions.Options;

namespace Clinic.Application.Auth.Tokens;

public sealed class RefreshTokenService(
    IRefreshTokenRepository refreshTokens,
    IOptions<JwtOptions> options) : IRefreshTokenService
{
    private readonly IRefreshTokenRepository _refreshTokens = refreshTokens;
    private readonly JwtOptions _options = options.Value;

    public async Task<IssuedRefreshToken> IssueAsync(
        string providerId,
        Guid customerId,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken)
    {
        string rawToken = RefreshTokenGenerator.GenerateOpaqueToken();
        Guid tokenId = Guid.NewGuid();
        DateTimeOffset expiresAt = issuedAt.AddDays(_options.RefreshTokenLifetimeDays);

        await _refreshTokens.CreateAsync(
            new RefreshTokenRecord
            {
                Id = tokenId,
                CustomerId = customerId,
                ProviderId = providerId,
                TokenHash = RefreshTokenGenerator.HashToken(rawToken),
                ExpiresAt = expiresAt,
                CreatedAt = issuedAt
            },
            cancellationToken);

        return new IssuedRefreshToken
        {
            TokenId = tokenId,
            ProviderId = providerId,
            CustomerId = customerId,
            RawToken = rawToken,
            ExpiresAt = expiresAt
        };
    }

    public async Task<IssuedRefreshToken?> ValidateAndRotateAsync(
        string rawToken,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            return null;

        RefreshTokenRecord? existing = await _refreshTokens.FindValidByHashAsync(
            RefreshTokenGenerator.HashToken(rawToken),
            now,
            cancellationToken);

        if (existing is null)
            return null;

        IssuedRefreshToken issued = await IssueAsync(
            existing.ProviderId,
            existing.CustomerId,
            now,
            cancellationToken);

        await _refreshTokens.RevokeAsync(existing.Id, now, issued.TokenId, cancellationToken);

        return issued;
    }

    public async Task RevokeAsync(
        string rawToken,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            return;

        RefreshTokenRecord? existing = await _refreshTokens.FindValidByHashAsync(
            RefreshTokenGenerator.HashToken(rawToken),
            revokedAt,
            cancellationToken);

        if (existing is null)
            return;

        await _refreshTokens.RevokeAsync(existing.Id, revokedAt, replacedByTokenId: null, cancellationToken);
    }
}
