using Clinic.Application.Security.Sessions;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class DeviceSessionRepository(ClinicDbContext db) : IDeviceSessionRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<DeviceSessionRecord?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        DeviceSession? session = await _db.DeviceSessions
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

                int updated = await _db.DeviceSessions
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

        DeviceSession? entity = await _db.DeviceSessions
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

    public async Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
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

                int updated = await _db.DeviceSessions
                    .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, revokedAt)
                            .SetProperty(item => item.RevocationReason, reason)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                await _db.SessionRefreshTokens
                    .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, revokedAt)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                await tx.CommitAsync(cancellationToken);
                return updated;
            });
        }

        List<DeviceSession> sessions = await _db.DeviceSessions
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (DeviceSession session in sessions)
        {
            session.RevokedAt = revokedAt;
            session.RevocationReason = reason;
            session.ConcurrencyVersion++;
        }

        List<SessionRefreshToken> tokens = await _db.SessionRefreshTokens
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (SessionRefreshToken token in tokens)
        {
            token.RevokedAt = revokedAt;
            token.ConcurrencyVersion++;
        }

        if (sessions.Count > 0 || tokens.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);

        return sessions.Count;
    }

    private static DeviceSessionRecord Map(DeviceSession session) =>
        new()
        {
            Id = session.Id,
            DevicePairingId = session.DevicePairingId,
            CustomerId = session.CustomerId,
            ProductId = session.ProductId,
            DeviceId = session.DeviceId,
            CreatedAt = session.CreatedAt,
            LastActivityAt = session.LastActivityAt,
            ExpiresAt = session.ExpiresAt,
            RevokedAt = session.RevokedAt,
            RevocationReason = session.RevocationReason
        };
}
