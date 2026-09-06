using Clinic.Application.Auth;
using Clinic.Application.Auth.Abstractions;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class DevicePairingRepository(ClinicDbContext db) : IDevicePairingRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<DevicePairingRecord?> GetByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        DevicePairing? pairing = await _db.DevicePairings
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.DeviceId == deviceId, cancellationToken);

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

    public async Task<DevicePairingRecord> RecordFailureAsync(
        DevicePairingRecord pairing,
        DateTimeOffset failedAt,
        CancellationToken cancellationToken)
    {
        DevicePairing entity = await GetTrackedByDeviceIdAsync(pairing.DeviceId, cancellationToken)
            ?? CreateUnpaired(pairing, failedAt);

        ApplyMetadata(entity, pairing);
        entity.UpdatedAt = failedAt;

        if (entity.IsLocked && entity.LockedUntil is { } lockedUntil && lockedUntil <= failedAt)
        {
            entity.IsLocked = false;
            entity.LockedUntil = null;
            entity.FailedAttempts = 0;
        }

        entity.FailedAttempts++;

        if (entity.FailedAttempts >= DevicePairingDefaults.MaxFailedAttempts)
        {
            entity.IsLocked = true;
            entity.LockedUntil = failedAt.Add(DevicePairingDefaults.LockoutDuration);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    public async Task<DevicePairingRecord> UpsertSuccessAsync(
        DevicePairingRecord pairing,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken)
    {
        DevicePairing entity = await GetTrackedByDeviceIdAsync(pairing.DeviceId, cancellationToken)
            ?? CreateUnpaired(pairing, succeededAt);

        ApplyMetadata(entity, pairing);
        entity.CustomerId = pairing.CustomerId;
        entity.FailedAttempts = 0;
        entity.IsLocked = false;
        entity.LockedUntil = null;
        entity.PairedAt ??= succeededAt;
        entity.UpdatedAt = succeededAt;

        await _db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    private async Task<DevicePairing?> GetTrackedByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        return await _db.DevicePairings
            .FirstOrDefaultAsync(item => item.DeviceId == deviceId, cancellationToken);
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
            PairedAt = pairing.PairedAt,
            UpdatedAt = pairing.UpdatedAt,
            FailedAttempts = pairing.FailedAttempts,
            IsLocked = pairing.IsLocked,
            LockedUntil = pairing.LockedUntil
        };
}
