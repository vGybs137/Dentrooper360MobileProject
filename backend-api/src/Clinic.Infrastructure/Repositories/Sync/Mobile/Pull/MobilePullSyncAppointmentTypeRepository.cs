using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Pull.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Pull;

public sealed class MobilePullSyncAppointmentTypeRepository(ClinicDbContext db)
    : IMobilePullSyncTableRepository<MobilePullAppointmentTypeRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullAppointmentTypeRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<AppointmentType> rows = await _db.AppointmentTypes
            .AsNoTracking()
            .Where(type =>
                type.CustomerId == context.CustomerId &&
                type.LastModifiedAt > context.LastPulledSince)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullAppointmentTypeRecord>> changes = new(rows.Count);

        foreach (AppointmentType type in rows)
        {
            SyncEntityOperation operation = MobilePullChangeClassifier.Classify(type, context.LastPulledSince);

            if (operation == SyncEntityOperation.Deleted)
            {
                changes.Add(new MobilePullTableChange<MobilePullAppointmentTypeRecord>(
                    operation,
                    null,
                    type.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullAppointmentTypeRecord>(
                operation,
                Map(type),
                null));
        }

        return changes;
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullAppointmentTypeRecord>>> LoadAllAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<AppointmentType> rows = await _db.AppointmentTypes
            .AsNoTracking()
            .Where(type => type.CustomerId == context.CustomerId)
            .ToListAsync(cancellationToken);

        return BuildFullSyncChanges(rows);
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullAppointmentTypeRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken)
    {
        if (columns.Count == 0)
            return [];

        List<AppointmentType> rows = await _db.AppointmentTypes
            .AsNoTracking()
            .Where(type =>
                type.CustomerId == context.CustomerId &&
                type.DeletedAt == null)
            .ToListAsync(cancellationToken);

        List<MobilePullTableChange<MobilePullAppointmentTypeRecord>> changes = [];

        foreach (AppointmentType type in rows)
        {
            if (!MobilePullMigrationColumnMatchers.MatchesAny(type, columns))
                continue;

            changes.Add(new MobilePullTableChange<MobilePullAppointmentTypeRecord>(
                SyncEntityOperation.Updated,
                Map(type),
                null));
        }

        return changes;
    }

    private static List<MobilePullTableChange<MobilePullAppointmentTypeRecord>> BuildFullSyncChanges(
        IReadOnlyList<AppointmentType> rows)
    {
        List<MobilePullTableChange<MobilePullAppointmentTypeRecord>> changes = new(rows.Count);

        foreach (AppointmentType type in rows)
        {
            if (type.DeletedAt is not null)
            {
                changes.Add(new MobilePullTableChange<MobilePullAppointmentTypeRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    type.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullAppointmentTypeRecord>(
                SyncEntityOperation.Updated,
                Map(type),
                null));
        }

        return changes;
    }

    private static MobilePullAppointmentTypeRecord Map(AppointmentType type) =>
        new()
        {
            Id = type.Id,
            NameEn = type.NameEn,
            NameAr = type.NameAr,
            NameFr = type.NameFr,
            Color = ColorHelper.ToHex(type.Color)
        };
}
