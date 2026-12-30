using Clinic.Application.Security.Sessions;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class ProviderSessionRepository(ClinicDbContext db) : IProviderSessionRepository
{
    private static readonly SemaphoreSlim InMemoryGate = new(1, 1);
    private readonly ClinicDbContext _db = db;

    public async Task<bool> AddForActiveDeviceSessionAsync(
        ProviderSessionRecord session,
        Guid deviceSessionId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

                // Same parent-first lock order as registration-wide revocation (device_pairings first).
                await _db.DevicePairings
                    .Where(item => item.Id == session.DevicePairingId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(item => item.UpdatedAt, item => item.UpdatedAt),
                        cancellationToken);

                if (!await HasActiveDeviceSessionAsync(session, deviceSessionId, nowUtc, cancellationToken))
                {
                    await tx.RollbackAsync(cancellationToken);
                    return false;
                }

                _db.ProviderSessions.Add(ToEntity(session));
                await _db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return true;
            });
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            if (!await HasActiveDeviceSessionAsync(session, deviceSessionId, nowUtc, cancellationToken))
                return false;

            _db.ProviderSessions.Add(ToEntity(session));
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    private Task<bool> HasActiveDeviceSessionAsync(
        ProviderSessionRecord session,
        Guid deviceSessionId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken) =>
        _db.DeviceSessions
            .AsNoTracking()
            .AnyAsync(
                item => item.Id == deviceSessionId
                    && item.DevicePairingId == session.DevicePairingId
                    && item.DeviceId == session.DeviceId
                    && item.CustomerId == session.CustomerId
                    && item.RevokedAt == null
                    && item.ExpiresAt > nowUtc,
                cancellationToken);

    private static ProviderSession ToEntity(ProviderSessionRecord session) =>
        new()
        {
            Id = session.Id,
            CustomerId = session.CustomerId,
            ProviderId = session.ProviderId,
            OperatorId = session.OperatorId,
            DevicePairingId = session.DevicePairingId,
            DeviceId = session.DeviceId,
            CredentialHash = session.CredentialHash,
            CreatedAt = session.CreatedAt,
            LastActivityAt = session.LastActivityAt,
            ExpiresAt = session.ExpiresAt,
            AbsoluteExpiresAt = session.AbsoluteExpiresAt,
            RevokedAt = session.RevokedAt,
            RevocationReason = session.RevocationReason
        };

    public async Task<ProviderSessionRecord?> GetByCredentialHashAsync(
        string credentialHash,
        CancellationToken cancellationToken)
    {
        ProviderSession? session = await _db.ProviderSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.CredentialHash == credentialHash, cancellationToken);

        return session is null ? null : Map(session);
    }

    public async Task<ProviderSessionRecord?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        ProviderSession? session = await _db.ProviderSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

        return session is null ? null : Map(session);
    }

    public async Task<ProviderSessionRecord?> TouchActivityAsync(
        Guid sessionId,
        DateTimeOffset nowUtc,
        DateTimeOffset newExpiresAt,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            int updatedRows = await _db.ProviderSessions
                .Where(item => item.Id == sessionId
                    && item.RevokedAt == null
                    && item.ExpiresAt > nowUtc
                    && item.AbsoluteExpiresAt > nowUtc)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.LastActivityAt, nowUtc)
                        .SetProperty(item => item.ExpiresAt, newExpiresAt)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);

            if (updatedRows == 0)
                return null;

            return await GetByIdAsync(sessionId, cancellationToken);
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            ProviderSession? entity = await _db.ProviderSessions
                .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

            if (entity is null ||
                entity.RevokedAt is not null ||
                entity.ExpiresAt <= nowUtc ||
                entity.AbsoluteExpiresAt <= nowUtc)
            {
                return null;
            }

            entity.LastActivityAt = nowUtc;
            entity.ExpiresAt = newExpiresAt;
            entity.ConcurrencyVersion++;
            await _db.SaveChangesAsync(cancellationToken);

            return Map(entity);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<ProviderSessionRecord?> RevokeByCredentialHashAsync(
        string credentialHash,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            ProviderSession? existing = await _db.ProviderSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.CredentialHash == credentialHash, cancellationToken);

            if (existing is null)
                return null;

            await _db.ProviderSessions
                .Where(item => item.Id == existing.Id && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, revokedAt)
                        .SetProperty(item => item.RevocationReason, reason)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);

            return await GetByIdAsync(existing.Id, cancellationToken);
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            ProviderSession? entity = await _db.ProviderSessions
                .FirstOrDefaultAsync(item => item.CredentialHash == credentialHash, cancellationToken);
            if (entity is null)
                return null;

            if (entity.RevokedAt is null)
            {
                entity.RevokedAt = revokedAt;
                entity.RevocationReason = reason;
                entity.ConcurrencyVersion++;
                await _db.SaveChangesAsync(cancellationToken);
            }

            return Map(entity);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<bool> RevokeByIdAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            int updated = await _db.ProviderSessions
                .Where(item => item.Id == sessionId && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, revokedAt)
                        .SetProperty(item => item.RevocationReason, reason)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);

            return updated > 0;
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            ProviderSession? entity = await _db.ProviderSessions
                .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);
            if (entity is null || entity.RevokedAt is not null)
                return false;

            entity.RevokedAt = revokedAt;
            entity.RevocationReason = reason;
            entity.ConcurrencyVersion++;
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            return await _db.ProviderSessions
                .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, revokedAt)
                        .SetProperty(item => item.RevocationReason, reason)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            List<ProviderSession> sessions = await _db.ProviderSessions
                .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (ProviderSession session in sessions)
            {
                session.RevokedAt = revokedAt;
                session.RevocationReason = reason;
                session.ConcurrencyVersion++;
            }

            if (sessions.Count > 0)
                await _db.SaveChangesAsync(cancellationToken);

            return sessions.Count;
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<int> RevokeByProviderAndCustomerAsync(
        string providerId,
        Guid customerId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            return await _db.ProviderSessions
                .Where(item => item.CustomerId == customerId
                    && item.ProviderId == providerId
                    && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, revokedAt)
                        .SetProperty(item => item.RevocationReason, reason)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            List<ProviderSession> sessions = await _db.ProviderSessions
                .Where(item => item.CustomerId == customerId
                    && item.ProviderId == providerId
                    && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (ProviderSession session in sessions)
            {
                session.RevokedAt = revokedAt;
                session.RevocationReason = reason;
                session.ConcurrencyVersion++;
            }

            if (sessions.Count > 0)
                await _db.SaveChangesAsync(cancellationToken);

            return sessions.Count;
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    private static ProviderSessionRecord Map(ProviderSession session) =>
        new()
        {
            Id = session.Id,
            CustomerId = session.CustomerId,
            ProviderId = session.ProviderId,
            OperatorId = session.OperatorId,
            DevicePairingId = session.DevicePairingId,
            DeviceId = session.DeviceId,
            CredentialHash = session.CredentialHash,
            CreatedAt = session.CreatedAt,
            LastActivityAt = session.LastActivityAt,
            ExpiresAt = session.ExpiresAt,
            AbsoluteExpiresAt = session.AbsoluteExpiresAt,
            RevokedAt = session.RevokedAt,
            RevocationReason = session.RevocationReason
        };

    public async Task<int> RevokeByOperatorAndCustomerAsync(
        Guid operatorId,
        Guid customerId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            return await _db.ProviderSessions
                .Where(item => item.CustomerId == customerId
                    && item.OperatorId == operatorId
                    && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, revokedAt)
                        .SetProperty(item => item.RevocationReason, reason)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            List<ProviderSession> sessions = await _db.ProviderSessions
                .Where(item => item.CustomerId == customerId
                    && item.OperatorId == operatorId
                    && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (ProviderSession session in sessions)
            {
                session.RevokedAt = revokedAt;
                session.RevocationReason = reason;
                session.ConcurrencyVersion++;
            }

            if (sessions.Count > 0)
                await _db.SaveChangesAsync(cancellationToken);

            return sessions.Count;
        }
        finally
        {
            InMemoryGate.Release();
        }
    }
}
