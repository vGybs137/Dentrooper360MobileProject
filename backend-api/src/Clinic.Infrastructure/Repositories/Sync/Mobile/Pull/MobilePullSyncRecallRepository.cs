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

public sealed class MobilePullSyncRecallRepository(ClinicDbContext db)
    : IMobilePullSyncTableRepository<MobilePullRecallRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullRecallRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<Recall> rows = await _db.Recalls
            .AsNoTracking()
            .Where(recall =>
                recall.CustomerId == context.CustomerId &&
                recall.LastModifiedAt > context.LastPulledSince)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullRecallRecord>> changes = new(rows.Count);

        foreach (Recall recall in rows)
        {
            if (MobilePullProviderPanelRules.ShouldEmitScopeExitDelete(context, recall.ProviderId))
            {
                changes.Add(new MobilePullTableChange<MobilePullRecallRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    recall.Id));
                continue;
            }

            if (!MobilePullProviderPanelRules.BelongsToProvider(context, recall.ProviderId))
                continue;

            SyncEntityOperation operation = MobilePullChangeClassifier.Classify(recall, context.LastPulledSince);

            if (operation == SyncEntityOperation.Deleted)
            {
                changes.Add(new MobilePullTableChange<MobilePullRecallRecord>(
                    operation,
                    null,
                    recall.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullRecallRecord>(
                operation,
                Map(recall),
                null));
        }

        return changes;
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullRecallRecord>>> LoadAllAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        IQueryable<Recall> query = _db.Recalls
            .AsNoTracking()
            .Where(recall => recall.CustomerId == context.CustomerId);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(recall => recall.ProviderId == context.ProviderId);

        List<Recall> rows = await query.ToListAsync(cancellationToken);
        return BuildFullSyncChanges(rows);
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullRecallRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken)
    {
        if (columns.Count == 0)
            return [];

        IQueryable<Recall> query = _db.Recalls
            .AsNoTracking()
            .Where(recall =>
                recall.CustomerId == context.CustomerId &&
                recall.DeletedAt == null);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(recall => recall.ProviderId == context.ProviderId);

        List<Recall> rows = await query.ToListAsync(cancellationToken);

        List<MobilePullTableChange<MobilePullRecallRecord>> changes = [];

        foreach (Recall recall in rows)
        {
            if (!MobilePullMigrationColumnMatchers.MatchesAny(recall, columns))
                continue;

            changes.Add(new MobilePullTableChange<MobilePullRecallRecord>(
                SyncEntityOperation.Updated,
                Map(recall),
                null));
        }

        return changes;
    }

    private static List<MobilePullTableChange<MobilePullRecallRecord>> BuildFullSyncChanges(
        IReadOnlyList<Recall> rows)
    {
        List<MobilePullTableChange<MobilePullRecallRecord>> changes = new(rows.Count);

        foreach (Recall recall in rows)
        {
            if (recall.DeletedAt is not null)
            {
                changes.Add(new MobilePullTableChange<MobilePullRecallRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    recall.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullRecallRecord>(
                SyncEntityOperation.Updated,
                Map(recall),
                null));
        }

        return changes;
    }

    private static MobilePullRecallRecord Map(Recall recall) =>
        new()
        {
            Id = recall.Id,
            ProviderId = recall.ProviderId,
            PatientId = recall.PatientId,
            AppointmentId = recall.AppointmentId,
            ServiceCode = recall.ServiceCode,
            ServiceNameEn = recall.ServiceNameEn,
            ServiceNameAr = recall.ServiceNameAr,
            ServiceNameFr = recall.ServiceNameFr,
            Interval = recall.Interval,
            ReminderInterval = recall.ReminderInterval,
            Date = recall.Date,
            DueDate = recall.DueDate,
            Note = recall.Note,
            IsActive = recall.IsActive
        };
}
