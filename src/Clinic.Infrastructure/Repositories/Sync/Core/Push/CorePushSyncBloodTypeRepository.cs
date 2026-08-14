using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.BloodTypes;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncBloodTypeRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushBloodTypeSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushBloodTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var bloodTypesBySyncId = await CorePushLookups.LoadByStringId(
            _db.BloodTypes,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushBloodTypeSyncEntity entity in syncEntities)
        {
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                bloodTypesBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context.SyncTimestamp),
                bloodType => _db.Add(bloodType),
                "Blood type");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static BloodType Create(CorePushSyncContext context, CorePushBloodTypeSyncEntity entity, string coreId)
    {
        return new BloodType
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CoreId = coreId,
            Name = entity.Name!,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(BloodType bloodType, CorePushBloodTypeSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        bloodType.Name = entity.Name!;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(bloodType, entity.UpdatedAt, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(bloodType);
    }
}
