using Clinic.Application.Security.Sessions;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class CoreSessionRepository(ClinicDbContext db) : ICoreSessionRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<CoreSessionRecord?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        CoreSession? session = await _db.CoreSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

        return session is null ? null : Map(session);
    }

    public async Task<bool> RevokeAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

                int updated = await _db.CoreSessions
                    .Where(item => item.Id == sessionId && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, revokedAt)
                            .SetProperty(item => item.RevocationReason, reason)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                await _db.SessionRefreshTokens
                    .Where(item => item.SessionId == sessionId && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, revokedAt)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                await tx.CommitAsync(cancellationToken);
                return updated > 0;
            });
        }

        CoreSession? entity = await _db.CoreSessions
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);
        if (entity is null)
            return false;

        bool changed = false;
        if (entity.RevokedAt is null)
        {
            entity.RevokedAt = revokedAt;
            entity.RevocationReason = reason;
            entity.ConcurrencyVersion++;
            changed = true;
        }

        List<SessionRefreshToken> tokens = await _db.SessionRefreshTokens
            .Where(item => item.SessionId == sessionId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (SessionRefreshToken token in tokens)
        {
            token.RevokedAt = revokedAt;
            token.ConcurrencyVersion++;
            changed = true;
        }

        if (changed)
            await _db.SaveChangesAsync(cancellationToken);

        return changed;
    }

    private static CoreSessionRecord Map(CoreSession session) =>
        new()
        {
            Id = session.Id,
            CustomerId = session.CustomerId,
            ProductId = session.ProductId,
            InstallationId = session.InstallationId,
            CreatedAt = session.CreatedAt,
            LastActivityAt = session.LastActivityAt,
            ExpiresAt = session.ExpiresAt,
            RevokedAt = session.RevokedAt,
            RevocationReason = session.RevocationReason
        };
}
