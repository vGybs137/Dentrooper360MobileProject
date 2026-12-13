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

public sealed class MobilePullSyncProviderWorkingHoursRepository(ClinicDbContext db)
    : IMobilePullSyncTableRepository<MobilePullProviderWorkingHoursRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullProviderWorkingHoursRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<ProviderWorkingHours> rows = await _db.ProviderWorkingHours
            .AsNoTracking()
            .Where(item =>
                item.CustomerId == context.CustomerId &&
                item.LastModifiedAt > context.LastPulledSince)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullProviderWorkingHoursRecord>> changes = new(rows.Count);

        foreach (ProviderWorkingHours item in rows)
        {
            if (MobilePullProviderPanelRules.ShouldEmitScopeExitDelete(context, item.ProviderId))
            {
                changes.Add(new MobilePullTableChange<MobilePullProviderWorkingHoursRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    item.Id));
                continue;
            }

            if (!MobilePullProviderPanelRules.BelongsToProvider(context, item.ProviderId))
                continue;

            SyncEntityOperation operation = MobilePullChangeClassifier.Classify(item, context.LastPulledSince);

            if (operation == SyncEntityOperation.Deleted)
            {
                changes.Add(new MobilePullTableChange<MobilePullProviderWorkingHoursRecord>(
                    operation,
                    null,
                    item.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullProviderWorkingHoursRecord>(
                operation,
                Map(item),
                null));
        }

        return changes;
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullProviderWorkingHoursRecord>>> LoadAllAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        IQueryable<ProviderWorkingHours> query = _db.ProviderWorkingHours
            .AsNoTracking()
            .Where(item => item.CustomerId == context.CustomerId);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(item => item.ProviderId == context.ProviderId);

        List<ProviderWorkingHours> rows = await query.ToListAsync(cancellationToken);
        return BuildFullSyncChanges(rows);
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullProviderWorkingHoursRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken)
    {
        if (columns.Count == 0)
            return [];

        IQueryable<ProviderWorkingHours> query = _db.ProviderWorkingHours
            .AsNoTracking()
            .Where(item =>
                item.CustomerId == context.CustomerId &&
                item.DeletedAt == null);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(item => item.ProviderId == context.ProviderId);

        List<ProviderWorkingHours> rows = await query.ToListAsync(cancellationToken);

        List<MobilePullTableChange<MobilePullProviderWorkingHoursRecord>> changes = [];

        foreach (ProviderWorkingHours item in rows)
        {
            if (!MobilePullMigrationColumnMatchers.MatchesAny(item, columns))
                continue;

            changes.Add(new MobilePullTableChange<MobilePullProviderWorkingHoursRecord>(
                SyncEntityOperation.Updated,
                Map(item),
                null));
        }

        return changes;
    }

    private static List<MobilePullTableChange<MobilePullProviderWorkingHoursRecord>> BuildFullSyncChanges(
        IReadOnlyList<ProviderWorkingHours> rows)
    {
        List<MobilePullTableChange<MobilePullProviderWorkingHoursRecord>> changes = new(rows.Count);

        foreach (ProviderWorkingHours item in rows)
        {
            if (item.DeletedAt is not null)
            {
                changes.Add(new MobilePullTableChange<MobilePullProviderWorkingHoursRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    item.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullProviderWorkingHoursRecord>(
                SyncEntityOperation.Updated,
                Map(item),
                null));
        }

        return changes;
    }

    private static MobilePullProviderWorkingHoursRecord Map(ProviderWorkingHours item) =>
        new()
        {
            Id = item.Id,
            ProviderId = item.ProviderId,
            DayOfWeek = item.DayOfWeek,
            StartHour = item.StartHour,
            EndHour = item.EndHour
        };
}
