using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Mobile.Pull.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Pull;

public sealed class MobilePullSyncLocationRepository(ClinicDbContext db)
    : IMobilePullSyncTableRepository<MobilePullLocationRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullLocationRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<Location> rows = await _db.Locations
            .AsNoTracking()
            .Where(location =>
                location.CustomerId == context.CustomerId &&
                location.LastModifiedAt > context.LastPulledSince)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullLocationRecord>> changes = new(rows.Count);

        foreach (Location location in rows)
        {
            SyncEntityOperation operation = MobilePullChangeClassifier.Classify(location, context.LastPulledSince);

            if (operation == SyncEntityOperation.Deleted)
            {
                changes.Add(new MobilePullTableChange<MobilePullLocationRecord>(
                    operation,
                    null,
                    location.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullLocationRecord>(
                operation,
                Map(location),
                null));
        }

        return changes;
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullLocationRecord>>> LoadAllAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<Location> rows = await _db.Locations
            .AsNoTracking()
            .Where(location => location.CustomerId == context.CustomerId)
            .ToListAsync(cancellationToken);

        return BuildFullSyncChanges(rows);
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullLocationRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken)
    {
        if (columns.Count == 0)
            return [];

        List<Location> rows = await _db.Locations
            .AsNoTracking()
            .Where(location =>
                location.CustomerId == context.CustomerId &&
                location.DeletedAt == null)
            .ToListAsync(cancellationToken);

        List<MobilePullTableChange<MobilePullLocationRecord>> changes = [];

        foreach (Location location in rows)
        {
            if (!MobilePullMigrationColumnMatchers.MatchesAny(location, columns))
                continue;

            changes.Add(new MobilePullTableChange<MobilePullLocationRecord>(
                SyncEntityOperation.Updated,
                Map(location),
                null));
        }

        return changes;
    }

    private static List<MobilePullTableChange<MobilePullLocationRecord>> BuildFullSyncChanges(
        IReadOnlyList<Location> rows)
    {
        List<MobilePullTableChange<MobilePullLocationRecord>> changes = new(rows.Count);

        foreach (Location location in rows)
        {
            if (location.DeletedAt is not null)
            {
                changes.Add(new MobilePullTableChange<MobilePullLocationRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    location.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullLocationRecord>(
                SyncEntityOperation.Updated,
                Map(location),
                null));
        }

        return changes;
    }

    private static MobilePullLocationRecord Map(Location location) =>
        new()
        {
            Id = location.Id,
            NameEn = location.NameEn,
            NameAr = location.NameAr,
            NameFr = location.NameFr
        };
}
