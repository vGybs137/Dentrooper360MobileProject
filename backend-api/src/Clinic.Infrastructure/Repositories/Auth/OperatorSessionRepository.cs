using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Sessions;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class OperatorSessionRepository(ClinicDbContext db) : IOperatorSessionRepository
{
    private static readonly SemaphoreSlim InMemoryGate = new(1, 1);
    private readonly ClinicDbContext _db = db;

    public Task<bool> AddForActiveDeviceSessionAsync(
        OperatorSessionRecord session,
        Guid deviceSessionId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken) =>
        AddCoreAsync(
            session,
            deviceSessionId,
            expectedPasswordHash: null,
            recordLoginSuccess: false,
            nowUtc,
            cancellationToken);

    public Task<bool> AddForActiveDeviceSessionAndRecordLoginSuccessAsync(
        OperatorSessionRecord session,
        Guid deviceSessionId,
        string expectedPasswordHash,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken) =>
        AddCoreAsync(
            session,
            deviceSessionId,
            expectedPasswordHash,
            recordLoginSuccess: true,
            nowUtc,
            cancellationToken);

    public async Task<OperatorSessionRecord?> GetByCredentialHashAsync(
        string credentialHash,
        CancellationToken cancellationToken)
    {
        OperatorSession? session = await _db.OperatorSessions
            .AsNoTracking()
            .Where(item => item.CredentialHash == credentialHash)
            .Select(item => new OperatorSession
            {
                Id = item.Id,
                CustomerId = item.CustomerId,
                OperatorId = item.OperatorId,
                ProviderId = item.ProviderId,
                DevicePairingId = item.DevicePairingId,
                DeviceId = item.DeviceId,
                CredentialHash = string.Empty,
                CreatedAt = item.CreatedAt,
                LastActivityAt = item.LastActivityAt,
                ExpiresAt = item.ExpiresAt,
                AbsoluteExpiresAt = item.AbsoluteExpiresAt,
                RevokedAt = item.RevokedAt,
                RevocationReason = item.RevocationReason,
                ConcurrencyVersion = item.ConcurrencyVersion
            })
            .FirstOrDefaultAsync(cancellationToken);

        return session is null ? null : Map(session);
    }

    public async Task<OperatorSessionRecord?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        OperatorSession? session = await _db.OperatorSessions
            .AsNoTracking()
            .Where(item => item.Id == sessionId)
            .Select(item => new OperatorSession
            {
                Id = item.Id,
                CustomerId = item.CustomerId,
                OperatorId = item.OperatorId,
                ProviderId = item.ProviderId,
                DevicePairingId = item.DevicePairingId,
                DeviceId = item.DeviceId,
                CredentialHash = string.Empty,
                CreatedAt = item.CreatedAt,
                LastActivityAt = item.LastActivityAt,
                ExpiresAt = item.ExpiresAt,
                AbsoluteExpiresAt = item.AbsoluteExpiresAt,
                RevokedAt = item.RevokedAt,
                RevocationReason = item.RevocationReason,
                ConcurrencyVersion = item.ConcurrencyVersion
            })
            .FirstOrDefaultAsync(cancellationToken);

        return session is null ? null : Map(session);
    }

    public async Task<OperatorSessionRecord?> TouchActivityAsync(
        Guid sessionId,
        DateTimeOffset nowUtc,
        DateTimeOffset newExpiresAt,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            int updatedRows = await _db.OperatorSessions
                .Where(item => item.Id == sessionId
                    && item.RevokedAt == null
                    && item.OperatorId != Guid.Empty
                    && item.ExpiresAt > nowUtc
                    && item.AbsoluteExpiresAt > nowUtc)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            item => item.LastActivityAt,
                            item => item.LastActivityAt < nowUtc ? nowUtc : item.LastActivityAt)
                        .SetProperty(
                            item => item.ExpiresAt,
                            item => item.ExpiresAt < newExpiresAt
                                ? (newExpiresAt > item.AbsoluteExpiresAt ? item.AbsoluteExpiresAt : newExpiresAt)
                                : item.ExpiresAt)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);

            if (updatedRows == 0)
                return null;

            return await GetByIdAsync(sessionId, cancellationToken);
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            OperatorSession? entity = await _db.OperatorSessions
                .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

            if (entity is null ||
                entity.RevokedAt is not null ||
                entity.OperatorId == Guid.Empty ||
                entity.ExpiresAt <= nowUtc ||
                entity.AbsoluteExpiresAt <= nowUtc)
            {
                return null;
            }

            if (entity.LastActivityAt < nowUtc)
                entity.LastActivityAt = nowUtc;

            DateTimeOffset cappedExpiresAt = newExpiresAt > entity.AbsoluteExpiresAt
                ? entity.AbsoluteExpiresAt
                : newExpiresAt;
            if (entity.ExpiresAt < cappedExpiresAt)
                entity.ExpiresAt = cappedExpiresAt;

            entity.ConcurrencyVersion++;
            await _db.SaveChangesAsync(cancellationToken);

            return Map(entity);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<OperatorSessionRecord?> RevokeByCredentialHashAsync(
        string credentialHash,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            OperatorSession? existing = await _db.OperatorSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.CredentialHash == credentialHash, cancellationToken);

            if (existing is null)
                return null;

            await _db.OperatorSessions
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
            OperatorSession? entity = await _db.OperatorSessions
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
            int updated = await _db.OperatorSessions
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
            OperatorSession? entity = await _db.OperatorSessions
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
            IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);
                await AcquireRegistrationLockAsync(devicePairingId, cancellationToken);
                int revoked = await _db.OperatorSessions
                    .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, revokedAt)
                            .SetProperty(item => item.RevocationReason, reason)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return revoked;
            });
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            List<OperatorSession> sessions = await _db.OperatorSessions
                .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (OperatorSession session in sessions)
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
            IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);
                await AcquireProviderLockAsync(customerId, providerId, cancellationToken);
                int revoked = await _db.OperatorSessions
                    .Where(item => item.CustomerId == customerId
                        && item.ProviderId == providerId
                        && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, revokedAt)
                            .SetProperty(item => item.RevocationReason, reason)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return revoked;
            });
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            List<OperatorSession> sessions = await _db.OperatorSessions
                .Where(item => item.CustomerId == customerId
                    && item.ProviderId == providerId
                    && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (OperatorSession session in sessions)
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

    public async Task<int> RevokeByOperatorAndCustomerAsync(
        Guid operatorId,
        Guid customerId,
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
                await AcquireOperatorLockAsync(customerId, operatorId, cancellationToken);
                int revoked = await _db.OperatorSessions
                    .Where(item => item.CustomerId == customerId
                        && item.OperatorId == operatorId
                        && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, revokedAt)
                            .SetProperty(item => item.RevocationReason, reason)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return revoked;
            });
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            List<OperatorSession> sessions = await _db.OperatorSessions
                .Where(item => item.CustomerId == customerId
                    && item.OperatorId == operatorId
                    && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (OperatorSession session in sessions)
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

    private async Task<bool> AddCoreAsync(
        OperatorSessionRecord session,
        Guid deviceSessionId,
        string? expectedPasswordHash,
        bool recordLoginSuccess,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

                // Parent-first lock order:
                // device_pairings -> operators -> providers -> operator_sessions.
                // Registration-wide revocation locks the pairing first. Operator-wide and
                // provider-wide revocation lock the operator or provider row before sessions.
                await AcquireRegistrationLockAsync(session.DevicePairingId, cancellationToken);
                await AcquireOperatorLockAsync(session.CustomerId, session.OperatorId, cancellationToken);
                await AcquireProviderLockAsync(session.CustomerId, session.ProviderId, cancellationToken);

                if (!await HasActiveDeviceSessionAsync(session, deviceSessionId, nowUtc, cancellationToken) ||
                    !await IsOperatorEligibleForIssuanceAsync(session, expectedPasswordHash, nowUtc, cancellationToken))
                {
                    await tx.RollbackAsync(cancellationToken);
                    return false;
                }

                _db.OperatorSessions.Add(ToEntity(session));
                await _db.SaveChangesAsync(cancellationToken);

                if (recordLoginSuccess &&
                    !await RecordLoginSuccessInTransactionAsync(
                        session,
                        expectedPasswordHash,
                        nowUtc,
                        cancellationToken))
                {
                    await tx.RollbackAsync(cancellationToken);
                    return false;
                }

                await tx.CommitAsync(cancellationToken);
                return true;
            });
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            if (!await HasActiveDeviceSessionAsync(session, deviceSessionId, nowUtc, cancellationToken) ||
                !await IsOperatorEligibleForIssuanceAsync(session, expectedPasswordHash, nowUtc, cancellationToken))
            {
                return false;
            }

            _db.OperatorSessions.Add(ToEntity(session));
            await _db.SaveChangesAsync(cancellationToken);

            if (recordLoginSuccess &&
                !await RecordLoginSuccessInTransactionAsync(
                    session,
                    expectedPasswordHash,
                    nowUtc,
                    cancellationToken))
            {
                OperatorSession? inserted = await _db.OperatorSessions
                    .FirstOrDefaultAsync(item => item.Id == session.Id, cancellationToken);
                if (inserted is not null)
                {
                    _db.OperatorSessions.Remove(inserted);
                    await _db.SaveChangesAsync(cancellationToken);
                }

                return false;
            }

            return true;
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    private Task AcquireRegistrationLockAsync(Guid devicePairingId, CancellationToken cancellationToken) =>
        _db.DevicePairings
            .Where(item => item.Id == devicePairingId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.UpdatedAt, item => item.UpdatedAt),
                cancellationToken);

    private Task AcquireOperatorLockAsync(
        Guid customerId,
        Guid operatorId,
        CancellationToken cancellationToken) =>
        _db.Operators
            .Where(item => item.CustomerId == customerId && item.Id == operatorId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.LastModifiedAt, item => item.LastModifiedAt),
                cancellationToken);

    private Task AcquireProviderLockAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken) =>
        _db.Providers
            .Where(item => item.CustomerId == customerId && item.Id == providerId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.LastModifiedAt, item => item.LastModifiedAt),
                cancellationToken);

    private Task<bool> HasActiveDeviceSessionAsync(
        OperatorSessionRecord session,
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

    private async Task<bool> IsOperatorEligibleForIssuanceAsync(
        OperatorSessionRecord session,
        string? expectedPasswordHash,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        Operator? operatorAccount = await _db.Operators
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.CustomerId == session.CustomerId && item.Id == session.OperatorId,
                cancellationToken);

        if (operatorAccount is null ||
            !operatorAccount.IsActive ||
            !operatorAccount.IsAccountEnabled ||
            operatorAccount.IsLocked ||
            string.IsNullOrWhiteSpace(operatorAccount.ProviderId) ||
            !string.Equals(operatorAccount.ProviderId, session.ProviderId, StringComparison.Ordinal) ||
            (operatorAccount.LockedUntil is { } lockedUntil && lockedUntil > nowUtc) ||
            (operatorAccount.HasExpiry &&
             (operatorAccount.ExpiresAt is null || operatorAccount.ExpiresAt <= nowUtc)))
        {
            return false;
        }

        if (expectedPasswordHash is not null &&
            !string.Equals(operatorAccount.Password, expectedPasswordHash, StringComparison.Ordinal))
        {
            return false;
        }

        Provider? provider = await _db.Providers
            .AsNoTracking()
            .Include(item => item.Person)
            .FirstOrDefaultAsync(
                item => item.CustomerId == session.CustomerId && item.Id == session.ProviderId,
                cancellationToken);
        if (provider is null ||
            provider.DeletedAt is not null ||
            provider.Person.DeletedAt is not null ||
            !provider.Person.IsActive)
        {
            return false;
        }

        List<ProviderClinicMembership> memberships = await _db.ProviderClinicMemberships
            .AsNoTracking()
            .Where(item =>
                item.CustomerId == provider.CustomerId &&
                item.ProviderId == provider.Id)
            .ToListAsync(cancellationToken);

        bool membershipDeactivated = memberships.Count > 0
            && memberships.All(item => item.DeletedAt is not null || !item.IsActive);
        return !membershipDeactivated;
    }

    private async Task<bool> RecordLoginSuccessInTransactionAsync(
        OperatorSessionRecord session,
        string? expectedPasswordHash,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            int updated = await _db.Operators
                .Where(item =>
                    item.CustomerId == session.CustomerId &&
                    item.Id == session.OperatorId &&
                    item.IsActive &&
                    item.IsAccountEnabled &&
                    !item.IsLocked &&
                    item.ProviderId == session.ProviderId &&
                    (expectedPasswordHash == null || item.Password == expectedPasswordHash) &&
                    (item.LockedUntil == null || item.LockedUntil <= succeededAt) &&
                    (!item.HasExpiry || (item.ExpiresAt != null && item.ExpiresAt > succeededAt)))
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.FailedLoginAttempts, 0)
                        .SetProperty(item => item.LockedUntil, (DateTimeOffset?)null)
                        .SetProperty(item => item.LastSuccessfulLoginAt, succeededAt),
                    cancellationToken);

            return updated == 1;
        }

        Operator? tracked = await _db.Operators
            .FirstOrDefaultAsync(
                item => item.CustomerId == session.CustomerId && item.Id == session.OperatorId,
                cancellationToken);
        if (tracked is null ||
            !tracked.IsActive ||
            !tracked.IsAccountEnabled ||
            tracked.IsLocked ||
            !string.Equals(tracked.ProviderId, session.ProviderId, StringComparison.Ordinal) ||
            (expectedPasswordHash is not null &&
             !string.Equals(tracked.Password, expectedPasswordHash, StringComparison.Ordinal)) ||
            (tracked.LockedUntil is { } lockedUntil && lockedUntil > succeededAt) ||
            (tracked.HasExpiry && (tracked.ExpiresAt is null || tracked.ExpiresAt <= succeededAt)))
        {
            return false;
        }

        tracked.FailedLoginAttempts = 0;
        tracked.LockedUntil = null;
        tracked.LastSuccessfulLoginAt = succeededAt;
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static OperatorSession ToEntity(OperatorSessionRecord session) =>
        new()
        {
            Id = session.Id,
            CustomerId = session.CustomerId,
            OperatorId = session.OperatorId,
            ProviderId = session.ProviderId,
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

    private static OperatorSessionRecord Map(OperatorSession session) =>
        new()
        {
            Id = session.Id,
            CustomerId = session.CustomerId,
            OperatorId = session.OperatorId,
            ProviderId = session.ProviderId,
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
}
