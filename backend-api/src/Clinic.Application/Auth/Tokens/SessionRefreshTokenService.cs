using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Security.Audit;
using Clinic.Contracts.Auth;

namespace Clinic.Application.Auth.Tokens;

public sealed class SessionRefreshTokenService(
    ISessionRefreshTokenRepository tokens,
    IAuthAuditService audit) : ISessionRefreshTokenService
{
    private readonly ISessionRefreshTokenRepository _tokens = tokens;
    private readonly IAuthAuditService _audit = audit;

    public Task RegisterAsync(
        SessionRefreshIdentity identity,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identity);

        if (identity.TokenKind is not AuthTokenKinds.CoreRefresh and not AuthTokenKinds.DeviceRefresh)
            throw new ArgumentException("Only session refresh tokens can be recorded.", nameof(identity));

        if (identity.TokenId == Guid.Empty || identity.SessionId == Guid.Empty || identity.CustomerId == Guid.Empty)
            throw new ArgumentException("Session refresh identity is incomplete.", nameof(identity));

        if (string.IsNullOrWhiteSpace(identity.ProductId) || string.IsNullOrWhiteSpace(identity.TokenHash))
            throw new ArgumentException("Session refresh identity is incomplete.", nameof(identity));

        if (identity.TokenKind == AuthTokenKinds.DeviceRefresh &&
            (identity.DeviceId is null || identity.DeviceId == Guid.Empty))
        {
            throw new ArgumentException("Device refresh tokens require a device id.", nameof(identity));
        }

        if (identity.TokenKind == AuthTokenKinds.CoreRefresh && identity.DeviceId is not null)
            throw new ArgumentException("Core refresh tokens cannot carry a device id.", nameof(identity));

        return _tokens.CreateAsync(
            new SessionRefreshTokenRecord
            {
                Id = identity.TokenId,
                TokenKind = identity.TokenKind,
                CustomerId = identity.CustomerId,
                ProductId = identity.ProductId.Trim(),
                DeviceId = identity.DeviceId,
                SessionId = identity.SessionId,
                TokenHash = identity.TokenHash,
                ExpiresAt = identity.ExpiresAt,
                CreatedAt = createdAt
            },
            cancellationToken);
    }

    public async Task<SessionRefreshInspection> InspectAsync(
        SessionRefreshIdentity presented,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        SessionRefreshTokenRecord? existing = await _tokens.FindByIdAsync(presented.TokenId, cancellationToken);
        if (existing is null || !Matches(existing, presented))
        {
            return new SessionRefreshInspection { Status = SessionRefreshStatus.Unknown };
        }

        if (existing.RevokedAt is not null)
        {
            await RevokeReuseAsync(existing, now, cancellationToken);
            return new SessionRefreshInspection { Status = SessionRefreshStatus.Reuse };
        }

        if (existing.ExpiresAt <= now)
            return new SessionRefreshInspection { Status = SessionRefreshStatus.Unknown };

        return new SessionRefreshInspection
        {
            Status = SessionRefreshStatus.Active,
            Active = ToIdentity(existing)
        };
    }

    public Task RevokeReplacedAsync(
        Guid tokenId,
        Guid replacedByTokenId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken) =>
        _tokens.RevokeAsync(tokenId, revokedAt, replacedByTokenId, cancellationToken);

    public Task RevokeFamilyAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken) =>
        _tokens.RevokeFamilyAsync(sessionId, revokedAt, cancellationToken);

    public async Task RevokePresentedAsync(
        SessionRefreshIdentity presented,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        SessionRefreshTokenRecord? existing = await _tokens.FindByIdAsync(presented.TokenId, cancellationToken);
        if (existing is null || !Matches(existing, presented))
            return;

        await _tokens.RevokeFamilyAsync(existing.SessionId, revokedAt, cancellationToken);
    }

    private async Task RevokeReuseAsync(
        SessionRefreshTokenRecord existing,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await _tokens.RevokeFamilyAsync(existing.SessionId, now, cancellationToken);
        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.RefreshReuseDetected,
                OccurredAt = now,
                CustomerId = existing.CustomerId,
                DeviceId = existing.DeviceId?.ToString("D"),
                SessionId = existing.SessionId.ToString(),
                Succeeded = false,
                FailureReason = "refresh_token_reuse",
                Metadata = new Dictionary<string, string>
                {
                    ["token_kind"] = existing.TokenKind
                }
            },
            cancellationToken);
    }

    private static bool Matches(SessionRefreshTokenRecord row, SessionRefreshIdentity presented) =>
        row.Id == presented.TokenId &&
        row.SessionId == presented.SessionId &&
        row.CustomerId == presented.CustomerId &&
        row.DeviceId == presented.DeviceId &&
        string.Equals(row.TokenHash, presented.TokenHash, StringComparison.Ordinal) &&
        string.Equals(row.TokenKind, presented.TokenKind, StringComparison.Ordinal) &&
        string.Equals(row.ProductId, presented.ProductId, StringComparison.Ordinal);

    private static SessionRefreshIdentity ToIdentity(SessionRefreshTokenRecord record) =>
        new()
        {
            TokenId = record.Id,
            SessionId = record.SessionId,
            TokenKind = record.TokenKind,
            CustomerId = record.CustomerId,
            ProductId = record.ProductId,
            DeviceId = record.DeviceId,
            TokenHash = record.TokenHash,
            ExpiresAt = record.ExpiresAt
        };
}
