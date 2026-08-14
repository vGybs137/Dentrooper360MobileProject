using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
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
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context.SyncTimestamp),
                location => _db.Add(location),
                "Location");
        }

        await _db.SaveChangesAsync(cancellationToken);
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
            CorePushAudit.RestoreAndStampUpdate(location, entity.UpdatedAt, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(location);
    }
}
