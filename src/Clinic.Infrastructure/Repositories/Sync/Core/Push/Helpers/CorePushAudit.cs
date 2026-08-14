using Clinic.Domain;
using Clinic.Sync.Common.Constants;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;

public static class CorePushAudit
{
    public static void StampUpdate(IAuditableEntity entity, DateTimeOffset timestamp)
    {
        entity.UpdatedAt = timestamp;
        entity.UpdatedByProviderId = SyncServerScope.ServerId;
    }

    public static void StampDelete(IAuditableEntity entity, DateTimeOffset timestamp)
    {
        entity.DeletedAt = timestamp;
        entity.DeletedByProviderId = SyncServerScope.ServerId;
    }

    public static void ClearSoftDelete(IAuditableEntity entity)
    {
        entity.DeletedAt = null;
        entity.DeletedByProviderId = null;
    }

    public static void RestoreAndStampUpdate(IAuditableEntity entity, DateTimeOffset timestamp)
    {
        ClearSoftDelete(entity);
        StampUpdate(entity, timestamp);
    }
}
