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

        HashSet<string> validProviderIds = await CorePushLookups.LoadValidStringIds(
            _db.Providers,
            context.CustomerId,
            providerIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<ProviderWorkingHours> rows = new(syncEntities.Count);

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

            if (workingHoursBySyncId.TryGetValue(entity.Id, out ProviderWorkingHours? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            ProviderWorkingHours created = Create(context, entity, coreId);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            workingHoursBySyncId[entity.Id] = created;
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
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(workingHours, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(workingHours);
    }
}
