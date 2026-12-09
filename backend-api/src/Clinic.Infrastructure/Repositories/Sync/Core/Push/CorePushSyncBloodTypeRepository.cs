using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.BloodTypes;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncBloodTypeRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushBloodTypeSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushBloodTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0 || context.CustomerId == SyncServerScope.ServerCustomerId)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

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
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                bloodType => _db.Add(bloodType),
                "Blood type");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushBloodTypeSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var bloodTypesBySyncId = await CorePushLookups.LoadByStringId(
            _db.BloodTypes,
            context.CustomerId,
            syncIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<BloodType> rows = new(syncEntities.Count);

        foreach (CorePushBloodTypeSyncEntity entity in syncEntities)
        {
            if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string? coreId) || coreId is null)
                continue;

            if (bloodTypesBySyncId.TryGetValue(entity.Id, out BloodType? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            BloodType created = Create(context, entity, coreId);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            bloodTypesBySyncId[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "blood_types",
            CoreFirstSyncBulkColumns.BloodTypes,
            rows,
            bloodType =>
            [
                bloodType.Id,
                bloodType.CoreId,
                bloodType.CustomerId,
                bloodType.Name,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    bloodType.CreatedByProviderId,
                    bloodType.UpdatedByProviderId,
                    bloodType.DeletedByProviderId,
                    bloodType.CreatedAt,
                    bloodType.UpdatedAt,
                    bloodType.DeletedAt,
                    bloodType.LastSyncedAt,
                    bloodType.LastModifiedAt)
            ],
            cancellationToken);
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
            CorePushAudit.RestoreAndStampUpdate(bloodType, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(bloodType);
    }
}
