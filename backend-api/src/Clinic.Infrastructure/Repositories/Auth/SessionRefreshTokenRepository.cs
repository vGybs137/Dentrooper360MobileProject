using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class SessionRefreshTokenRepository(ClinicDbContext db) : ISessionRefreshTokenRepository
{
    private static readonly SemaphoreSlim InMemoryGate = new(1, 1);
    private readonly ClinicDbContext _db = db;

    public async Task CreateCoreSessionAsync(
        CoreSessionRecord session,
        SessionRefreshTokenRecord initialRefreshToken,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

                _db.CoreSessions.Add(ToCoreEntity(session));
                _db.SessionRefreshTokens.Add(ToRefreshEntity(initialRefreshToken));
                await _db.SaveChangesAsync(cancellationToken);

                await tx.CommitAsync(cancellationToken);
            });

            return;
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            _db.CoreSessions.Add(ToCoreEntity(session));
            _db.SessionRefreshTokens.Add(ToRefreshEntity(initialRefreshToken));
            await _db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task CreateDeviceSessionAsync(
        DeviceSessionRecord session,
        SessionRefreshTokenRecord initialRefreshToken,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

                await AcquireRegistrationLockAsync(session.DevicePairingId, cancellationToken);

                _db.DeviceSessions.Add(ToDeviceEntity(session));
                _db.SessionRefreshTokens.Add(ToRefreshEntity(initialRefreshToken));
                await _db.SaveChangesAsync(cancellationToken);

                await tx.CommitAsync(cancellationToken);
            });

            return;
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            _db.DeviceSessions.Add(ToDeviceEntity(session));
            _db.SessionRefreshTokens.Add(ToRefreshEntity(initialRefreshToken));
            await _db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<SessionRefreshIdentity?> InspectByHashAsync(
        string tokenHash,
        CancellationToken cancellationToken)
    {
        SessionRefreshToken? existing = await _db.SessionRefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);

        return existing is null ? null : ToIdentity(existing, existing.ExpiresAt);
    }

    public async Task<SessionRefreshInspection> RotateByHashAsync(
        string tokenHash,
        DateTimeOffset nowUtc,
        TimeSpan coreRefreshInactivity,
        TimeSpan deviceRefreshInactivity,
        Guid replacementTokenId,
        string replacementTokenHash,
        CancellationToken cancellationToken,
        Guid? expectedDeviceId = null)
    {
        if (_db.Database.IsRelational())
        {
            return await RotateRelationalAsync(
                tokenHash,
                nowUtc,
                coreRefreshInactivity,
                deviceRefreshInactivity,
                replacementTokenId,
                replacementTokenHash,
                expectedDeviceId,
                cancellationToken);
        }

        return await RotateInMemoryAsync(
            tokenHash,
            nowUtc,
            coreRefreshInactivity,
            deviceRefreshInactivity,
            replacementTokenId,
            replacementTokenHash,
            expectedDeviceId,
            cancellationToken);
    }

    public async Task<SessionRefreshIdentity?> RevokeFamilyByRefreshHashAsync(
        string tokenHash,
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

                SessionRefreshToken? existing = await _db.SessionRefreshTokens
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);

                if (existing is null)
                {
                    await tx.CommitAsync(cancellationToken);
                    return null;
                }

                if (existing.DevicePairingId is Guid registrationId)
                {
                    await AcquireRegistrationLockAsync(registrationId, cancellationToken);
                    await AcquireDeviceSessionLockAsync(existing.SessionId, cancellationToken);

                    DeviceSession? deviceSession = await _db.DeviceSessions
                        .AsNoTracking()
                        .FirstOrDefaultAsync(item => item.Id == existing.SessionId, cancellationToken);

                    if (deviceSession is null || deviceSession.RevokedAt is not null)
                    {
                        await tx.CommitAsync(cancellationToken);
                        return null;
                    }

                    await RevokeRegistrationRelationalAsync(registrationId, revokedAt, reason, cancellationToken);
                    await tx.CommitAsync(cancellationToken);
                    return ToIdentity(existing, existing.ExpiresAt);
                }

                await AcquireCoreSessionLockAsync(existing.SessionId, cancellationToken);
                CoreSession? coreSession = await _db.CoreSessions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item => item.Id == existing.SessionId, cancellationToken);

                if (coreSession is null || coreSession.RevokedAt is not null)
                {
                    await tx.CommitAsync(cancellationToken);
                    return null;
                }

                await RevokeSessionFamilyRelationalAsync(
                    existing.SessionId,
                    revokedAt,
                    reason,
                    cancellationToken);

                await tx.CommitAsync(cancellationToken);
                return ToIdentity(existing, existing.ExpiresAt);
            });
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            SessionRefreshToken? existing = await _db.SessionRefreshTokens
                .FirstOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
            if (existing is null)
                return null;

            if (existing.DevicePairingId is Guid registrationId)
            {
                DeviceSession? deviceSession = await _db.DeviceSessions
                    .FirstOrDefaultAsync(item => item.Id == existing.SessionId, cancellationToken);
                if (deviceSession is null || deviceSession.RevokedAt is not null)
                    return null;

                await RevokeRegistrationInMemoryAsync(registrationId, revokedAt, reason, cancellationToken);
                return ToIdentity(existing, existing.ExpiresAt);
            }

            CoreSession? coreSession = await _db.CoreSessions
                .FirstOrDefaultAsync(item => item.Id == existing.SessionId, cancellationToken);
            if (coreSession is null || coreSession.RevokedAt is not null)
                return null;

            await RevokeSessionFamilyInMemoryAsync(
                existing.SessionId,
                revokedAt,
                reason,
                cancellationToken);

            return ToIdentity(existing, existing.ExpiresAt);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<bool> RevokeFamilyBySessionIdAsync(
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

                Guid? registrationId = await _db.DeviceSessions
                    .AsNoTracking()
                    .Where(item => item.Id == sessionId)
                    .Select(item => (Guid?)item.DevicePairingId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (registrationId is Guid regId)
                    await AcquireRegistrationLockAsync(regId, cancellationToken);

                bool changed = await RevokeSessionFamilyRelationalAsync(
                    sessionId,
                    revokedAt,
                    reason,
                    cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return changed;
            });
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            return await RevokeSessionFamilyInMemoryAsync(
                sessionId,
                revokedAt,
                reason,
                cancellationToken);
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
                int changed = await RevokeRegistrationRelationalAsync(
                    devicePairingId,
                    revokedAt,
                    reason,
                    cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return changed;
            });
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            return await RevokeRegistrationInMemoryAsync(
                devicePairingId,
                revokedAt,
                reason,
                cancellationToken);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    private async Task<SessionRefreshInspection> RotateRelationalAsync(
        string tokenHash,
        DateTimeOffset nowUtc,
        TimeSpan coreRefreshInactivity,
        TimeSpan deviceRefreshInactivity,
        Guid replacementTokenId,
        string replacementTokenHash,
        Guid? expectedDeviceId,
        CancellationToken cancellationToken)
    {
        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

            SessionRefreshToken? candidate = await _db.SessionRefreshTokens
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);

            if (candidate is null)
            {
                await tx.CommitAsync(cancellationToken);
                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.Invalid
                };
            }

            // Canonical parent-first lock order:
            // 1. device_pairings (when device-bound) -> 2. core_sessions / 3. device_sessions ->
            // 4. operators / providers (session issuance) -> 5. operator_sessions ->
            // 6. session_refresh_tokens -> 7. registration_recovery_credentials
            if (candidate.DevicePairingId is Guid candidateRegId)
                await AcquireRegistrationLockAsync(candidateRegId, cancellationToken);

            if (string.Equals(candidate.TokenKind, AuthTokenKinds.CoreRefresh, StringComparison.Ordinal))
                await AcquireCoreSessionLockAsync(candidate.SessionId, cancellationToken);
            else if (string.Equals(candidate.TokenKind, AuthTokenKinds.DeviceRefresh, StringComparison.Ordinal))
                await AcquireDeviceSessionLockAsync(candidate.SessionId, cancellationToken);

            if (expectedDeviceId is Guid reqDeviceId)
            {
                if (!string.Equals(candidate.TokenKind, AuthTokenKinds.DeviceRefresh, StringComparison.Ordinal))
                {
                    await tx.CommitAsync(cancellationToken);
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.Invalid,
                        Identity = ToIdentity(candidate, candidate.ExpiresAt)
                    };
                }

                if (candidate.DeviceId != reqDeviceId)
                {
                    if (candidate.DevicePairingId is Guid mismatchRegId &&
                        await BelongsToActivePairingEpochRelationalAsync(candidate.SessionId, cancellationToken))
                    {
                        await RevokeRegistrationRelationalAsync(
                            mismatchRegId,
                            nowUtc,
                            "device_binding_mismatch",
                            cancellationToken);
                    }
                    else
                    {
                        await RevokeSessionFamilyRelationalAsync(
                            candidate.SessionId,
                            nowUtc,
                            "device_binding_mismatch",
                            cancellationToken);
                    }

                    await tx.CommitAsync(cancellationToken);
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.DeviceMismatch,
                        Identity = ToIdentity(candidate, candidate.ExpiresAt)
                    };
                }
            }

            int consumedRows = await _db.SessionRefreshTokens
                .Where(item => item.Id == candidate.Id
                    && item.ConsumedAt == null
                    && item.RevokedAt == null
                    && item.ExpiresAt > nowUtc)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.ConsumedAt, nowUtc)
                        .SetProperty(item => item.RevokedAt, nowUtc)
                        .SetProperty(item => item.ReplacedByTokenId, replacementTokenId)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);

            if (consumedRows == 0)
            {
                SessionRefreshToken existing = await _db.SessionRefreshTokens
                    .AsNoTracking()
                    .SingleAsync(item => item.Id == candidate.Id, cancellationToken);

                SessionRefreshIdentity existingIdentity = ToIdentity(existing, existing.ExpiresAt);

                if (existing.ConsumedAt is not null || existing.ReplacedByTokenId is not null)
                {
                    if (existing.DevicePairingId is Guid reuseRegId &&
                        await BelongsToActivePairingEpochRelationalAsync(existing.SessionId, cancellationToken))
                    {
                        await RevokeRegistrationRelationalAsync(
                            reuseRegId,
                            nowUtc,
                            "refresh_reuse_detected",
                            cancellationToken);
                    }
                    else
                    {
                        await RevokeSessionFamilyRelationalAsync(
                            existing.SessionId,
                            nowUtc,
                            "refresh_reuse_detected",
                            cancellationToken);
                    }

                    await tx.CommitAsync(cancellationToken);
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.ReuseDetected,
                        Identity = existingIdentity
                    };
                }

                if (existing.RevokedAt is not null)
                {
                    await RevokeSessionFamilyRelationalAsync(
                        existing.SessionId,
                        nowUtc,
                        "session_revoked",
                        cancellationToken);

                    await tx.CommitAsync(cancellationToken);
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.Revoked,
                        Identity = existingIdentity
                    };
                }

                await tx.CommitAsync(cancellationToken);
                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.Expired,
                    Identity = existingIdentity
                };
            }

            if (string.Equals(candidate.TokenKind, AuthTokenKinds.CoreRefresh, StringComparison.Ordinal))
            {
                DateTimeOffset newExpiresAt = nowUtc.Add(coreRefreshInactivity);

                int sessionUpdated = await _db.CoreSessions
                    .Where(item => item.Id == candidate.SessionId
                        && item.RevokedAt == null
                        && item.ExpiresAt > nowUtc)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.LastActivityAt, nowUtc)
                            .SetProperty(item => item.ExpiresAt, newExpiresAt)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                if (sessionUpdated == 0)
                {
                    CoreSession? session = await _db.CoreSessions
                        .AsNoTracking()
                        .FirstOrDefaultAsync(item => item.Id == candidate.SessionId, cancellationToken);

                    await tx.RollbackAsync(cancellationToken);
                    await RevokeFamilyBySessionIdAsync(
                        candidate.SessionId,
                        nowUtc,
                        "parent_session_invalid",
                        cancellationToken);
                    return new SessionRefreshInspection
                    {
                        Status = session is null || session.RevokedAt is not null
                            ? SessionRefreshStatus.Revoked
                            : SessionRefreshStatus.Expired,
                        Identity = ToIdentity(candidate, candidate.ExpiresAt)
                    };
                }

                _db.SessionRefreshTokens.Add(new SessionRefreshToken
                {
                    Id = replacementTokenId,
                    TokenKind = AuthTokenKinds.CoreRefresh,
                    SessionId = candidate.SessionId,
                    CoreSessionId = candidate.SessionId,
                    CustomerId = candidate.CustomerId,
                    ProductId = candidate.ProductId,
                    InstallationId = candidate.InstallationId,
                    TokenHash = replacementTokenHash,
                    CreatedAt = nowUtc,
                    ExpiresAt = newExpiresAt
                });

                await _db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.Rotated,
                    Identity = ToIdentity(candidate, newExpiresAt)
                };
            }

            if (string.Equals(candidate.TokenKind, AuthTokenKinds.DeviceRefresh, StringComparison.Ordinal) &&
                candidate.DevicePairingId is Guid registrationId &&
                candidate.DeviceId is Guid deviceId)
            {
                DateTimeOffset newExpiresAt = nowUtc.Add(deviceRefreshInactivity);

                int sessionUpdated = await _db.DeviceSessions
                    .Where(item => item.Id == candidate.SessionId
                        && item.RevokedAt == null
                        && item.ExpiresAt > nowUtc)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.LastActivityAt, nowUtc)
                            .SetProperty(item => item.ExpiresAt, newExpiresAt)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                if (sessionUpdated == 0)
                {
                    DeviceSession? session = await _db.DeviceSessions
                        .AsNoTracking()
                        .FirstOrDefaultAsync(item => item.Id == candidate.SessionId, cancellationToken);

                    await tx.RollbackAsync(cancellationToken);
                    await RevokeFamilyBySessionIdAsync(
                        candidate.SessionId,
                        nowUtc,
                        "parent_session_invalid",
                        cancellationToken);
                    return new SessionRefreshInspection
                    {
                        Status = session is null || session.RevokedAt is not null
                            ? SessionRefreshStatus.Revoked
                            : SessionRefreshStatus.Expired,
                        Identity = ToIdentity(candidate, candidate.ExpiresAt)
                    };
                }

                DevicePairing? pairing = await _db.DevicePairings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        item => item.Id == registrationId
                            && item.CustomerId == candidate.CustomerId
                            && item.DeviceId == deviceId,
                        cancellationToken);

                bool pairingValid = pairing is not null
                    && pairing.PairedAt is not null
                    && string.Equals(pairing.ProductId, candidate.ProductId, StringComparison.Ordinal);

                if (!pairingValid)
                {
                    await tx.RollbackAsync(cancellationToken);
                    await RevokeFamilyBySessionIdAsync(
                        candidate.SessionId,
                        nowUtc,
                        "device_registration_invalid",
                        cancellationToken);
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.Revoked,
                        Identity = ToIdentity(candidate, candidate.ExpiresAt)
                    };
                }

                // A pairing lockout is temporary (it can be triggered by anonymous failed pair attempts),
                // so it must not consume the token or revoke the registration's credentials.
                if (IsPairingLocked(pairing!, nowUtc))
                {
                    await tx.RollbackAsync(cancellationToken);
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.DeviceLocked,
                        Identity = ToIdentity(candidate, candidate.ExpiresAt)
                    };
                }

                _db.SessionRefreshTokens.Add(new SessionRefreshToken
                {
                    Id = replacementTokenId,
                    TokenKind = AuthTokenKinds.DeviceRefresh,
                    SessionId = candidate.SessionId,
                    DeviceSessionId = candidate.SessionId,
                    DevicePairingId = registrationId,
                    CustomerId = candidate.CustomerId,
                    ProductId = candidate.ProductId,
                    DeviceId = deviceId,
                    TokenHash = replacementTokenHash,
                    CreatedAt = nowUtc,
                    ExpiresAt = newExpiresAt
                });

                await _db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.Rotated,
                    Identity = ToIdentity(candidate, newExpiresAt)
                };
            }

            await tx.RollbackAsync(cancellationToken);
            return new SessionRefreshInspection
            {
                Status = SessionRefreshStatus.Invalid
            };
        });
    }

    private async Task<SessionRefreshInspection> RotateInMemoryAsync(
        string tokenHash,
        DateTimeOffset nowUtc,
        TimeSpan coreRefreshInactivity,
        TimeSpan deviceRefreshInactivity,
        Guid replacementTokenId,
        string replacementTokenHash,
        Guid? expectedDeviceId,
        CancellationToken cancellationToken)
    {
        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            SessionRefreshToken? existing = await _db.SessionRefreshTokens
                .FirstOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);

            if (existing is null)
            {
                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.Invalid
                };
            }

            SessionRefreshIdentity existingIdentity = ToIdentity(existing, existing.ExpiresAt);

            if (expectedDeviceId is Guid reqDeviceId)
            {
                if (!string.Equals(existing.TokenKind, AuthTokenKinds.DeviceRefresh, StringComparison.Ordinal))
                {
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.Invalid,
                        Identity = existingIdentity
                    };
                }

                if (existing.DeviceId != reqDeviceId)
                {
                    if (existing.DevicePairingId is Guid mismatchRegId &&
                        await BelongsToActivePairingEpochInMemoryAsync(existing.SessionId, cancellationToken))
                    {
                        await RevokeRegistrationInMemoryAsync(
                            mismatchRegId,
                            nowUtc,
                            "device_binding_mismatch",
                            cancellationToken);
                    }
                    else
                    {
                        await RevokeSessionFamilyInMemoryAsync(
                            existing.SessionId,
                            nowUtc,
                            "device_binding_mismatch",
                            cancellationToken);
                    }

                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.DeviceMismatch,
                        Identity = existingIdentity
                    };
                }
            }

            if (existing.ConsumedAt is not null || existing.ReplacedByTokenId is not null)
            {
                if (existing.DevicePairingId is Guid reuseRegId &&
                    await BelongsToActivePairingEpochInMemoryAsync(existing.SessionId, cancellationToken))
                {
                    await RevokeRegistrationInMemoryAsync(
                        reuseRegId,
                        nowUtc,
                        "refresh_reuse_detected",
                        cancellationToken);
                }
                else
                {
                    await RevokeSessionFamilyInMemoryAsync(
                        existing.SessionId,
                        nowUtc,
                        "refresh_reuse_detected",
                        cancellationToken);
                }

                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.ReuseDetected,
                    Identity = existingIdentity
                };
            }

            if (existing.RevokedAt is not null)
            {
                await RevokeSessionFamilyInMemoryAsync(
                    existing.SessionId,
                    nowUtc,
                    "session_revoked",
                    cancellationToken);

                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.Revoked,
                    Identity = existingIdentity
                };
            }

            if (existing.ExpiresAt <= nowUtc)
            {
                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.Expired,
                    Identity = existingIdentity
                };
            }

            if (string.Equals(existing.TokenKind, AuthTokenKinds.CoreRefresh, StringComparison.Ordinal))
            {
                CoreSession? coreSession = await _db.CoreSessions
                    .FirstOrDefaultAsync(item => item.Id == existing.SessionId, cancellationToken);

                if (coreSession is null || coreSession.RevokedAt is not null)
                {
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.Revoked,
                        Identity = existingIdentity
                    };
                }

                if (coreSession.ExpiresAt <= nowUtc)
                {
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.Expired,
                        Identity = existingIdentity
                    };
                }

                DateTimeOffset newExpiresAt = nowUtc.Add(coreRefreshInactivity);
                existing.ConsumedAt = nowUtc;
                existing.RevokedAt = nowUtc;
                existing.ReplacedByTokenId = replacementTokenId;
                existing.ConcurrencyVersion++;

                coreSession.LastActivityAt = nowUtc;
                coreSession.ExpiresAt = newExpiresAt;
                coreSession.ConcurrencyVersion++;

                _db.SessionRefreshTokens.Add(new SessionRefreshToken
                {
                    Id = replacementTokenId,
                    TokenKind = AuthTokenKinds.CoreRefresh,
                    SessionId = existing.SessionId,
                    CoreSessionId = existing.SessionId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    InstallationId = existing.InstallationId,
                    TokenHash = replacementTokenHash,
                    CreatedAt = nowUtc,
                    ExpiresAt = newExpiresAt
                });

                await _db.SaveChangesAsync(cancellationToken);

                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.Rotated,
                    Identity = ToIdentity(existing, newExpiresAt)
                };
            }

            if (string.Equals(existing.TokenKind, AuthTokenKinds.DeviceRefresh, StringComparison.Ordinal) &&
                existing.DevicePairingId is Guid registrationId &&
                existing.DeviceId is Guid deviceId)
            {
                DeviceSession? deviceSession = await _db.DeviceSessions
                    .FirstOrDefaultAsync(item => item.Id == existing.SessionId, cancellationToken);

                if (deviceSession is null || deviceSession.RevokedAt is not null)
                {
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.Revoked,
                        Identity = existingIdentity
                    };
                }

                if (deviceSession.ExpiresAt <= nowUtc)
                {
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.Expired,
                        Identity = existingIdentity
                    };
                }

                DevicePairing? pairing = await _db.DevicePairings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        item => item.Id == registrationId
                            && item.CustomerId == existing.CustomerId
                            && item.DeviceId == deviceId,
                        cancellationToken);

                bool pairingValid = pairing is not null
                    && pairing.PairedAt is not null
                    && string.Equals(pairing.ProductId, existing.ProductId, StringComparison.Ordinal);

                if (!pairingValid)
                {
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.Revoked,
                        Identity = existingIdentity
                    };
                }

                if (IsPairingLocked(pairing!, nowUtc))
                {
                    return new SessionRefreshInspection
                    {
                        Status = SessionRefreshStatus.DeviceLocked,
                        Identity = existingIdentity
                    };
                }

                DateTimeOffset newExpiresAt = nowUtc.Add(deviceRefreshInactivity);
                existing.ConsumedAt = nowUtc;
                existing.RevokedAt = nowUtc;
                existing.ReplacedByTokenId = replacementTokenId;
                existing.ConcurrencyVersion++;

                deviceSession.LastActivityAt = nowUtc;
                deviceSession.ExpiresAt = newExpiresAt;
                deviceSession.ConcurrencyVersion++;

                _db.SessionRefreshTokens.Add(new SessionRefreshToken
                {
                    Id = replacementTokenId,
                    TokenKind = AuthTokenKinds.DeviceRefresh,
                    SessionId = existing.SessionId,
                    DeviceSessionId = existing.SessionId,
                    DevicePairingId = registrationId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = deviceId,
                    TokenHash = replacementTokenHash,
                    CreatedAt = nowUtc,
                    ExpiresAt = newExpiresAt
                });

                await _db.SaveChangesAsync(cancellationToken);

                return new SessionRefreshInspection
                {
                    Status = SessionRefreshStatus.Rotated,
                    Identity = ToIdentity(existing, newExpiresAt)
                };
            }

            return new SessionRefreshInspection
            {
                Status = SessionRefreshStatus.Invalid
            };
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    private async Task<bool> RevokeSessionFamilyRelationalAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken,
        Guid? compromisedRegistrationId = null)
    {
        // Acquire exclusive parent session PK lock unconditionally first (even if already revoked)
        // so concurrent RotateRelationalAsync transactions cannot commit a child token mid-scan.
        await AcquireCoreSessionLockAsync(sessionId, cancellationToken);
        await AcquireDeviceSessionLockAsync(sessionId, cancellationToken);

        int coreRows = await _db.CoreSessions
            .Where(item => item.Id == sessionId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, revokedAt)
                    .SetProperty(item => item.RevocationReason, reason)
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        int deviceRows = await _db.DeviceSessions
            .Where(item => item.Id == sessionId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, revokedAt)
                    .SetProperty(item => item.RevocationReason, reason)
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        if (compromisedRegistrationId is Guid regId)
        {
            await _db.OperatorSessions
                .Where(item => item.DevicePairingId == regId && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, revokedAt)
                        .SetProperty(item => item.RevocationReason, reason)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);
        }

        int tokenRows = await _db.SessionRefreshTokens
            .Where(item => item.SessionId == sessionId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, revokedAt)
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        if (compromisedRegistrationId is Guid compromisedRegId)
        {
            await _db.RegistrationRecoveryCredentials
                .Where(item => item.DevicePairingId == compromisedRegId && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, revokedAt)
                        .SetProperty(item => item.RevocationReason, reason)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);
        }

        return coreRows > 0 || deviceRows > 0 || tokenRows > 0;
    }

    private async Task<bool> BelongsToActivePairingEpochRelationalAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        DeviceSession? session = await _db.DeviceSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

        if (session is null)
            return false;

        if (session.RevokedAt is null)
            return true;

        if (!string.Equals(session.RevocationReason, "superseded_by_recovery", StringComparison.Ordinal))
            return false;

        DateTimeOffset supersededAt = session.RevokedAt.Value;
        bool epochTerminatedLater = await _db.DeviceSessions
            .AsNoTracking()
            .AnyAsync(
                item => item.DevicePairingId == session.DevicePairingId
                    && item.Id != session.Id
                    && item.CreatedAt >= supersededAt
                    && item.RevokedAt != null
                    && item.RevocationReason != "superseded_by_recovery",
                cancellationToken);

        return !epochTerminatedLater;
    }

    private async Task<bool> BelongsToActivePairingEpochInMemoryAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        DeviceSession? session = await _db.DeviceSessions
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

        if (session is null)
            return false;

        if (session.RevokedAt is null)
            return true;

        if (!string.Equals(session.RevocationReason, "superseded_by_recovery", StringComparison.Ordinal))
            return false;

        DateTimeOffset supersededAt = session.RevokedAt.Value;
        bool epochTerminatedLater = await _db.DeviceSessions
            .AnyAsync(
                item => item.DevicePairingId == session.DevicePairingId
                    && item.Id != session.Id
                    && item.CreatedAt >= supersededAt
                    && item.RevokedAt != null
                    && item.RevocationReason != "superseded_by_recovery",
                cancellationToken);

        return !epochTerminatedLater;
    }

    private async Task<int> RevokeRegistrationRelationalAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        int sessions = await _db.DeviceSessions
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, revokedAt)
                    .SetProperty(item => item.RevocationReason, reason)
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        await _db.OperatorSessions
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, revokedAt)
                    .SetProperty(item => item.RevocationReason, reason)
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        int tokens = await _db.SessionRefreshTokens
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, revokedAt)
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        await _db.RegistrationRecoveryCredentials
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, revokedAt)
                    .SetProperty(item => item.RevocationReason, reason)
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        return sessions + tokens;
    }

    private async Task<int> RevokeRegistrationInMemoryAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        int count = 0;

        List<DeviceSession> sessions = await _db.DeviceSessions
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (DeviceSession session in sessions)
        {
            session.RevokedAt = revokedAt;
            session.RevocationReason = reason;
            session.ConcurrencyVersion++;
            count++;
        }

        List<OperatorSession> providerSessions = await _db.OperatorSessions
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (OperatorSession providerSession in providerSessions)
        {
            providerSession.RevokedAt = revokedAt;
            providerSession.RevocationReason = reason;
            providerSession.ConcurrencyVersion++;
        }

        List<SessionRefreshToken> tokens = await _db.SessionRefreshTokens
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (SessionRefreshToken token in tokens)
        {
            token.RevokedAt = revokedAt;
            token.ConcurrencyVersion++;
            count++;
        }

        List<RegistrationRecoveryCredential> recoveryCredentials = await _db.RegistrationRecoveryCredentials
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (RegistrationRecoveryCredential credential in recoveryCredentials)
        {
            credential.RevokedAt = revokedAt;
            credential.RevocationReason = reason;
            credential.ConcurrencyVersion++;
        }

        if (count > 0 || providerSessions.Count > 0 || recoveryCredentials.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);

        return count;
    }

    private static bool IsPairingLocked(DevicePairing pairing, DateTimeOffset nowUtc) =>
        pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > nowUtc);

    private Task AcquireRegistrationLockAsync(Guid devicePairingId, CancellationToken cancellationToken) =>
        _db.DevicePairings
            .Where(item => item.Id == devicePairingId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.UpdatedAt, item => item.UpdatedAt),
                cancellationToken);

    private Task AcquireCoreSessionLockAsync(Guid sessionId, CancellationToken cancellationToken) =>
        _db.CoreSessions
            .Where(item => item.Id == sessionId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.LastActivityAt, item => item.LastActivityAt),
                cancellationToken);

    private Task AcquireDeviceSessionLockAsync(Guid sessionId, CancellationToken cancellationToken) =>
        _db.DeviceSessions
            .Where(item => item.Id == sessionId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.LastActivityAt, item => item.LastActivityAt),
                cancellationToken);

    private async Task<bool> RevokeSessionFamilyInMemoryAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken,
        Guid? compromisedRegistrationId = null)
    {
        bool changed = false;

        CoreSession? coreSession = await _db.CoreSessions
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);
        if (coreSession is not null && coreSession.RevokedAt is null)
        {
            coreSession.RevokedAt = revokedAt;
            coreSession.RevocationReason = reason;
            coreSession.ConcurrencyVersion++;
            changed = true;
        }

        DeviceSession? deviceSession = await _db.DeviceSessions
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);
        if (deviceSession is not null && deviceSession.RevokedAt is null)
        {
            deviceSession.RevokedAt = revokedAt;
            deviceSession.RevocationReason = reason;
            deviceSession.ConcurrencyVersion++;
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

        if (compromisedRegistrationId is Guid regId)
        {
            List<OperatorSession> providerSessions = await _db.OperatorSessions
                .Where(item => item.DevicePairingId == regId && item.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (OperatorSession ps in providerSessions)
            {
                ps.RevokedAt = revokedAt;
                ps.RevocationReason = reason;
                ps.ConcurrencyVersion++;
                changed = true;
            }

            List<RegistrationRecoveryCredential> recoveries = await _db.RegistrationRecoveryCredentials
                .Where(item => item.DevicePairingId == regId && item.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (RegistrationRecoveryCredential rc in recoveries)
            {
                rc.RevokedAt = revokedAt;
                rc.RevocationReason = reason;
                rc.ConcurrencyVersion++;
                changed = true;
            }
        }

        if (changed)
            await _db.SaveChangesAsync(cancellationToken);

        return changed;
    }

    private static CoreSession ToCoreEntity(CoreSessionRecord record) =>
        new()
        {
            Id = record.Id,
            CustomerId = record.CustomerId,
            ProductId = record.ProductId,
            InstallationId = record.InstallationId,
            CreatedAt = record.CreatedAt,
            LastActivityAt = record.LastActivityAt,
            ExpiresAt = record.ExpiresAt,
            RevokedAt = record.RevokedAt,
            RevocationReason = record.RevocationReason
        };

    private static DeviceSession ToDeviceEntity(DeviceSessionRecord record) =>
        new()
        {
            Id = record.Id,
            DevicePairingId = record.DevicePairingId,
            CustomerId = record.CustomerId,
            ProductId = record.ProductId,
            DeviceId = record.DeviceId,
            CreatedAt = record.CreatedAt,
            LastActivityAt = record.LastActivityAt,
            ExpiresAt = record.ExpiresAt,
            RevokedAt = record.RevokedAt,
            RevocationReason = record.RevocationReason
        };

    private static SessionRefreshToken ToRefreshEntity(SessionRefreshTokenRecord record) =>
        new()
        {
            Id = record.Id,
            TokenKind = record.TokenKind,
            SessionId = record.SessionId,
            CoreSessionId = record.CoreSessionId,
            DeviceSessionId = record.DeviceSessionId,
            DevicePairingId = record.DevicePairingId,
            CustomerId = record.CustomerId,
            ProductId = record.ProductId,
            InstallationId = record.InstallationId,
            DeviceId = record.DeviceId,
            TokenHash = record.TokenHash,
            ExpiresAt = record.ExpiresAt,
            CreatedAt = record.CreatedAt,
            ConsumedAt = record.ConsumedAt,
            RevokedAt = record.RevokedAt,
            ReplacedByTokenId = record.ReplacedByTokenId
        };

    private static SessionRefreshIdentity ToIdentity(
        SessionRefreshToken token,
        DateTimeOffset sessionExpiresAt) =>
        new()
        {
            TokenId = token.Id,
            SessionId = token.SessionId,
            TokenKind = token.TokenKind,
            CustomerId = token.CustomerId,
            ProductId = token.ProductId,
            InstallationId = token.InstallationId,
            RegistrationId = token.DevicePairingId,
            DeviceId = token.DeviceId,
            SessionExpiresAt = sessionExpiresAt
        };
}
