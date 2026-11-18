using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.ProviderWorkingHours;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncProviderWorkingHoursRepository(ClinicDbContext db)
    : ICorePushSyncTableRepository<CorePushProviderWorkingHoursSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        CorePushSyncContext context,
        List<CorePushProviderWorkingHoursSyncEntity> syncEntities,
        CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        string[] providerIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.ProviderId));

        var workingHoursBySyncId = await CorePushLookups.LoadByStringId(
            _db.ProviderWorkingHours,
            context.CustomerId,
            syncIds,
            cancellationToken);
        Dictionary<string, ProviderWorkingHours> workingHoursByProviderDay =
            await LoadByProviderDayAsync(context, providerIds, cancellationToken);

        HashSet<string> validProviderIds = await CorePushLookups.LoadValidStringIds(
            _db.Providers,
            context.CustomerId,
            providerIds,
            cancellationToken);

        foreach (CorePushProviderWorkingHoursSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted)
            {
                if (string.IsNullOrWhiteSpace(entity.ProviderId) ||
                    !validProviderIds.Contains(entity.ProviderId))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_PROVIDER_WORKING_HOURS_PROVIDER_NOT_FOUND",
                        Message =
                            $"Provider working hours with id '{entity.Id}' references provider_id '{entity.ProviderId}' that does not exist."
                    });
                    continue;
                }

                if (!workingHoursBySyncId.ContainsKey(entity.Id) &&
                    workingHoursByProviderDay.TryGetValue(ProviderDayKey(entity.ProviderId, entity.DayOfWeek), out ProviderWorkingHours? sameDay))
                {
                    workingHoursBySyncId[entity.Id] = sameDay;
                }
            }

            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                workingHoursBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                workingHours => _db.Add(workingHours),
                "Provider working hours");

            if (entity.Operation != SyncEntityOperation.Deleted &&
                workingHoursBySyncId.TryGetValue(entity.Id, out ProviderWorkingHours? stored))
            {
                workingHoursByProviderDay[ProviderDayKey(stored.ProviderId, stored.DayOfWeek)] = stored;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushProviderWorkingHoursSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        string[] providerIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.ProviderId));

        var workingHoursBySyncId = await CorePushLookups.LoadByStringId(
            _db.ProviderWorkingHours,
            context.CustomerId,
            syncIds,
            cancellationToken);
        Dictionary<string, ProviderWorkingHours> workingHoursByProviderDay =
            await LoadByProviderDayAsync(context, providerIds, cancellationToken);

        HashSet<string> validProviderIds = await CorePushLookups.LoadValidStringIds(
            _db.Providers,
            context.CustomerId,
            providerIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<ProviderWorkingHours> rows = new(syncEntities.Count);
        HashSet<ProviderWorkingHours> queued = new(ReferenceEqualityComparer.Instance);

        foreach (CorePushProviderWorkingHoursSyncEntity entity in syncEntities)
        {
            if (entity.Operation == SyncEntityOperation.Deleted)
                continue;

            if (string.IsNullOrWhiteSpace(entity.ProviderId) ||
                !validProviderIds.Contains(entity.ProviderId))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_PROVIDER_WORKING_HOURS_PROVIDER_NOT_FOUND",
                    Message =
                        $"Provider working hours with id '{entity.Id}' references provider_id '{entity.ProviderId}' that does not exist."
                });
                continue;
            }

            if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string? coreId) || coreId is null)
                continue;

            if (!workingHoursBySyncId.TryGetValue(entity.Id, out ProviderWorkingHours? existing))
                workingHoursByProviderDay.TryGetValue(ProviderDayKey(entity.ProviderId, entity.DayOfWeek), out existing);

            if (existing is not null)
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                workingHoursBySyncId[entity.Id] = existing;
                workingHoursByProviderDay[ProviderDayKey(existing.ProviderId, existing.DayOfWeek)] = existing;
                if (queued.Add(existing))
                    rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            ProviderWorkingHours created = Create(context, entity, coreId);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            queued.Add(created);
            workingHoursBySyncId[entity.Id] = created;
            workingHoursByProviderDay[ProviderDayKey(created.ProviderId, created.DayOfWeek)] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "provider_working_hours",
            CoreFirstSyncBulkColumns.ProviderWorkingHours,
            rows,
            workingHours =>
            [
                workingHours.Id,
                workingHours.CoreId,
                workingHours.CustomerId,
                workingHours.ProviderId,
                workingHours.DayOfWeek,
                workingHours.StartHour,
                workingHours.EndHour,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    workingHours.CreatedByProviderId,
                    workingHours.UpdatedByProviderId,
                    workingHours.DeletedByProviderId,
                    workingHours.CreatedAt,
                    workingHours.UpdatedAt,
                    workingHours.DeletedAt,
                    workingHours.LastSyncedAt,
                    workingHours.LastModifiedAt)
            ],
            cancellationToken);
    }

    private static ProviderWorkingHours Create(
        CorePushSyncContext context,
        CorePushProviderWorkingHoursSyncEntity entity,
        string coreId)
    {
        return new ProviderWorkingHours
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CoreId = coreId,
            ProviderId = entity.ProviderId!,
            DayOfWeek = entity.DayOfWeek,
            StartHour = entity.StartHour,
            EndHour = entity.EndHour,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(
        ProviderWorkingHours workingHours,
        CorePushProviderWorkingHoursSyncEntity entity,
        CorePushSyncContext context,
        bool isUpdate)
    {
        workingHours.ProviderId = entity.ProviderId!;
        workingHours.DayOfWeek = entity.DayOfWeek;
        workingHours.StartHour = entity.StartHour;
        workingHours.EndHour = entity.EndHour;
        if (CoreSyncIdHelper.TryGetCoreId(entity.Id, out string? coreId) && coreId is not null)
            workingHours.CoreId = coreId;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(workingHours, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(workingHours);
    }

    private async Task<Dictionary<string, ProviderWorkingHours>> LoadByProviderDayAsync(
        CorePushSyncContext context,
        string[] providerIds,
        CancellationToken cancellationToken)
    {
        Dictionary<string, ProviderWorkingHours> byProviderDay = new(StringComparer.OrdinalIgnoreCase);
        if (providerIds.Length == 0)
            return byProviderDay;

        List<ProviderWorkingHours> existing = await _db.ProviderWorkingHours
            .Where(row => row.CustomerId == context.CustomerId && providerIds.Contains(row.ProviderId))
            .ToListAsync(cancellationToken);

        foreach (ProviderWorkingHours row in existing)
        {
            string key = ProviderDayKey(row.ProviderId, row.DayOfWeek);
            if (!byProviderDay.TryGetValue(key, out ProviderWorkingHours? current) ||
                (current.DeletedAt is not null && row.DeletedAt is null))
            {
                byProviderDay[key] = row;
            }
        }

        return byProviderDay;
    }

    private static string ProviderDayKey(string providerId, byte dayOfWeek) =>
        providerId + "\n" + dayOfWeek.ToString();
}
