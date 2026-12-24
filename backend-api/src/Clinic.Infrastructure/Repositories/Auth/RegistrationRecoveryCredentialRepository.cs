using Clinic.Application.Security.Pairing;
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
                        await _db.RegistrationRecoveryCredentials
                            .Where(item => (item.FamilyId == existing.FamilyId
                                    || item.DevicePairingId == existing.DevicePairingId)
                                && item.RevokedAt == null)
                            .ExecuteUpdateAsync(
                                setters => setters
                                    .SetProperty(item => item.RevokedAt, nowUtc)
                                    .SetProperty(item => item.RevocationReason, "recovery_reuse_detected")
                                    .SetProperty(item => item.ConcurrencyVersion, item => item.ConcurrencyVersion + 1),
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
                        Status = existing.RevokedAt is not null
                            ? RegistrationRecoveryRotationStatus.Revoked
                            : RegistrationRecoveryRotationStatus.Expired,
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
                List<RegistrationRecoveryCredential> family = await _db.RegistrationRecoveryCredentials
                    .Where(item => (item.FamilyId == existing.FamilyId
                            || item.DevicePairingId == existing.DevicePairingId)
                        && item.RevokedAt == null)
                    .ToListAsync(cancellationToken);

                foreach (RegistrationRecoveryCredential member in family)
                {
                    member.RevokedAt = nowUtc;
                    member.RevocationReason = "recovery_reuse_detected";
                    member.ConcurrencyVersion++;
                }

                if (family.Count > 0)
                    await _db.SaveChangesAsync(cancellationToken);

                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.ReuseDetected,
                    DevicePairingId = existing.DevicePairingId,
                    CustomerId = existing.CustomerId,
                    ProductId = existing.ProductId,
                    DeviceId = existing.DeviceId
                };
            }

            if (existing.RevokedAt is not null)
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

            if (existing.ExpiresAt <= nowUtc)
            {
                return new RegistrationRecoveryRotationResult
                {
                    Status = RegistrationRecoveryRotationStatus.Expired,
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

    public async Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            return await _db.RegistrationRecoveryCredentials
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
            List<RegistrationRecoveryCredential> credentials = await _db.RegistrationRecoveryCredentials
                .Where(item => item.DevicePairingId == devicePairingId && item.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (RegistrationRecoveryCredential item in credentials)
            {
                item.RevokedAt = revokedAt;
                item.RevocationReason = reason;
                item.ConcurrencyVersion++;
            }

            if (credentials.Count > 0)
                await _db.SaveChangesAsync(cancellationToken);

            return credentials.Count;
        }
        finally
        {
            InMemoryGate.Release();
        }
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
