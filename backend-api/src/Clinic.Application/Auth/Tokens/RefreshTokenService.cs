using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Options;
using Clinic.Application.Auth.Security;
using Clinic.Application.Security.Audit;
using Microsoft.Extensions.Options;

namespace Clinic.Application.Auth.Tokens;

public sealed class RefreshTokenService(
    IRefreshTokenRepository refreshTokens,
    IOptions<JwtOptions> options,
    IAuthAuditService audit) : IRefreshTokenService
{
    private readonly IRefreshTokenRepository _refreshTokens = refreshTokens;
    private readonly JwtOptions _options = options.Value;
    private readonly IAuthAuditService _audit = audit;

    public async Task<IssuedRefreshToken> IssueAsync(
        string providerId,
        Guid customerId,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken,
        Guid? familyId = null,
        string? deviceId = null)
    {
        string rawToken = RefreshTokenGenerator.GenerateOpaqueToken();
        Guid tokenId = Guid.NewGuid();
        Guid resolvedFamilyId = familyId ?? Guid.NewGuid();
        DateTimeOffset expiresAt = issuedAt.AddDays(_options.RefreshTokenLifetimeDays);

        await _refreshTokens.CreateAsync(
            new RefreshTokenRecord
            {
                Id = tokenId,
                CustomerId = customerId,
                ProviderId = providerId,
                TokenHash = RefreshTokenGenerator.HashToken(rawToken),
                FamilyId = resolvedFamilyId,
                DeviceId = deviceId,
                ExpiresAt = expiresAt,
                CreatedAt = issuedAt
            },
            cancellationToken);

        return new IssuedRefreshToken
        {
            TokenId = tokenId,
            FamilyId = resolvedFamilyId,
            ProviderId = providerId,
            CustomerId = customerId,
            DeviceId = deviceId,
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

        string tokenHash = RefreshTokenGenerator.HashToken(rawToken);
        RefreshTokenRecord? existing = await _refreshTokens.FindValidByHashAsync(
            tokenHash,
            now,
            cancellationToken);

        if (existing is null)
        {
            RefreshTokenRecord? any = await _refreshTokens.FindByHashAsync(tokenHash, cancellationToken);
            if (any is not null)
            {
                // Reuse of a rotated/revoked token → compromise signal: kill the family.
                await _refreshTokens.RevokeFamilyAsync(any.FamilyId, now, cancellationToken);
                await _audit.RecordAsync(
                    new AuthAuditEvent
                    {
                        EventType = AuthAuditEventType.RefreshReuseDetected,
                        OccurredAt = now,
                        ProviderId = any.ProviderId,
                        CustomerId = any.CustomerId,
                        DeviceId = any.DeviceId,
                        SessionId = any.FamilyId.ToString(),
                        Succeeded = false,
                        FailureReason = "refresh_token_reuse"
                    },
                    cancellationToken);
            }

            return null;
        }

        IssuedRefreshToken issued = await IssueAsync(
            existing.ProviderId,
            existing.CustomerId,
            now,
            cancellationToken,
            existing.FamilyId,
            existing.DeviceId);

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

    public async Task RevokeFamilyByRawTokenAsync(
        string rawToken,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            return;

        RefreshTokenRecord? existing = await _refreshTokens.FindByHashAsync(
            RefreshTokenGenerator.HashToken(rawToken),
            cancellationToken);

        if (existing is null)
            return;

        await _refreshTokens.RevokeFamilyAsync(existing.FamilyId, revokedAt, cancellationToken);
    }
}
