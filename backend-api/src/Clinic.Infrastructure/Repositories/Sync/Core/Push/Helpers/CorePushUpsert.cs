using Clinic.Domain;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;

public static class CorePushStringKeyUpsert
{
    public static void Apply<TEntity>(
        CorePushSyncContext context,
        SyncEntityOperation operation,
        string id,
        Dictionary<string, TEntity> byId,
        Func<TEntity> create,
        Action<TEntity> applyUpdate,
        Action<TEntity> applyDelete,
        Action<TEntity> add,
        string entityLabel)
        where TEntity : class, IAuditableEntity
    {
        CorePushUpsert.Apply(context, operation, id, byId, create, applyUpdate, applyDelete, add, entityLabel);
    }

    public static void ApplyRequiringCoreId<TEntity>(
        CorePushSyncContext context,
        SyncEntityOperation operation,
        string id,
        Dictionary<string, TEntity> byId,
        Func<string, TEntity> create,
        Action<TEntity> applyUpdate,
        Action<TEntity> applyDelete,
        Action<TEntity> add,
        string entityLabel)
        where TEntity : class, IAuditableEntity
    {
        string? coreId = null;

        if (operation != SyncEntityOperation.Deleted &&
            !CoreSyncIdHelper.TryGetCoreId(id, out coreId))
        {
            return;
        }

        Apply(
            context,
            operation,
            id,
            byId,
            () => create(coreId!),
            applyUpdate,
            applyDelete,
            add,
            entityLabel);
    }
}

public static class CorePushGuidKeyUpsert
{
    public static void Apply<TEntity>(
        CorePushSyncContext context,
        SyncEntityOperation operation,
        Guid id,
        Dictionary<Guid, TEntity> byId,
        Func<TEntity> create,
        Action<TEntity> applyUpdate,
        Action<TEntity> applyDelete,
        Action<TEntity> add,
        string entityLabel)
        where TEntity : class, IAuditableEntity
    {
        CorePushUpsert.Apply(context, operation, id, byId, create, applyUpdate, applyDelete, add, entityLabel);
    }
}

internal static class CorePushUpsert
{
    public static void Apply<TEntity, TKey>(
        CorePushSyncContext context,
        SyncEntityOperation operation,
        TKey id,
        Dictionary<TKey, TEntity> byId,
        Func<TEntity> create,
        Action<TEntity> applyUpdate,
        Action<TEntity> applyDelete,
        Action<TEntity> add,
        string entityLabel)
        where TEntity : class, IAuditableEntity
        where TKey : notnull
    {
        switch (operation)
        {
            case SyncEntityOperation.Created:
                if (byId.TryGetValue(id, out var existingOnCreate))
                {
                    applyUpdate(existingOnCreate);
                    CorePushUpsertResults.AlreadyExists(context, entityLabel, id);
                    return;
                }

                TEntity created = create();
                CorePushAudit.StampCreate(created, context);
                context.Results.AddCreated();
                add(created);
                byId.Add(id, created);
                break;

            case SyncEntityOperation.Updated:
                if (!byId.TryGetValue(id, out var existingOnUpdate))
                {
                    TEntity inserted = create();
                    CorePushAudit.StampCreate(inserted, context);
                    CorePushUpsertResults.DoesNotExistCreated(context, entityLabel, id);
                    add(inserted);
                    byId.Add(id, inserted);
                    return;
                }

                applyUpdate(existingOnUpdate);
                context.Results.AddUpdated();
                break;

            case SyncEntityOperation.Deleted:
                if (!byId.TryGetValue(id, out var existingOnDelete))
                {
                    CorePushUpsertResults.DoesNotExistSkipped(context, entityLabel, id);
                    return;
                }

                applyDelete(existingOnDelete);
                context.Results.AddDeleted();
                break;
        }
    }
}
