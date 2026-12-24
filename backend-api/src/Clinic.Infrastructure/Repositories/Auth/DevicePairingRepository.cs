using Clinic.Application.Security.Pairing;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class DevicePairingRepository(ClinicDbContext db) : IDevicePairingRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<DevicePairingRecord?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        DevicePairing? pairing = await _db.DevicePairings
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return pairing is null ? null : Map(pairing);
    }

    public async Task<IReadOnlyList<DevicePairingRecord>> ListByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        List<DevicePairing> pairings = await _db.DevicePairings
            .AsNoTracking()
            .Where(item => item.DeviceId == deviceId)
            .ToListAsync(cancellationToken);

        return pairings.Select(Map).ToList();
    }

    public async Task<DevicePairingRecord?> GetByDeviceAndCustomerAsync(
        Guid deviceId,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        DevicePairing? pairing = await _db.DevicePairings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.DeviceId == deviceId && item.CustomerId == customerId,
                cancellationToken);

        return pairing is null ? null : Map(pairing);
    }

    public async Task<DevicePairingRecord?> GetByApiKeyHashAsync(
        string apiKeyHash,
        CancellationToken cancellationToken)
    {
        DevicePairing? pairing = await _db.DevicePairings
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.ApiKeyHash == apiKeyHash, cancellationToken);

        return pairing is null ? null : Map(pairing);
    }

    public async Task<DevicePairingRecord?> GetByRegistrationKeyHashAsync(
        string registrationKeyHash,
        CancellationToken cancellationToken)
    {
        DevicePairing? pairing = await _db.DevicePairings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.RegistrationKeyHash == registrationKeyHash,
                cancellationToken);

        return pairing is null ? null : Map(pairing);
    }

    public async Task<DevicePairingRecord?> GetByApiKeyHashAndCustomerAsync(
        string apiKeyHash,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        DevicePairing? pairing = await _db.DevicePairings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.ApiKeyHash == apiKeyHash && item.CustomerId == customerId,
                cancellationToken);

        return pairing is null ? null : Map(pairing);
    }

    public Task<int> CountSuccessfulByCustomerAsync(
        Guid customerId,
        Guid? excludeDeviceId,
        CancellationToken cancellationToken)
    {
        IQueryable<DevicePairing> query = _db.DevicePairings
            .AsNoTracking()
            .Where(item => item.CustomerId == customerId);

        if (excludeDeviceId is { } deviceId)
            query = query.Where(item => item.DeviceId != deviceId);

        return query.CountAsync(cancellationToken);
    }

    public Task<int> CountSuccessfulCustomersByDeviceAsync(
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        return _db.DevicePairings
            .AsNoTracking()
            .Where(item => item.DeviceId == deviceId && item.CustomerId != null)
            .Select(item => item.CustomerId!.Value)
            .Distinct()
            .CountAsync(cancellationToken);
    }

    public async Task<DevicePairingRecord> RecordFailureAsync(
        DevicePairingRecord pairing,
        DateTimeOffset failedAt,
        CancellationToken cancellationToken)
    {
        List<DevicePairing> deviceRows = await _db.DevicePairings
            .Where(item => item.DeviceId == pairing.DeviceId)
            .ToListAsync(cancellationToken);

        DevicePairing entity = deviceRows.FirstOrDefault(item => item.CustomerId is null)
            ?? deviceRows.FirstOrDefault()
            ?? CreateUnpaired(pairing, failedAt);

        // A failed (anonymous) attempt only counts against a paired registration; it must never
        // replace that registration's product, key hashes or device metadata.
        if (entity.CustomerId is null)
            ApplyMetadata(entity, pairing);
        entity.UpdatedAt = failedAt;
        entity.ConcurrencyVersion++;

        if (entity.IsLocked && entity.LockedUntil is { } lockedUntil && lockedUntil <= failedAt)
        {
            foreach (DevicePairing row in deviceRows)
            {
                row.IsLocked = false;
                row.LockedUntil = null;
                row.FailedAttempts = 0;
                row.ConcurrencyVersion++;
            }

            entity.IsLocked = false;
            entity.LockedUntil = null;
            entity.FailedAttempts = 0;
        }

        entity.FailedAttempts++;

        if (entity.FailedAttempts >= DevicePairingDefaults.MaxFailedAttempts)
        {
            entity.IsLocked = true;
            entity.LockedUntil = failedAt.Add(DevicePairingDefaults.LockoutDuration);

            foreach (DevicePairing row in deviceRows.Where(item => item.Id != entity.Id))
            {
                row.IsLocked = true;
                row.LockedUntil = entity.LockedUntil;
                row.UpdatedAt = failedAt;
                row.ConcurrencyVersion++;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    public async Task<DevicePairingRecord> UpsertSuccessAsync(
        DevicePairingRecord pairing,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken)
    {
        DevicePairing? entity = null;

        if (pairing.CustomerId is { } customerId)
        {
            entity = await _db.DevicePairings
                .FirstOrDefaultAsync(
                    item => item.DeviceId == pairing.DeviceId && item.CustomerId == customerId,
                    cancellationToken);

            entity ??= await _db.DevicePairings
                .FirstOrDefaultAsync(
                    item => item.DeviceId == pairing.DeviceId && item.CustomerId == null,
                    cancellationToken);
        }

        entity ??= CreateUnpaired(pairing, succeededAt);

        ApplyMetadata(entity, pairing);
        entity.CustomerId = pairing.CustomerId;
        entity.FailedAttempts = 0;
        entity.IsLocked = false;
        entity.LockedUntil = null;
        entity.PairedAt ??= succeededAt;
        entity.UpdatedAt = succeededAt;
        entity.ConcurrencyVersion++;

        List<DevicePairing> otherRows = await _db.DevicePairings
            .Where(item => item.DeviceId == pairing.DeviceId && item.Id != entity.Id)
            .ToListAsync(cancellationToken);

        foreach (DevicePairing row in otherRows)
        {
            row.IsLocked = false;
            row.LockedUntil = null;
            row.FailedAttempts = 0;
            row.UpdatedAt = succeededAt;
            row.ConcurrencyVersion++;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    public async Task<bool> RemoveByDeviceAndCustomerAsync(
        Guid deviceId,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        DevicePairing? entity = await _db.DevicePairings
            .FirstOrDefaultAsync(
                item => item.DeviceId == deviceId && item.CustomerId == customerId,
                cancellationToken);

        if (entity is null)
            return false;

        if (!_db.Database.IsRelational())
        {
            List<SessionRefreshToken> tokens = await _db.SessionRefreshTokens
                .Where(t => t.DevicePairingId == entity.Id)
                .ToListAsync(cancellationToken);
            _db.SessionRefreshTokens.RemoveRange(tokens);

            List<DeviceSession> deviceSessions = await _db.DeviceSessions
                .Where(s => s.DevicePairingId == entity.Id)
                .ToListAsync(cancellationToken);
            _db.DeviceSessions.RemoveRange(deviceSessions);

            List<ProviderSession> providerSessions = await _db.ProviderSessions
                .Where(s => s.DevicePairingId == entity.Id)
                .ToListAsync(cancellationToken);
            _db.ProviderSessions.RemoveRange(providerSessions);

            List<RegistrationRecoveryCredential> recoveryCredentials = await _db.RegistrationRecoveryCredentials
                .Where(c => c.DevicePairingId == entity.Id)
                .ToListAsync(cancellationToken);
            _db.RegistrationRecoveryCredentials.RemoveRange(recoveryCredentials);
        }

        _db.DevicePairings.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private DevicePairing CreateUnpaired(DevicePairingRecord pairing, DateTimeOffset now)
    {
        DevicePairing entity = new()
        {
            Id = pairing.Id == Guid.Empty ? Guid.NewGuid() : pairing.Id,
            CustomerId = null,
            DeviceId = pairing.DeviceId,
            ProductId = pairing.ProductId,
            FailedAttempts = 0,
            IsLocked = false,
            UpdatedAt = now
        };

        _db.DevicePairings.Add(entity);
        return entity;
    }

    private static void ApplyMetadata(DevicePairing entity, DevicePairingRecord pairing)
    {
        entity.ProductId = pairing.ProductId;
        entity.DeviceName = pairing.DeviceName;
        entity.Platform = pairing.Platform;
        entity.Version = pairing.Version;
        entity.ApiKeyHash = pairing.ApiKeyHash;
        entity.RegistrationKeyHash = pairing.RegistrationKeyHash;
    }

    private static DevicePairingRecord Map(DevicePairing pairing) =>
        new()
        {
            Id = pairing.Id,
            CustomerId = pairing.CustomerId,
            ProductId = pairing.ProductId,
            DeviceId = pairing.DeviceId,
            DeviceName = pairing.DeviceName,
            Platform = pairing.Platform,
            Version = pairing.Version,
            ApiKeyHash = pairing.ApiKeyHash,
            RegistrationKeyHash = pairing.RegistrationKeyHash,
            PairedAt = pairing.PairedAt,
            UpdatedAt = pairing.UpdatedAt,
            FailedAttempts = pairing.FailedAttempts,
            IsLocked = pairing.IsLocked,
            LockedUntil = pairing.LockedUntil
        };
}
