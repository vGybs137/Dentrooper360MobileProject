using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Pull;

public sealed class MobilePullSyncServiceRepository(ClinicDbContext db)
    : IMobilePullSyncTableRepository<MobilePullServiceRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullServiceRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<Service> rows = await _db.Services
            .AsNoTracking()
            .Include(service => service.Status)
            .Where(service =>
                service.CustomerId == context.CustomerId &&
                service.LastModifiedAt > context.LastPulledSince)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullServiceRecord>> changes = new(rows.Count);

        foreach (Service service in rows)
        {
            if (MobilePullProviderPanelRules.ShouldEmitScopeExitDelete(context, service.ProviderId))
            {
                changes.Add(new MobilePullTableChange<MobilePullServiceRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    service.Id));
                continue;
            }

            if (!MobilePullProviderPanelRules.BelongsToProvider(context, service.ProviderId))
                continue;

            SyncEntityOperation operation = MobilePullChangeClassifier.Classify(service, context.LastPulledSince);

            if (operation == SyncEntityOperation.Deleted)
            {
                changes.Add(new MobilePullTableChange<MobilePullServiceRecord>(
                    operation,
                    null,
                    service.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullServiceRecord>(
                operation,
                Map(service),
                null));
        }

        return changes;
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullServiceRecord>>> LoadAllAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        IQueryable<Service> query = _db.Services
            .AsNoTracking()
            .Include(service => service.Status)
            .Where(service => service.CustomerId == context.CustomerId);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(service => service.ProviderId == context.ProviderId);

        List<Service> rows = await query.ToListAsync(cancellationToken);
        return BuildFullSyncChanges(rows);
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullServiceRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken)
    {
        if (columns.Count == 0)
            return [];

        IQueryable<Service> query = _db.Services
            .AsNoTracking()
            .Include(service => service.Status)
            .Where(service =>
                service.CustomerId == context.CustomerId &&
                service.DeletedAt == null);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(service => service.ProviderId == context.ProviderId);

        List<Service> rows = await query.ToListAsync(cancellationToken);

        List<MobilePullTableChange<MobilePullServiceRecord>> changes = [];

        foreach (Service service in rows)
        {
            if (!MobilePullMigrationColumnMatchers.MatchesAny(service, columns))
                continue;

            changes.Add(new MobilePullTableChange<MobilePullServiceRecord>(
                SyncEntityOperation.Updated,
                Map(service),
                null));
        }

        return changes;
    }

    private static List<MobilePullTableChange<MobilePullServiceRecord>> BuildFullSyncChanges(
        IReadOnlyList<Service> rows)
    {
        List<MobilePullTableChange<MobilePullServiceRecord>> changes = new(rows.Count);

        foreach (Service service in rows)
        {
            if (service.DeletedAt is not null)
            {
                changes.Add(new MobilePullTableChange<MobilePullServiceRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    service.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullServiceRecord>(
                SyncEntityOperation.Updated,
                Map(service),
                null));
        }

        return changes;
    }

    private static MobilePullServiceRecord Map(Service service) =>
        new()
        {
            Id = service.Id,
            ProviderId = service.ProviderId,
            PatientId = service.PatientId,
            Status = service.Status.NameEn,
            Code = service.Code,
            NameEn = service.NameEn,
            NameAr = service.NameAr,
            NameFr = service.NameFr,
            Date = service.Date,
            Note = service.Note,
            Fee = service.Fee,
            Color = ColorHelper.ToHex(service.Color),
            StatusColor = ColorHelper.ToHex(service.Status.Color),
            PostedDate = service.PostedDate,
            IsPosted = service.IsPosted
        };
}
