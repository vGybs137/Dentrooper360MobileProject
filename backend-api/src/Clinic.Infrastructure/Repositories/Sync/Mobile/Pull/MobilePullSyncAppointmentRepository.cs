using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Helpers;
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
            if (MobilePullProviderPanelRules.ShouldEmitScopeExitDelete(context, appointment.ProviderId))
            {
                changes.Add(new MobilePullTableChange<MobilePullAppointmentRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    appointment.Id.ToString()));
                continue;
            }

            if (!MobilePullProviderPanelRules.BelongsToProvider(context, appointment.ProviderId))
                continue;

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

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullAppointmentRecord>>> LoadAllAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        IQueryable<Appointment> query = _db.Appointments
            .AsNoTracking()
            .Where(appointment => appointment.CustomerId == context.CustomerId);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(appointment => appointment.ProviderId == context.ProviderId);

        List<Appointment> rows = await query.ToListAsync(cancellationToken);
        return BuildFullSyncChanges(rows);
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullAppointmentRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken)
    {
        if (columns.Count == 0)
            return [];

        IQueryable<Appointment> query = _db.Appointments
            .AsNoTracking()
            .Where(appointment =>
                appointment.CustomerId == context.CustomerId &&
                appointment.DeletedAt == null);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(appointment => appointment.ProviderId == context.ProviderId);

        List<Appointment> rows = await query.ToListAsync(cancellationToken);
        List<MobilePullTableChange<MobilePullAppointmentRecord>> changes = [];

        foreach (Appointment appointment in rows)
        {
            if (!MobilePullMigrationColumnMatchers.MatchesAny(appointment, columns))
                continue;

            changes.Add(new MobilePullTableChange<MobilePullAppointmentRecord>(
                SyncEntityOperation.Updated,
                Map(appointment),
                null));
        }

        return changes;
    }

    private static List<MobilePullTableChange<MobilePullAppointmentRecord>> BuildFullSyncChanges(
        IReadOnlyList<Appointment> rows)
    {
        List<MobilePullTableChange<MobilePullAppointmentRecord>> changes = new(rows.Count);

        foreach (Appointment appointment in rows)
        {
            if (appointment.DeletedAt is not null)
            {
                changes.Add(new MobilePullTableChange<MobilePullAppointmentRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    appointment.Id.ToString()));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullAppointmentRecord>(
                SyncEntityOperation.Updated,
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
