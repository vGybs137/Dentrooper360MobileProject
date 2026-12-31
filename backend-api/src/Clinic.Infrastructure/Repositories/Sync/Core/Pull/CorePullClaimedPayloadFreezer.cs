using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Core.Pull.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Pull;

internal sealed class CorePullClaimedPayloadFreezer(ClinicDbContext db)
{
    private readonly ClinicDbContext _db = db;

    public async Task FreezeAsync(
        Guid customerId,
        IReadOnlyList<MobileSyncOutbox> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
            return;

        Guid[] personIds = Ids(rows, SyncEntityType.Person);
        Guid[] patientIds = Ids(rows, SyncEntityType.Patient);
        Guid[] appointmentIds = Ids(rows, SyncEntityType.Appointment);

        Dictionary<Guid, Person> people = personIds.Length == 0
            ? []
            : await _db.Persons
                .AsNoTracking()
                .Where(person => person.CustomerId == customerId && personIds.Contains(person.Id))
                .ToDictionaryAsync(person => person.Id, cancellationToken);

        Dictionary<Guid, Patient> patients = patientIds.Length == 0
            ? []
            : await _db.Patients
                .AsNoTracking()
                .Where(patient => patient.CustomerId == customerId && patientIds.Contains(patient.Id))
                .ToDictionaryAsync(patient => patient.Id, cancellationToken);

        Dictionary<Guid, Appointment> appointments = appointmentIds.Length == 0
            ? []
            : await _db.Appointments
                .AsNoTracking()
                .Where(appointment => appointment.CustomerId == customerId && appointmentIds.Contains(appointment.Id))
                .ToDictionaryAsync(appointment => appointment.Id, cancellationToken);

        foreach (MobileSyncOutbox row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.ClaimedPayload))
                continue;

            CorePullOutboxItem item = ToItem(row);
            if (!CorePullPayloadMapper.HasTrustedAttribution(item) ||
                !Guid.TryParse(row.EntityId, out Guid entityId))
            {
                continue;
            }

            row.ClaimedPayload = row.EntityType switch
            {
                SyncEntityType.Person when people.TryGetValue(entityId, out Person? person) =>
                    CorePullPayloadMapper.Serialize(CorePullPayloadMapper.MapPerson(person, item)),
                SyncEntityType.Patient when patients.TryGetValue(entityId, out Patient? patient) =>
                    CorePullPayloadMapper.Serialize(CorePullPayloadMapper.MapPatient(patient, item)),
                SyncEntityType.Appointment when appointments.TryGetValue(entityId, out Appointment? appointment) =>
                    CorePullPayloadMapper.Serialize(CorePullPayloadMapper.MapAppointment(appointment, item)),
                _ => row.ClaimedPayload
            };
        }
    }

    internal static CorePullOutboxItem ToItem(MobileSyncOutbox row) =>
        new()
        {
            Id = row.Id,
            EntityType = row.EntityType,
            EntityId = row.EntityId,
            Operation = row.Operation,
            BatchId = row.BatchId,
            OperatorId = row.OperatorId,
            OperatorCoreId = row.OperatorCoreId,
            BranchId = row.BranchId,
            OperatorSessionId = row.OperatorSessionId,
            ClaimedPayload = row.ClaimedPayload
        };

    private static Guid[] Ids(IReadOnlyList<MobileSyncOutbox> rows, SyncEntityType entityType) =>
        [.. rows
            .Where(row => row.EntityType == entityType)
            .Select(row => Guid.TryParse(row.EntityId, out Guid id) ? id : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()];
}
