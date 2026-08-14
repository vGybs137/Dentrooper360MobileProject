using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Blood type create record with id {entity.Id} already exists, so it was updated."
            });
            context.Results.AddUpdated();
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Blood type update record with id {entity.Id} does not exist, so it was created."
            });
            context.Results.AddCreated();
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Blood type delete record with id {entity.Id} does not exist, so it was skipped."
            });
            return;
        }

        bloodType.DeletedAt = context.SyncTimestamp;
        bloodType.DeletedByProviderId = SyncServerScope.ServerId;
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
        bloodType.DeletedAt = null;
        bloodType.DeletedByProviderId = null;

        if (isUpdate)
        {
            bloodType.UpdatedAt = context.SyncTimestamp;
            bloodType.UpdatedByProviderId = SyncServerScope.ServerId;
        }
    }
}
