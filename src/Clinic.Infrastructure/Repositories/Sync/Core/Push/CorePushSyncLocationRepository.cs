using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.Locations;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncLocationRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushLocationSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushLocationSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var locationsBySyncId = await _db.Locations
            .Where(location =>
                location.CustomerId == context.CustomerId &&
                syncIds.Contains(location.Id))
            .ToDictionaryAsync(
                location => location.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (CorePushLocationSyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, locationsBySyncId);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, locationsBySyncId);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, locationsBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushLocationSyncEntity entity, Dictionary<string, Location> locationsBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (locationsBySyncId.TryGetValue(entity.Id, out var existingLocation))
        {
            ApplyValues(existingLocation, entity, context, isUpdate: true);
            CorePushUpsertResults.AlreadyExists(context, "Location", entity.Id);
            return;
        }

        Location location = Create(context, entity, coreId);
        context.Results.AddCreated();
        _db.Add(location);
        locationsBySyncId.Add(entity.Id, location);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushLocationSyncEntity entity, Dictionary<string, Location> locationsBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!locationsBySyncId.TryGetValue(entity.Id, out var existingLocation))
        {
            Location location = Create(context, entity, coreId);
            CorePushUpsertResults.DoesNotExistCreated(context, "Location", entity.Id);
            _db.Add(location);
            locationsBySyncId.Add(entity.Id, location);
            return;
        }

        ApplyValues(existingLocation, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushLocationSyncEntity entity, Dictionary<string, Location> locationsBySyncId)
    {
        if (!locationsBySyncId.TryGetValue(entity.Id, out var location))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Location", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(location, context.SyncTimestamp);
        context.Results.AddDeleted();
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
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(Location location, CorePushLocationSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        location.NameEn = entity.NameEn!;
        location.NameAr = entity.NameAr;
        location.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(location, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(location);
    }
}
