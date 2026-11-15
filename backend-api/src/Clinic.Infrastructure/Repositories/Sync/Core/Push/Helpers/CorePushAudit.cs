using Clinic.Domain;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Context;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;

public static class CorePushAudit
{
    public static void StampLastSynced(IAuditableEntity entity, CorePushSyncContext context)
    {
        entity.LastSyncedAt = context.SyncTimestamp;
    }

    public static void StampUpdate(IAuditableEntity entity, DateTimeOffset? updatedAt, CorePushSyncContext context)
    {
        entity.UpdatedAt = updatedAt ?? context.SyncTimestamp;
        entity.UpdatedByProviderId = SyncServerScope.ServerId;
        StampLastSynced(entity, context);
        Touch(entity, context);
    }

    public static void StampDelete(IAuditableEntity entity, DateTimeOffset? deletedAt, CorePushSyncContext context)
    {
        entity.DeletedAt = deletedAt ?? context.SyncTimestamp;
        entity.DeletedByProviderId = SyncServerScope.ServerId;
        StampLastSynced(entity, context);
        Touch(entity, context);
    }

    public static void ClearSoftDelete(IAuditableEntity entity)
    {
        entity.DeletedAt = null;
        entity.DeletedByProviderId = null;
    }

    public static void RestoreAndStampUpdate(IAuditableEntity entity, DateTimeOffset? updatedAt, CorePushSyncContext context)
    {
        ClearSoftDelete(entity);
        StampUpdate(entity, updatedAt, context);
    }

    public static void StampCreate(IAuditableEntity entity, CorePushSyncContext context)
    {
        Touch(entity, context);
    }

    private static void Touch(IAuditableEntity entity, CorePushSyncContext context)
    {
        DateTimeOffset cursor = context.LastModifiedCursor;
        AuditHelper.Touch(entity, ref cursor);
        context.LastModifiedCursor = cursor;
    }
}
