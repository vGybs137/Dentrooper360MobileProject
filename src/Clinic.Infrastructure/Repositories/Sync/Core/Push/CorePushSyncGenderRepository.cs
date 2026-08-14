using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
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
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                gendersBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context.SyncTimestamp),
                gender => _db.Add(gender),
                "Gender");
        }

        await _db.SaveChangesAsync(cancellationToken);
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
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(Gender gender, CorePushGenderSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        gender.NameEn = entity.NameEn!;
        gender.NameAr = entity.NameAr;
        gender.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(gender, entity.UpdatedAt, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(gender);
    }
}
