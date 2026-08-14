using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Titles;
using Microsoft.EntityFrameworkCore;
using Clinic.Contracts.Common;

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

            existingTitle.UpdatedAt = context.SyncTimestamp;
            existingTitle.UpdatedByProviderId = SyncServerScope.ServerId;
            existingTitle.DeletedAt = null;
            existingTitle.DeletedByProviderId = null;

            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Title create record with id {entity.Id} already exists, so it was updated."
            });

            context.Results.AddUpdated();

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

            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Title update record with id {entity.Id} does not exist, so it was created."
            });

            context.Results.AddCreated();

            _db.Add(title);
            titlesBySyncId.Add(entity.Id, title);

            return;
        }

        existingTitle.NameEn = entity.NameEn!;
        existingTitle.NameAr = entity.NameAr;
        existingTitle.NameFr = entity.NameFr;

        existingTitle.UpdatedAt = context.SyncTimestamp;
        existingTitle.UpdatedByProviderId = SyncServerScope.ServerId;
        existingTitle.DeletedAt = null;
        existingTitle.DeletedByProviderId = null;

        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushTitleSyncEntity entity, Dictionary<string, Title> titlesBySyncId)
    {
        if (!titlesBySyncId.TryGetValue(entity.Id, out var title))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Title delete record with id {entity.Id} does not exist, so it was skipped."
            });

            return;
        }

        title.DeletedAt = context.SyncTimestamp;
        title.DeletedByProviderId = SyncServerScope.ServerId;

        context.Results.AddDeleted();
    }
}
