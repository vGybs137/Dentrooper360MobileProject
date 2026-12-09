using Clinic.Application.Auth.Abstractions;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class SessionRefreshTokenRepository(ClinicDbContext db) : ISessionRefreshTokenRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task CreateAsync(SessionRefreshTokenRecord token, CancellationToken cancellationToken)
    {
        _db.SessionRefreshTokens.Add(new SessionRefreshToken
        {
            Id = token.Id,
            TokenKind = token.TokenKind,
            CustomerId = token.CustomerId,
            ProductId = token.ProductId,
            DeviceId = token.DeviceId,
            SessionId = token.SessionId,
            TokenHash = token.TokenHash,
            ExpiresAt = token.ExpiresAt,
            CreatedAt = token.CreatedAt,
            RevokedAt = token.RevokedAt,
            ReplacedByTokenId = token.ReplacedByTokenId
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<SessionRefreshTokenRecord?> FindByIdAsync(
        Guid tokenId,
        CancellationToken cancellationToken)
    {
        SessionRefreshToken? token = await _db.SessionRefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == tokenId, cancellationToken);

        return token is null ? null : Map(token);
    }

    public async Task RevokeAsync(
        Guid tokenId,
        DateTimeOffset revokedAt,
        Guid? replacedByTokenId,
        CancellationToken cancellationToken)
    {
        SessionRefreshToken? token = await _db.SessionRefreshTokens
            .FirstOrDefaultAsync(item => item.Id == tokenId, cancellationToken);

        if (token is null || token.RevokedAt is not null)
            return;

        token.RevokedAt = revokedAt;
        token.ReplacedByTokenId = replacedByTokenId;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeFamilyAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        List<SessionRefreshToken> tokens = await _db.SessionRefreshTokens
            .Where(item => item.SessionId == sessionId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (SessionRefreshToken token in tokens)
            token.RevokedAt = revokedAt;

        if (tokens.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);
    }

    private static SessionRefreshTokenRecord Map(SessionRefreshToken token) =>
        new()
        {
            Id = token.Id,
            TokenKind = token.TokenKind,
            CustomerId = token.CustomerId,
            ProductId = token.ProductId,
            DeviceId = token.DeviceId,
            SessionId = token.SessionId,
            TokenHash = token.TokenHash,
            ExpiresAt = token.ExpiresAt,
            CreatedAt = token.CreatedAt,
            RevokedAt = token.RevokedAt,
            ReplacedByTokenId = token.ReplacedByTokenId
        };
}
