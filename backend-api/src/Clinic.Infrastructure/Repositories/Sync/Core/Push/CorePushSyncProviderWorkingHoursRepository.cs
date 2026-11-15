using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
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
