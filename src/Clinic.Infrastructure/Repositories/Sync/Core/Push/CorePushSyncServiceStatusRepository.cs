using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.ServiceStatuses;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncServiceStatusRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushServiceStatusSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushServiceStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var serviceStatusesBySyncId = await _db.ServiceStatuses
            .Where(serviceStatus =>
                serviceStatus.CustomerId == context.CustomerId &&
                syncIds.Contains(serviceStatus.Id))
            .ToDictionaryAsync(
                serviceStatus => serviceStatus.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (CorePushServiceStatusSyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, serviceStatusesBySyncId);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, serviceStatusesBySyncId);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, serviceStatusesBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushServiceStatusSyncEntity entity, Dictionary<string, ServiceStatus> serviceStatusesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (serviceStatusesBySyncId.TryGetValue(entity.Id, out var existingServiceStatus))
        {
            ApplyValues(existingServiceStatus, entity, context, isUpdate: true);
            CorePushUpsertResults.AlreadyExists(context, "Service status", entity.Id);
            return;
        }

        ServiceStatus serviceStatus = Create(context, entity, coreId);
        context.Results.AddCreated();
        _db.Add(serviceStatus);
        serviceStatusesBySyncId.Add(entity.Id, serviceStatus);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushServiceStatusSyncEntity entity, Dictionary<string, ServiceStatus> serviceStatusesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!serviceStatusesBySyncId.TryGetValue(entity.Id, out var existingServiceStatus))
        {
            ServiceStatus serviceStatus = Create(context, entity, coreId);
            CorePushUpsertResults.DoesNotExistCreated(context, "Service status", entity.Id);
            _db.Add(serviceStatus);
            serviceStatusesBySyncId.Add(entity.Id, serviceStatus);
            return;
        }

        ApplyValues(existingServiceStatus, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushServiceStatusSyncEntity entity, Dictionary<string, ServiceStatus> serviceStatusesBySyncId)
    {
        if (!serviceStatusesBySyncId.TryGetValue(entity.Id, out var serviceStatus))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Service status", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(serviceStatus, context.SyncTimestamp);
        context.Results.AddDeleted();
    }

    private static ServiceStatus Create(CorePushSyncContext context, CorePushServiceStatusSyncEntity entity, string coreId)
    {
        return new ServiceStatus
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CoreId = coreId,
            NameEn = entity.NameEn!,
            NameAr = entity.NameAr,
            NameFr = entity.NameFr,
            Color = entity.Color,
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(ServiceStatus serviceStatus, CorePushServiceStatusSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        serviceStatus.NameEn = entity.NameEn!;
        serviceStatus.NameAr = entity.NameAr;
        serviceStatus.NameFr = entity.NameFr;
        serviceStatus.Color = entity.Color;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(serviceStatus, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(serviceStatus);
    }
}
