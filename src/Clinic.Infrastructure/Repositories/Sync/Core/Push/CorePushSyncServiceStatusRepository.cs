using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Service status create record with id {entity.Id} already exists, so it was updated."
            });
            context.Results.AddUpdated();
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Service status update record with id {entity.Id} does not exist, so it was created."
            });
            context.Results.AddCreated();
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Service status delete record with id {entity.Id} does not exist, so it was skipped."
            });
            return;
        }

        serviceStatus.DeletedAt = context.SyncTimestamp;
        serviceStatus.DeletedByProviderId = SyncServerScope.ServerId;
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
        serviceStatus.DeletedAt = null;
        serviceStatus.DeletedByProviderId = null;

        if (isUpdate)
        {
            serviceStatus.UpdatedAt = context.SyncTimestamp;
            serviceStatus.UpdatedByProviderId = SyncServerScope.ServerId;
        }
    }
}
