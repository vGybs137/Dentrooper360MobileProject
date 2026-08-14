using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.BloodTypes;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncBloodTypeRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushBloodTypeSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushBloodTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var bloodTypesBySyncId = await _db.BloodTypes
            .Where(bloodType =>
                bloodType.CustomerId == context.CustomerId &&
                syncIds.Contains(bloodType.Id))
            .ToDictionaryAsync(
                bloodType => bloodType.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (CorePushBloodTypeSyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, bloodTypesBySyncId);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, bloodTypesBySyncId);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, bloodTypesBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushBloodTypeSyncEntity entity, Dictionary<string, BloodType> bloodTypesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (bloodTypesBySyncId.TryGetValue(entity.Id, out var existingBloodType))
        {
            ApplyValues(existingBloodType, entity, context, isUpdate: true);
            CorePushUpsertResults.AlreadyExists(context, "Blood type", entity.Id);
            return;
        }

        BloodType bloodType = Create(context, entity, coreId);
        context.Results.AddCreated();
        _db.Add(bloodType);
        bloodTypesBySyncId.Add(entity.Id, bloodType);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushBloodTypeSyncEntity entity, Dictionary<string, BloodType> bloodTypesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!bloodTypesBySyncId.TryGetValue(entity.Id, out var existingBloodType))
        {
            BloodType bloodType = Create(context, entity, coreId);
            CorePushUpsertResults.DoesNotExistCreated(context, "Blood type", entity.Id);
            _db.Add(bloodType);
            bloodTypesBySyncId.Add(entity.Id, bloodType);
            return;
        }

        ApplyValues(existingBloodType, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushBloodTypeSyncEntity entity, Dictionary<string, BloodType> bloodTypesBySyncId)
    {
        if (!bloodTypesBySyncId.TryGetValue(entity.Id, out var bloodType))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Blood type", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(bloodType, context.SyncTimestamp);
        context.Results.AddDeleted();
    }

    private static BloodType Create(CorePushSyncContext context, CorePushBloodTypeSyncEntity entity, string coreId)
    {
        return new BloodType
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CoreId = coreId,
            Name = entity.Name!,
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(BloodType bloodType, CorePushBloodTypeSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        bloodType.Name = entity.Name!;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(bloodType, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(bloodType);
    }
}
