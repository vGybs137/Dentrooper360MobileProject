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
    private readonly Dictionary<Guid, MobileSyncOutbox> _batchRows = [];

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

        _batchRows.Clear();
        foreach (MobileSyncOutbox row in rows)
            _batchRows[row.Id] = row;

        return [.. rows.Select(row => new CorePullOutboxItem
        {
            Id = row.Id,
            EntityType = row.EntityType,
            EntityId = row.EntityId,
            Operation = row.Operation,
            BatchId = row.BatchId
        })];
    }

    public void Mark(
        Guid outboxId,
        SyncOperationStatus status,
        DateTimeOffset timestamp,
        string? errorCode,
        string? errorMessage)
    {
        if (!_batchRows.TryGetValue(outboxId, out MobileSyncOutbox? row))
            return;

        row.Status = status;
        row.ProcessedAt = timestamp;
        row.ErrorCode = errorCode;
        row.ErrorMessage = errorMessage;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class CoreAckLiveEntityRepository(ClinicDbContext db) : ICoreAckLiveEntityRepository
{
    private readonly ClinicDbContext _db = db;
    private readonly Dictionary<Guid, Person> _persons = [];
    private readonly Dictionary<Guid, Patient> _patients = [];
    private readonly Dictionary<Guid, Appointment> _appointments = [];

    public async Task PrefetchAsync(
        Guid customerId,
        IReadOnlyList<CorePullOutboxItem> items,
        CancellationToken cancellationToken)
    {
        Guid[] personIds = IdsFor(items, SyncEntityType.Person);
        Guid[] patientIds = IdsFor(items, SyncEntityType.Patient);
        Guid[] appointmentIds = IdsFor(items, SyncEntityType.Appointment);

        _persons.Clear();
        _patients.Clear();
        _appointments.Clear();

        if (personIds.Length > 0)
        {
            List<Person> people = await _db.Persons
                .Where(item => item.CustomerId == customerId && personIds.Contains(item.Id))
                .ToListAsync(cancellationToken);
            foreach (Person person in people)
                _persons[person.Id] = person;
        }

        if (patientIds.Length > 0)
        {
            List<Patient> patients = await _db.Patients
                .Where(item => item.CustomerId == customerId && patientIds.Contains(item.Id))
                .ToListAsync(cancellationToken);
            foreach (Patient patient in patients)
                _patients[patient.Id] = patient;
        }

        if (appointmentIds.Length > 0)
        {
            List<Appointment> appointments = await _db.Appointments
                .Where(item => item.CustomerId == customerId && appointmentIds.Contains(item.Id))
                .ToListAsync(cancellationToken);
            foreach (Appointment appointment in appointments)
                _appointments[appointment.Id] = appointment;
        }
    }

    public bool SetCoreId(
        SyncEntityType entityType,
        Guid mobileId,
        string coreId,
        DateTimeOffset lastSyncedAt)
    {
        switch (entityType)
        {
            case SyncEntityType.Person:
                if (!_persons.TryGetValue(mobileId, out Person? person))
                    return false;
                person.CoreId = coreId;
                person.LastSyncedAt = lastSyncedAt;
                return true;
            case SyncEntityType.Patient:
                if (!_patients.TryGetValue(mobileId, out Patient? patient))
                    return false;
                patient.CoreId = coreId;
                patient.LastSyncedAt = lastSyncedAt;
                return true;
            case SyncEntityType.Appointment:
                if (!_appointments.TryGetValue(mobileId, out Appointment? appointment))
                    return false;
                appointment.CoreId = coreId;
                appointment.LastSyncedAt = lastSyncedAt;
                return true;
            default:
                return false;
        }
    }

    public bool StampLastSyncedAt(
        SyncEntityType entityType,
        Guid mobileId,
        DateTimeOffset lastSyncedAt)
    {
        switch (entityType)
        {
            case SyncEntityType.Person:
                if (!_persons.TryGetValue(mobileId, out Person? person))
                    return false;
                person.LastSyncedAt = lastSyncedAt;
                return true;
            case SyncEntityType.Patient:
                if (!_patients.TryGetValue(mobileId, out Patient? patient))
                    return false;
                patient.LastSyncedAt = lastSyncedAt;
                return true;
            case SyncEntityType.Appointment:
                if (!_appointments.TryGetValue(mobileId, out Appointment? appointment))
                    return false;
                appointment.LastSyncedAt = lastSyncedAt;
                return true;
            default:
                return false;
        }
    }

    private static Guid[] IdsFor(IReadOnlyList<CorePullOutboxItem> items, SyncEntityType entityType)
    {
        return [.. items
            .Where(item => item.EntityType == entityType)
            .Select(item => Guid.TryParse(item.EntityId, out Guid id) ? id : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()];
    }
}
