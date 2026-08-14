using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Core.Ack.Abstraction;
using Clinic.Sync.Core.Pull.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Ack;

public sealed class CoreAckOutboxRepository(ClinicDbContext db) : ICoreAckOutboxRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<CorePullOutboxItem>> LoadBatchAsync(
        Guid customerId,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        List<MobileSyncOutbox> rows = await _db.MobileSyncOutbox
            .Where(item =>
                item.CustomerId == customerId &&
                item.BatchId == batchId &&
                item.Status == SyncOperationStatus.Processing)
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new CorePullOutboxItem
        {
            Id = row.Id,
            EntityType = row.EntityType,
            EntityId = row.EntityId,
            Operation = row.Operation,
            BatchId = row.BatchId
        })];
    }

    public async Task MarkAsync(
        Guid outboxId,
        SyncOperationStatus status,
        DateTimeOffset timestamp,
        string? errorCode,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        MobileSyncOutbox? row = await _db.MobileSyncOutbox.FirstOrDefaultAsync(
            item => item.Id == outboxId,
            cancellationToken);

        if (row is null)
            return;

        row.Status = status;
        row.ProcessedAt = timestamp;
        row.ErrorCode = errorCode;
        row.ErrorMessage = errorMessage;
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class CoreAckLiveEntityRepository(ClinicDbContext db) : ICoreAckLiveEntityRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<bool> SetCoreIdAsync(
        Guid customerId,
        SyncEntityType entityType,
        Guid mobileId,
        string coreId,
        DateTimeOffset lastSyncedAt,
        CancellationToken cancellationToken)
    {
        switch (entityType)
        {
            case SyncEntityType.Person:
                Person? person = await _db.Persons.FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == mobileId,
                    cancellationToken);
                if (person is null)
                    return false;
                person.CoreId = coreId;
                person.LastSyncedAt = lastSyncedAt;
                await _db.SaveChangesAsync(cancellationToken);
                return true;
            case SyncEntityType.Patient:
                Patient? patient = await _db.Patients.FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == mobileId,
                    cancellationToken);
                if (patient is null)
                    return false;
                patient.CoreId = coreId;
                patient.LastSyncedAt = lastSyncedAt;
                await _db.SaveChangesAsync(cancellationToken);
                return true;
            case SyncEntityType.Appointment:
                Appointment? appointment = await _db.Appointments.FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == mobileId,
                    cancellationToken);
                if (appointment is null)
                    return false;
                appointment.CoreId = coreId;
                appointment.LastSyncedAt = lastSyncedAt;
                await _db.SaveChangesAsync(cancellationToken);
                return true;
            default:
                return false;
        }
    }

    public async Task<bool> StampLastSyncedAtAsync(
        Guid customerId,
        SyncEntityType entityType,
        Guid mobileId,
        DateTimeOffset lastSyncedAt,
        CancellationToken cancellationToken)
    {
        switch (entityType)
        {
            case SyncEntityType.Person:
                Person? person = await _db.Persons.FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == mobileId,
                    cancellationToken);
                if (person is null)
                    return false;
                person.LastSyncedAt = lastSyncedAt;
                await _db.SaveChangesAsync(cancellationToken);
                return true;
            case SyncEntityType.Patient:
                Patient? patient = await _db.Patients.FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == mobileId,
                    cancellationToken);
                if (patient is null)
                    return false;
                patient.LastSyncedAt = lastSyncedAt;
                await _db.SaveChangesAsync(cancellationToken);
                return true;
            case SyncEntityType.Appointment:
                Appointment? appointment = await _db.Appointments.FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == mobileId,
                    cancellationToken);
                if (appointment is null)
                    return false;
                appointment.LastSyncedAt = lastSyncedAt;
                await _db.SaveChangesAsync(cancellationToken);
                return true;
            default:
                return false;
        }
    }
}
