using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Titles;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncTitleRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushTitleSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushTitleSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var titlesBySyncId = await CorePushLookups.LoadByStringId(
            _db.Titles,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushTitleSyncEntity entity in syncEntities)
        {
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                titlesBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context.SyncTimestamp),
                title => _db.Add(title),
                "Title");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static Title Create(CorePushSyncContext context, CorePushTitleSyncEntity entity, string coreId)
    {
        return new Title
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

    private static void ApplyValues(Title title, CorePushTitleSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        title.NameEn = entity.NameEn!;
        title.NameAr = entity.NameAr;
        title.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(title, entity.UpdatedAt, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(title);
    }
}
