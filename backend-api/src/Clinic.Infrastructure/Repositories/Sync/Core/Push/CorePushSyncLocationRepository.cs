using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Locations;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncLocationRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushLocationSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushLocationSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var locationsBySyncId = await CorePushLookups.LoadByStringId(
            _db.Locations,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushLocationSyncEntity entity in syncEntities)
        {
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                locationsBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                location => _db.Add(location),
                "Location");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushLocationSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var locationsBySyncId = await CorePushLookups.LoadByStringId(
            _db.Locations,
            context.CustomerId,
            syncIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<Location> rows = new(syncEntities.Count);

        foreach (CorePushLocationSyncEntity entity in syncEntities)
        {
            if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string? coreId) || coreId is null)
                continue;

            if (locationsBySyncId.TryGetValue(entity.Id, out Location? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            Location created = Create(context, entity, coreId);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            locationsBySyncId[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "locations",
            CoreFirstSyncBulkColumns.Locations,
            rows,
            location =>
            [
                location.Id,
                location.CoreId,
                location.CustomerId,
                location.NameEn,
                location.NameAr,
                location.NameFr,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    location.CreatedByProviderId,
                    location.UpdatedByProviderId,
                    location.DeletedByProviderId,
                    location.CreatedAt,
                    location.UpdatedAt,
                    location.DeletedAt,
                    location.LastSyncedAt,
                    location.LastModifiedAt)
            ],
            cancellationToken);
    }

    private static Location Create(CorePushSyncContext context, CorePushLocationSyncEntity entity, string coreId)
    {
        return new Location
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CoreId = coreId,
            NameEn = entity.NameEn!,
            NameAr = entity.NameAr,
            NameFr = entity.NameFr,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(Location location, CorePushLocationSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        location.NameEn = entity.NameEn!;
        location.NameAr = entity.NameAr;
        location.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(location, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(location);
    }
}
