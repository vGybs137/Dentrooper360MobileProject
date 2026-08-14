using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.Genders;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncGenderRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushGenderSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushGenderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var gendersBySyncId = await CorePushLookups.LoadByStringId(
            _db.Genders,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushGenderSyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, gendersBySyncId);
                    break;

                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, gendersBySyncId);
                    break;

                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, gendersBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushGenderSyncEntity entity, Dictionary<string, Gender> gendersBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (gendersBySyncId.TryGetValue(entity.Id, out var existingGender))
        {
            ApplyValues(existingGender, entity, context, isUpdate: true);

            CorePushUpsertResults.AlreadyExists(context, "Gender", entity.Id);
            return;
        }

        Gender gender = Create(context, entity, coreId);
        context.Results.AddCreated();
        _db.Add(gender);
        gendersBySyncId.Add(entity.Id, gender);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushGenderSyncEntity entity, Dictionary<string, Gender> gendersBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!gendersBySyncId.TryGetValue(entity.Id, out var existingGender))
        {
            Gender gender = Create(context, entity, coreId);

            CorePushUpsertResults.DoesNotExistCreated(context, "Gender", entity.Id);
            _db.Add(gender);
            gendersBySyncId.Add(entity.Id, gender);
            return;
        }

        ApplyValues(existingGender, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushGenderSyncEntity entity, Dictionary<string, Gender> gendersBySyncId)
    {
        if (!gendersBySyncId.TryGetValue(entity.Id, out var gender))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Gender", entity.Id);

            return;
        }

        CorePushAudit.StampDelete(gender, context.SyncTimestamp);
        context.Results.AddDeleted();
    }

    private static Gender Create(CorePushSyncContext context, CorePushGenderSyncEntity entity, string coreId)
    {
        return new Gender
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

    private static void ApplyValues(Gender gender, CorePushGenderSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        gender.NameEn = entity.NameEn!;
        gender.NameAr = entity.NameAr;
        gender.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(gender, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(gender);
    }
}
