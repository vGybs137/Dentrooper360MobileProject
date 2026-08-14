using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.Titles;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncTitleRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushTitleSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushTitleSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var titlesBySyncId = await _db.Titles
            .Where(title =>
                title.CustomerId == context.CustomerId &&
                syncIds.Contains(title.Id))
            .ToDictionaryAsync(
                title => title.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (CorePushTitleSyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, titlesBySyncId);
                    break;

                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, titlesBySyncId);
                    break;

                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, titlesBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushTitleSyncEntity entity, Dictionary<string, Title> titlesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (titlesBySyncId.TryGetValue(entity.Id, out var existingTitle))
        {
            existingTitle.NameEn = entity.NameEn!;
            existingTitle.NameAr = entity.NameAr;
            existingTitle.NameFr = entity.NameFr;

            CorePushAudit.RestoreAndStampUpdate(existingTitle, context.SyncTimestamp);

            CorePushUpsertResults.AlreadyExists(context, "Title", entity.Id);

            return;
        }

        Title title = new()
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

        context.Results.AddCreated();

        _db.Add(title);
        titlesBySyncId.Add(entity.Id, title);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushTitleSyncEntity entity, Dictionary<string, Title> titlesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!titlesBySyncId.TryGetValue(entity.Id, out var existingTitle))
        {
            Title title = new()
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

            CorePushUpsertResults.DoesNotExistCreated(context, "Title", entity.Id);

            _db.Add(title);
            titlesBySyncId.Add(entity.Id, title);

            return;
        }

        existingTitle.NameEn = entity.NameEn!;
        existingTitle.NameAr = entity.NameAr;
        existingTitle.NameFr = entity.NameFr;

        CorePushAudit.RestoreAndStampUpdate(existingTitle, context.SyncTimestamp);

        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushTitleSyncEntity entity, Dictionary<string, Title> titlesBySyncId)
    {
        if (!titlesBySyncId.TryGetValue(entity.Id, out var title))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Title", entity.Id);

            return;
        }

        CorePushAudit.StampDelete(title, context.SyncTimestamp);

        context.Results.AddDeleted();
    }
}
