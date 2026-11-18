using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.ServiceStatuses;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncServiceStatusRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushServiceStatusSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushServiceStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var serviceStatusesBySyncId = await CorePushLookups.LoadByStringId(
            _db.ServiceStatuses,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushServiceStatusSyncEntity entity in syncEntities)
        {
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                serviceStatusesBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                serviceStatus => _db.Add(serviceStatus),
                "Service status");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushServiceStatusSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var serviceStatusesBySyncId = await CorePushLookups.LoadByStringId(
            _db.ServiceStatuses,
            context.CustomerId,
            syncIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<ServiceStatus> rows = new(syncEntities.Count);

        foreach (CorePushServiceStatusSyncEntity entity in syncEntities)
        {
            if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string? coreId) || coreId is null)
                continue;

            if (serviceStatusesBySyncId.TryGetValue(entity.Id, out ServiceStatus? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            ServiceStatus created = Create(context, entity, coreId);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            serviceStatusesBySyncId[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "service_statuses",
            CoreFirstSyncBulkColumns.ServiceStatuses,
            rows,
            serviceStatus =>
            [
                serviceStatus.Id,
                serviceStatus.CoreId,
                serviceStatus.CustomerId,
                serviceStatus.NameEn,
                serviceStatus.NameAr,
                serviceStatus.NameFr,
                serviceStatus.Color,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    serviceStatus.CreatedByProviderId,
                    serviceStatus.UpdatedByProviderId,
                    serviceStatus.DeletedByProviderId,
                    serviceStatus.CreatedAt,
                    serviceStatus.UpdatedAt,
                    serviceStatus.DeletedAt,
                    serviceStatus.LastSyncedAt,
                    serviceStatus.LastModifiedAt)
            ],
            cancellationToken);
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
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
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
            CorePushAudit.RestoreAndStampUpdate(serviceStatus, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(serviceStatus);
    }
}
