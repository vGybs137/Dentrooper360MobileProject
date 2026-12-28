using Clinic.Application.Security.Pairing;
using Clinic.Contracts.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class RegistrationRecoveryCredentialRepository(ClinicDbContext db)
    : IRegistrationRecoveryCredentialRepository
{
    private static readonly SemaphoreSlim InMemoryGate = new(1, 1);
    private readonly ClinicDbContext _db = db;

    public async Task ReplaceActiveForRegistrationAsync(
        RegistrationRecoveryCredentialRecord credential,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

                await AcquireRegistrationLockAsync(credential.DevicePairingId, cancellationToken);

                await _db.RegistrationRecoveryCredentials
                    .Where(item => item.DevicePairingId == credential.DevicePairingId && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, nowUtc)
                            .SetProperty(item => item.RevocationReason, "reissued")
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                _db.RegistrationRecoveryCredentials.Add(ToEntity(credential));
                await _db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
            });

            return;
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            List<RegistrationRecoveryCredential> active = await _db.RegistrationRecoveryCredentials
                .Where(item => item.DevicePairingId == credential.DevicePairingId && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (RegistrationRecoveryCredential row in active)
            {
                row.RevokedAt = nowUtc;
                row.RevocationReason = "reissued";
                row.ConcurrencyVersion++;
            }

            _db.RegistrationRecoveryCredentials.Add(ToEntity(credential));
            await _db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<RegistrationRecoveryRotationResult> RotateByHashAsync(
        string credentialHash,
        DateTimeOffset nowUtc,
        TimeSpan inactivityLifetime,
        Guid replacementCredentialId,
        string replacementCredentialHash,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

                int consumedRows = await _db.RegistrationRecoveryCredentials
                    .Where(item => item.CredentialHash == credentialHash
                        && item.ConsumedAt == null
                        && item.RevokedAt == null
                        && item.ExpiresAt > nowUtc)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.ConsumedAt, nowUtc)
                            .SetProperty(item => item.RevokedAt, nowUtc)
                            .SetProperty(item => item.RevocationReason, "rotated")
                            .SetProperty(item => item.ReplacedByCredentialId, replacementCredentialId)
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                if (consumedRows == 0)
                {
                    RegistrationRecoveryCredential? existing = await _db.RegistrationRecoveryCredentials
                        .AsNoTracking()
                        .FirstOrDefaultAsync(item => item.CredentialHash == credentialHash, cancellationToken);

                    if (existing is null)
                    {
                        await tx.CommitAsync(cancellationToken);
                        return new RegistrationRecoveryRotationResult
                        {
                            Status = RegistrationRecoveryRotationStatus.Invalid
                        };
                    }

                    if (existing.ConsumedAt is not null || existing.ReplacedByCredentialId is not null)
                    {
                        await RevokeRegistrationOnReuseRelationalAsync(
                            existing.FamilyId,
                            existing.DevicePairingId,
                            nowUtc,
                            cancellationToken);

                        await tx.CommitAsync(cancellationToken);
                        return new RegistrationRecoveryRotationResult
                        {
                            Status = RegistrationRecoveryRotationStatus.ReuseDetected,
                            DevicePairingId = existing.DevicePairingId,
                            CustomerId = existing.CustomerId,
                            ProductId = existing.ProductId,
                            DeviceId = existing.DeviceId
                        };
                    }

                    await tx.CommitAsync(cancellationToken);
                    return new RegistrationRecoveryRotationResult
                    {
                        Status = ClassifyUnconsumedFailure(existing),
                        DevicePairingId = existing.DevicePairingId,
                        CustomerId = existing.CustomerId,
                        ProductId = existing.ProductId,
                        DeviceId = existing.DeviceId
                    };
                }

                RegistrationRecoveryCredential consumed = await _db.RegistrationRecoveryCredentials
                    .AsNoTracking()
                    .SingleAsync(item => item.CredentialHash == credentialHash, cancellationToken);

                DevicePairing? pairing = await _db.DevicePairings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        item => item.Id == consumed.DevicePairingId
                            && item.CustomerId == consumed.CustomerId
                            && item.DeviceId == consumed.DeviceId,
                        cancellationToken);

                bool pairingValid = pairing is not null
                    && pairing.PairedAt is not null
                    && !(pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > nowUtc));

                if (!pairingValid)
                {
                    await tx.RollbackAsync(cancellationToken);
                    return new RegistrationRecoveryRotationResult
                    {
                        Status = RegistrationRecoveryRotationStatus.Revoked,
                        DevicePairingId = consumed.DevicePairingId,
                        CustomerId = consumed.CustomerId,
                        ProductId = consumed.ProductId,
                        DeviceId = consumed.DeviceId
                    };
                }

                DateTimeOffset newExpiresAt = nowUtc.Add(inactivityLifetime);
                RegistrationRecoveryCredential replacement = new()
                {
                    Id = replacementCredentialId,
                    DevicePairingId = consumed.DevicePairingId,
                    CustomerId = consumed.CustomerId,
                    ProductId = consumed.ProductId,
                    DeviceId = consumed.DeviceId,
                    FamilyId = consumed.FamilyId,
                    CredentialHash = replacementCredentialHash,
                    CreatedAt = nowUtc,
                    LastUsedAt = nowUtc,
                    ExpiresAt = newExpiresAt
                };

                _db.RegistrationRecoveryCredentials.Add(replacement);
                await _db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.Rotated,
                    DevicePairingId = consumed.DevicePairingId,
                    CustomerId = consumed.CustomerId,
                    ProductId = consumed.ProductId,
                    DeviceId = consumed.DeviceId,
                    Credential = new IssuedRegistrationRecoveryCredential
                    {
                        CredentialId = replacementCredentialId,
                        FamilyId = consumed.FamilyId,
                        RawToken = string.Empty,
                        ExpiresAt = newExpiresAt
                    }
                };
            });
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            RegistrationRecoveryCredential? existing = await _db.RegistrationRecoveryCredentials
                .FirstOrDefaultAsync(item => item.CredentialHash == credentialHash, cancellationToken);

            if (existing is null)
            {
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.Invalid
                };
            }

            if (existing.ConsumedAt is not null || existing.ReplacedByCredentialId is not null)
            {
                await RevokeRegistrationOnReuseInMemoryAsync(
                    existing.FamilyId,
                    existing.DevicePairingId,
                    nowUtc,
                    cancellationToken);

                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.ReuseDetected,
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            if (existing.RevokedAt is not null || existing.ExpiresAt <= nowUtc)
            {
                return new RegistrationRecoveryRotationResult
                {
                    Status = ClassifyUnconsumedFailure(existing),
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            DevicePairing? pairing = await _db.DevicePairings
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.Id == existing.DevicePairingId
                        && item.CustomerId == existing.CustomerId
                        && item.DeviceId == existing.DeviceId,
                    cancellationToken);

            bool pairingValid = pairing is not null
                && pairing.PairedAt is not null
                && !(pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > nowUtc));

            if (!pairingValid)
            {
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.Revoked,
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            DateTimeOffset newExpiresAt = nowUtc.Add(inactivityLifetime);
            existing.ConsumedAt = nowUtc;
            existing.RevokedAt = nowUtc;
            existing.RevocationReason = "rotated";
            existing.ReplacedByCredentialId = replacementCredentialId;
            existing.ConcurrencyVersion++;

            _db.RegistrationRecoveryCredentials.Add(new RegistrationRecoveryCredential
            {
                Id = replacementCredentialId,
                DevicePairingId = existing.DevicePairingId,
                CustomerId = existing.CustomerId,
                ProductId = existing.ProductId,
                DeviceId = existing.DeviceId,
                FamilyId = existing.FamilyId,
                CredentialHash = replacementCredentialHash,
                CreatedAt = nowUtc,
                LastUsedAt = nowUtc,
                ExpiresAt = newExpiresAt
            });

            await _db.SaveChangesAsync(cancellationToken);

            return new RegistrationRecoveryRotationResult
            {
                Status = RegistrationRecoveryRotationStatus.Rotated,
                DevicePairingId = existing.DevicePairingId,
                CustomerId = existing.CustomerId,
                ProductId = existing.ProductId,
                DeviceId = existing.DeviceId,
                Credential = new IssuedRegistrationRecoveryCredential
                {
                    CredentialId = replacementCredentialId,
                    FamilyId = existing.FamilyId,
                    RawToken = string.Empty,
                    ExpiresAt = newExpiresAt
                }
            };
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<RegistrationRecoveryRotationResult> RecoverDeviceSessionByHashAsync(
        string credentialHash,
        Guid expectedCustomerId,
        Guid expectedDeviceId,
        DateTimeOffset nowUtc,
        TimeSpan recoveryInactivityLifetime,
        TimeSpan deviceRefreshInactivityLifetime,
        Guid replacementCredentialId,
        string replacementCredentialHash,
        Guid newDeviceSessionId,
        Guid newRefreshTokenId,
        string newRefreshTokenHash,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            return await RecoverDeviceSessionRelationalAsync(
                credentialHash,
                expectedCustomerId,
                expectedDeviceId,
                nowUtc,
                recoveryInactivityLifetime,
                deviceRefreshInactivityLifetime,
                replacementCredentialId,
                replacementCredentialHash,
                newDeviceSessionId,
                newRefreshTokenId,
                newRefreshTokenHash,
                cancellationToken);
        }

        return await RecoverDeviceSessionInMemoryAsync(
            credentialHash,
            expectedCustomerId,
            expectedDeviceId,
            nowUtc,
            recoveryInactivityLifetime,
            deviceRefreshInactivityLifetime,
            replacementCredentialId,
            replacementCredentialHash,
            newDeviceSessionId,
            newRefreshTokenId,
            newRefreshTokenHash,
            cancellationToken);
    }

    private async Task<RegistrationRecoveryRotationResult> RecoverDeviceSessionRelationalAsync(
        string credentialHash,
        Guid expectedCustomerId,
        Guid expectedDeviceId,
        DateTimeOffset nowUtc,
        TimeSpan recoveryInactivityLifetime,
        TimeSpan deviceRefreshInactivityLifetime,
        Guid replacementCredentialId,
        string replacementCredentialHash,
        Guid newDeviceSessionId,
        Guid newRefreshTokenId,
        string newRefreshTokenHash,
        CancellationToken cancellationToken)
    {
        IExecutionStrategy strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction tx = await _db.Database.BeginTransactionAsync(cancellationToken);

            RegistrationRecoveryCredential? candidate = await _db.RegistrationRecoveryCredentials
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.CredentialHash == credentialHash, cancellationToken);

            if (candidate is null)
            {
                await tx.CommitAsync(cancellationToken);
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.Invalid,
                    CustomerId = expectedCustomerId,
                    DeviceId = expectedDeviceId
                };
            }

            await AcquireRegistrationLockAsync(candidate.DevicePairingId, cancellationToken);

            int consumedRows = await _db.RegistrationRecoveryCredentials
                .Where(item => item.Id == candidate.Id
                    && item.ConsumedAt == null
                    && item.RevokedAt == null
                    && item.ExpiresAt > nowUtc)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.ConsumedAt, nowUtc)
                        .SetProperty(item => item.RevokedAt, nowUtc)
                        .SetProperty(item => item.RevocationReason, "rotated")
                        .SetProperty(item => item.ReplacedByCredentialId, replacementCredentialId)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);

            if (consumedRows == 0)
            {
                RegistrationRecoveryCredential? existing = await _db.RegistrationRecoveryCredentials
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item => item.CredentialHash == credentialHash, cancellationToken);

                if (existing is null)
                {
                    await tx.CommitAsync(cancellationToken);
                    return new RegistrationRecoveryRotationResult
                    {
                        Status = RegistrationRecoveryRotationStatus.Invalid,
                        CustomerId = expectedCustomerId,
                        DeviceId = expectedDeviceId
                    };
                }

                if (existing.ConsumedAt is not null || existing.ReplacedByCredentialId is not null)
                {
                    await RevokeRegistrationOnReuseRelationalAsync(
                        existing.FamilyId,
                        existing.DevicePairingId,
                        nowUtc,
                        cancellationToken);

                    await tx.CommitAsync(cancellationToken);
                    return new RegistrationRecoveryRotationResult
                    {
                        Status = RegistrationRecoveryRotationStatus.ReuseDetected,
                        DevicePairingId = existing.DevicePairingId,
                        CustomerId = existing.CustomerId,
                        ProductId = existing.ProductId,
                        DeviceId = existing.DeviceId
                    };
                }

                await tx.CommitAsync(cancellationToken);
                return new RegistrationRecoveryRotationResult
                {
                    Status = ClassifyUnconsumedFailure(existing),
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            RegistrationRecoveryCredential consumed = await _db.RegistrationRecoveryCredentials
                .AsNoTracking()
                .SingleAsync(item => item.CredentialHash == credentialHash, cancellationToken);

            if (consumed.CustomerId != expectedCustomerId || consumed.DeviceId != expectedDeviceId)
            {
                await tx.RollbackAsync(cancellationToken);
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.BindingMismatch,
                    DevicePairingId = consumed.DevicePairingId,
                    CustomerId = expectedCustomerId,
                    ProductId = consumed.ProductId,
                    DeviceId = expectedDeviceId
                };
            }

            DevicePairing? pairing = await _db.DevicePairings
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == consumed.DevicePairingId, cancellationToken);

            if (pairing is null ||
                pairing.PairedAt is null ||
                pairing.CustomerId != expectedCustomerId ||
                pairing.DeviceId != expectedDeviceId ||
                !string.Equals(pairing.ProductId, consumed.ProductId, StringComparison.Ordinal))
            {
                await tx.RollbackAsync(cancellationToken);
                await _db.RegistrationRecoveryCredentials
                    .Where(item => item.DevicePairingId == consumed.DevicePairingId && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, nowUtc)
                            .SetProperty(item => item.RevocationReason, "device_not_paired")
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.DeviceNotPaired,
                    DevicePairingId = consumed.DevicePairingId,
                    CustomerId = consumed.CustomerId,
                    ProductId = consumed.ProductId,
                    DeviceId = consumed.DeviceId
                };
            }

            if (pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > nowUtc))
            {
                await tx.RollbackAsync(cancellationToken);
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.DeviceLocked,
                    DevicePairingId = consumed.DevicePairingId,
                    CustomerId = consumed.CustomerId,
                    ProductId = consumed.ProductId,
                    DeviceId = consumed.DeviceId
                };
            }

            List<DeviceSession> sessions = await _db.DeviceSessions
                .AsNoTracking()
                .Where(item => item.DevicePairingId == consumed.DevicePairingId)
                .OrderByDescending(item => item.CreatedAt)
                .ToListAsync(cancellationToken);

            if (sessions.Any(item => item.RevokedAt == null && item.ExpiresAt > nowUtc))
            {
                await tx.RollbackAsync(cancellationToken);
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.SessionNotExpired,
                    DevicePairingId = consumed.DevicePairingId,
                    CustomerId = consumed.CustomerId,
                    ProductId = consumed.ProductId,
                    DeviceId = consumed.DeviceId
                };
            }

            DeviceSession? latestSession = sessions.FirstOrDefault();
            bool eligibleExpiredSession = latestSession is not null
                && latestSession.RevokedAt is null
                && latestSession.ExpiresAt <= nowUtc;

            if (!eligibleExpiredSession)
            {
                await tx.RollbackAsync(cancellationToken);
                await _db.RegistrationRecoveryCredentials
                    .Where(item => item.DevicePairingId == consumed.DevicePairingId && item.RevokedAt == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.RevokedAt, nowUtc)
                            .SetProperty(item => item.RevocationReason, "session_revoked")
                            .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                        cancellationToken);

                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.SessionIntentionallyRevoked,
                    DevicePairingId = consumed.DevicePairingId,
                    CustomerId = consumed.CustomerId,
                    ProductId = consumed.ProductId,
                    DeviceId = consumed.DeviceId
                };
            }

            await _db.SessionRefreshTokens
                .Where(item => item.DevicePairingId == consumed.DevicePairingId && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, nowUtc)
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);

            await _db.DeviceSessions
                .Where(item => item.DevicePairingId == consumed.DevicePairingId && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, nowUtc)
                        .SetProperty(item => item.RevocationReason, "superseded_by_recovery")
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);

            DateTimeOffset recoveryExpiresAt = nowUtc.Add(recoveryInactivityLifetime);
            DateTimeOffset deviceRefreshExpiresAt = nowUtc.Add(deviceRefreshInactivityLifetime);

            _db.RegistrationRecoveryCredentials.Add(new RegistrationRecoveryCredential
            {
                Id = replacementCredentialId,
                DevicePairingId = consumed.DevicePairingId,
                CustomerId = consumed.CustomerId,
                ProductId = consumed.ProductId,
                DeviceId = consumed.DeviceId,
                FamilyId = consumed.FamilyId,
                CredentialHash = replacementCredentialHash,
                CreatedAt = nowUtc,
                LastUsedAt = nowUtc,
                ExpiresAt = recoveryExpiresAt
            });

            _db.DeviceSessions.Add(new DeviceSession
            {
                Id = newDeviceSessionId,
                DevicePairingId = consumed.DevicePairingId,
                CustomerId = consumed.CustomerId,
                ProductId = consumed.ProductId,
                DeviceId = consumed.DeviceId,
                CreatedAt = nowUtc,
                LastActivityAt = nowUtc,
                ExpiresAt = deviceRefreshExpiresAt
            });

            _db.SessionRefreshTokens.Add(new SessionRefreshToken
            {
                Id = newRefreshTokenId,
                TokenKind = AuthTokenKinds.DeviceRefresh,
                SessionId = newDeviceSessionId,
                DeviceSessionId = newDeviceSessionId,
                DevicePairingId = consumed.DevicePairingId,
                CustomerId = consumed.CustomerId,
                ProductId = consumed.ProductId,
                DeviceId = consumed.DeviceId,
                TokenHash = newRefreshTokenHash,
                CreatedAt = nowUtc,
                ExpiresAt = deviceRefreshExpiresAt
            });

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            return new RegistrationRecoveryRotationResult
            {
                Status = RegistrationRecoveryRotationStatus.Rotated,
                DevicePairingId = consumed.DevicePairingId,
                CustomerId = consumed.CustomerId,
                ProductId = consumed.ProductId,
                DeviceId = consumed.DeviceId,
                Credential = new IssuedRegistrationRecoveryCredential
                {
                    CredentialId = replacementCredentialId,
                    FamilyId = consumed.FamilyId,
                    RawToken = string.Empty,
                    ExpiresAt = recoveryExpiresAt
                }
            };
        });
    }

    private async Task<RegistrationRecoveryRotationResult> RecoverDeviceSessionInMemoryAsync(
        string credentialHash,
        Guid expectedCustomerId,
        Guid expectedDeviceId,
        DateTimeOffset nowUtc,
        TimeSpan recoveryInactivityLifetime,
        TimeSpan deviceRefreshInactivityLifetime,
        Guid replacementCredentialId,
        string replacementCredentialHash,
        Guid newDeviceSessionId,
        Guid newRefreshTokenId,
        string newRefreshTokenHash,
        CancellationToken cancellationToken)
    {
        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            RegistrationRecoveryCredential? existing = await _db.RegistrationRecoveryCredentials
                .FirstOrDefaultAsync(item => item.CredentialHash == credentialHash, cancellationToken);

            if (existing is null)
            {
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.Invalid,
                    CustomerId = expectedCustomerId,
                    DeviceId = expectedDeviceId
                };
            }

            if (existing.ConsumedAt is not null || existing.ReplacedByCredentialId is not null)
            {
                await RevokeRegistrationOnReuseInMemoryAsync(
                    existing.FamilyId,
                    existing.DevicePairingId,
                    nowUtc,
                    cancellationToken);

                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.ReuseDetected,
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            if (existing.RevokedAt is not null || existing.ExpiresAt <= nowUtc)
            {
                return new RegistrationRecoveryRotationResult
                {
                    Status = ClassifyUnconsumedFailure(existing),
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            if (existing.CustomerId != expectedCustomerId || existing.DeviceId != expectedDeviceId)
            {
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.BindingMismatch,
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = expectedCustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = expectedDeviceId
                };
            }

            DevicePairing? pairing = await _db.DevicePairings
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == existing.DevicePairingId, cancellationToken);

            if (pairing is null ||
                pairing.PairedAt is null ||
                pairing.CustomerId != expectedCustomerId ||
                pairing.DeviceId != expectedDeviceId ||
                !string.Equals(pairing.ProductId, existing.ProductId, StringComparison.Ordinal))
            {
                existing.RevokedAt = nowUtc;
                existing.RevocationReason = "device_not_paired";
                existing.ConcurrencyVersion++;
                await _db.SaveChangesAsync(cancellationToken);

                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.DeviceNotPaired,
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            if (pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > nowUtc))
            {
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.DeviceLocked,
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            List<DeviceSession> sessions = await _db.DeviceSessions
                .Where(item => item.DevicePairingId == existing.DevicePairingId)
                .OrderByDescending(item => item.CreatedAt)
                .ToListAsync(cancellationToken);

            if (sessions.Any(item => item.RevokedAt == null && item.ExpiresAt > nowUtc))
            {
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.SessionNotExpired,
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            DeviceSession? latestSession = sessions.FirstOrDefault();
            bool eligibleExpiredSession = latestSession is not null
                && latestSession.RevokedAt is null
                && latestSession.ExpiresAt <= nowUtc;

            if (!eligibleExpiredSession)
            {
                existing.RevokedAt = nowUtc;
                existing.RevocationReason = "session_revoked";
                existing.ConcurrencyVersion++;
                await _db.SaveChangesAsync(cancellationToken);

                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.SessionIntentionallyRevoked,
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            foreach (DeviceSession expiredSession in sessions.Where(item => item.RevokedAt == null))
            {
                expiredSession.RevokedAt = nowUtc;
                expiredSession.RevocationReason = "superseded_by_recovery";
                expiredSession.ConcurrencyVersion++;
            }

            List<SessionRefreshToken> unrevokedTokens = await _db.SessionRefreshTokens
                .Where(item => item.DevicePairingId == existing.DevicePairingId && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (SessionRefreshToken token in unrevokedTokens)
            {
                token.RevokedAt = nowUtc;
                token.ConcurrencyVersion++;
            }

            DateTimeOffset recoveryExpiresAt = nowUtc.Add(recoveryInactivityLifetime);
            DateTimeOffset deviceRefreshExpiresAt = nowUtc.Add(deviceRefreshInactivityLifetime);

            existing.ConsumedAt = nowUtc;
            existing.RevokedAt = nowUtc;
            existing.RevocationReason = "rotated";
            existing.ReplacedByCredentialId = replacementCredentialId;
            existing.ConcurrencyVersion++;

            _db.RegistrationRecoveryCredentials.Add(new RegistrationRecoveryCredential
            {
                Id = replacementCredentialId,
                DevicePairingId = existing.DevicePairingId,
                CustomerId = existing.CustomerId,
                ProductId = existing.ProductId,
                DeviceId = existing.DeviceId,
                FamilyId = existing.FamilyId,
                CredentialHash = replacementCredentialHash,
                CreatedAt = nowUtc,
                LastUsedAt = nowUtc,
                ExpiresAt = recoveryExpiresAt
            });

            _db.DeviceSessions.Add(new DeviceSession
            {
                Id = newDeviceSessionId,
                DevicePairingId = existing.DevicePairingId,
                CustomerId = existing.CustomerId,
                ProductId = existing.ProductId,
                DeviceId = existing.DeviceId,
                CreatedAt = nowUtc,
                LastActivityAt = nowUtc,
                ExpiresAt = deviceRefreshExpiresAt
            });

            _db.SessionRefreshTokens.Add(new SessionRefreshToken
            {
                Id = newRefreshTokenId,
                TokenKind = AuthTokenKinds.DeviceRefresh,
                SessionId = newDeviceSessionId,
                DeviceSessionId = newDeviceSessionId,
                DevicePairingId = existing.DevicePairingId,
                CustomerId = existing.CustomerId,
                ProductId = existing.ProductId,
                DeviceId = existing.DeviceId,
                TokenHash = newRefreshTokenHash,
                CreatedAt = nowUtc,
                ExpiresAt = deviceRefreshExpiresAt
            });

            await _db.SaveChangesAsync(cancellationToken);

            return new RegistrationRecoveryRotationResult
            {
                Status = RegistrationRecoveryRotationStatus.Rotated,
                DevicePairingId = existing.DevicePairingId,
                CustomerId = existing.CustomerId,
                ProductId = existing.ProductId,
                DeviceId = existing.DeviceId,
                Credential = new IssuedRegistrationRecoveryCredential
                {
                    CredentialId = replacementCredentialId,
                    FamilyId = existing.FamilyId,
                    RawToken = string.Empty,
                    ExpiresAt = recoveryExpiresAt
                }
            };
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    private async Task RevokeRegistrationOnReuseRelationalAsync(
        Guid familyId,
        Guid devicePairingId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        bool isCurrentActiveFamily = await _db.RegistrationRecoveryCredentials
            .AnyAsync(
                item => item.DevicePairingId == devicePairingId
                    && item.FamilyId == familyId
                    && item.RevokedAt == null,
                cancellationToken);

        if (!isCurrentActiveFamily)
        {
            await _db.RegistrationRecoveryCredentials
                .Where(item => item.FamilyId == familyId && item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.RevokedAt, nowUtc)
                        .SetProperty(item => item.RevocationReason, "recovery_reuse_detected")
                        .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                    cancellationToken);
            return;
        }

        await _db.DeviceSessions
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, nowUtc)
                    .SetProperty(item => item.RevocationReason, "recovery_reuse_detected")
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        await _db.ProviderSessions
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, nowUtc)
                    .SetProperty(item => item.RevocationReason, "recovery_reuse_detected")
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        await _db.SessionRefreshTokens
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, nowUtc)
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);

        await _db.RegistrationRecoveryCredentials
            .Where(item => (item.FamilyId == familyId || item.DevicePairingId == devicePairingId)
                && item.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.RevokedAt, nowUtc)
                    .SetProperty(item => item.RevocationReason, "recovery_reuse_detected")
                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
                cancellationToken);
    }

    private Task AcquireRegistrationLockAsync(Guid devicePairingId, CancellationToken cancellationToken) =>
        _db.DevicePairings
            .Where(item => item.Id == devicePairingId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.UpdatedAt, item => item.UpdatedAt),
                cancellationToken);

    private async Task RevokeRegistrationOnReuseInMemoryAsync(
        Guid familyId,
        Guid devicePairingId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        bool isCurrentActiveFamily = await _db.RegistrationRecoveryCredentials
            .AnyAsync(
                item => item.DevicePairingId == devicePairingId
                    && item.FamilyId == familyId
                    && item.RevokedAt == null,
                cancellationToken);

        if (!isCurrentActiveFamily)
        {
            List<RegistrationRecoveryCredential> staleFamily = await _db.RegistrationRecoveryCredentials
                .Where(item => item.FamilyId == familyId && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (RegistrationRecoveryCredential member in staleFamily)
            {
                member.RevokedAt = nowUtc;
                member.RevocationReason = "recovery_reuse_detected";
                member.ConcurrencyVersion++;
            }

            if (staleFamily.Count > 0)
                await _db.SaveChangesAsync(cancellationToken);

            return;
        }

        bool changed = false;

        List<RegistrationRecoveryCredential> family = await _db.RegistrationRecoveryCredentials
            .Where(item => (item.FamilyId == familyId || item.DevicePairingId == devicePairingId)
                && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (RegistrationRecoveryCredential member in family)
        {
            member.RevokedAt = nowUtc;
            member.RevocationReason = "recovery_reuse_detected";
            member.ConcurrencyVersion++;
            changed = true;
        }

        List<DeviceSession> deviceSessions = await _db.DeviceSessions
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (DeviceSession session in deviceSessions)
        {
            session.RevokedAt = nowUtc;
            session.RevocationReason = "recovery_reuse_detected";
            session.ConcurrencyVersion++;
            changed = true;
        }

        List<SessionRefreshToken> refreshTokens = await _db.SessionRefreshTokens
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (SessionRefreshToken token in refreshTokens)
        {
            token.RevokedAt = nowUtc;
            token.ConcurrencyVersion++;
            changed = true;
        }

        List<ProviderSession> providerSessions = await _db.ProviderSessions
            .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (ProviderSession providerSession in providerSessions)
        {
            providerSession.RevokedAt = nowUtc;
            providerSession.RevocationReason = "recovery_reuse_detected";
            providerSession.ConcurrencyVersion++;
            changed = true;
        }

        if (changed)
            await _db.SaveChangesAsync(cancellationToken);
    }

    private static RegistrationRecoveryRotationStatus ClassifyUnconsumedFailure(
        RegistrationRecoveryCredential existing)
    {
        if (existing.RevokedAt is null)
            return RegistrationRecoveryRotationStatus.Expired;

        return existing.RevocationReason is "logout"
            or "session_revoked"
            or "refresh_reuse_detected"
            or "device_binding_mismatch"
            ? RegistrationRecoveryRotationStatus.SessionIntentionallyRevoked
            : RegistrationRecoveryRotationStatus.Revoked;
    }

    private static RegistrationRecoveryCredential ToEntity(RegistrationRecoveryCredentialRecord record) =>
        new()
        {
            Id = record.Id,
            DevicePairingId = record.DevicePairingId,
            CustomerId = record.CustomerId,
            ProductId = record.ProductId,
            DeviceId = record.DeviceId,
            FamilyId = record.FamilyId,
            CredentialHash = record.CredentialHash,
            CreatedAt = record.CreatedAt,
            LastUsedAt = record.LastUsedAt,
            ExpiresAt = record.ExpiresAt,
            ConsumedAt = record.ConsumedAt,
            RevokedAt = record.RevokedAt,
            RevocationReason = record.RevocationReason,
            ReplacedByCredentialId = record.ReplacedByCredentialId
        };
}
