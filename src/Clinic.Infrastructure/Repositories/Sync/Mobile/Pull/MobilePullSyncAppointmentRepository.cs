using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Mobile.Pull.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Pull;

public sealed class MobilePullSyncAppointmentRepository(ClinicDbContext db)
    : IMobilePullSyncTableRepository<MobilePullAppointmentRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullAppointmentRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<Appointment> rows = await _db.Appointments
            .AsNoTracking()
            .Where(appointment =>
                appointment.CustomerId == context.CustomerId &&
                appointment.LastModifiedAt > context.LastPulledSince)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullAppointmentRecord>> changes = new(rows.Count);

        foreach (Appointment appointment in rows)
        {
            SyncEntityOperation operation = MobilePullChangeClassifier.Classify(appointment, context.LastPulledSince);

            if (operation == SyncEntityOperation.Deleted)
            {
                changes.Add(new MobilePullTableChange<MobilePullAppointmentRecord>(
                    operation,
                    null,
                    appointment.Id.ToString()));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullAppointmentRecord>(
                operation,
                Map(appointment),
                null));
        }

        return changes;
    }

    private static MobilePullAppointmentRecord Map(Appointment appointment) =>
        new()
        {
            Id = appointment.Id,
            ProviderId = appointment.ProviderId,
            PatientId = appointment.PatientId,
            TypeId = appointment.TypeId,
            LocationId = appointment.LocationId,
            Subject = appointment.Subject,
            Status = appointment.Status,
            Description = appointment.Description,
            StartTime = appointment.StartTime,
            EndTime = appointment.EndTime
        };
}
