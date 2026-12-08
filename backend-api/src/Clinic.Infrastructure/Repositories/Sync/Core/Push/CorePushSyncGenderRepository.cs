using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Genders;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncGenderRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushGenderSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushGenderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0 || context.CustomerId == SyncServerScope.ServerCustomerId)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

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
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                gender => _db.Add(gender),
                "Gender");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushGenderSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var gendersBySyncId = await CorePushLookups.LoadByStringId(
            _db.Genders,
            context.CustomerId,
            syncIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<Gender> rows = new(syncEntities.Count);

        foreach (CorePushGenderSyncEntity entity in syncEntities)
        {
            if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string? coreId) || coreId is null)
                continue;

            if (gendersBySyncId.TryGetValue(entity.Id, out Gender? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            Gender created = Create(context, entity, coreId);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            gendersBySyncId[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "genders",
            CoreFirstSyncBulkColumns.Genders,
            rows,
            gender =>
            [
                gender.Id,
                gender.CoreId,
                gender.CustomerId,
                gender.NameEn,
                gender.NameAr,
                gender.NameFr,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    gender.CreatedByProviderId,
                    gender.UpdatedByProviderId,
                    gender.DeletedByProviderId,
                    gender.CreatedAt,
                    gender.UpdatedAt,
                    gender.DeletedAt,
                    gender.LastSyncedAt,
                    gender.LastModifiedAt)
            ],
            cancellationToken);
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
            CorePushAudit.RestoreAndStampUpdate(gender, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(gender);
    }
}
