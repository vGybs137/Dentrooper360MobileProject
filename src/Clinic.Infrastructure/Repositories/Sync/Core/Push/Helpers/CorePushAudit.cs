using Clinic.Domain;
using Clinic.Sync.Common.Constants;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;

public static class CorePushAudit
{
    public static void StampLastSynced(IAuditableEntity entity, DateTimeOffset timestamp)
    {
        entity.LastSyncedAt = timestamp;
    }

    public static void StampUpdate(IAuditableEntity entity, DateTimeOffset? updatedAt, DateTimeOffset lastSyncedAt)
    {
        entity.UpdatedAt = updatedAt ?? lastSyncedAt;
        entity.UpdatedByProviderId = SyncServerScope.ServerId;
        StampLastSynced(entity, lastSyncedAt);
    }

    public static void StampDelete(IAuditableEntity entity, DateTimeOffset? deletedAt, DateTimeOffset lastSyncedAt)
    {
        entity.DeletedAt = deletedAt ?? lastSyncedAt;
        entity.DeletedByProviderId = SyncServerScope.ServerId;
        StampLastSynced(entity, lastSyncedAt);
    }

    public static void ClearSoftDelete(IAuditableEntity entity)
    {
        entity.DeletedAt = null;
        entity.DeletedByProviderId = null;
    }

    public static void RestoreAndStampUpdate(IAuditableEntity entity, DateTimeOffset? updatedAt, DateTimeOffset lastSyncedAt)
    {
        ClearSoftDelete(entity);
        StampUpdate(entity, updatedAt, lastSyncedAt);
    }
}
