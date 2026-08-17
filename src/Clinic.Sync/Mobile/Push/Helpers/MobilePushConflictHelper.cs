using Clinic.Domain;
using Clinic.Sync.Mobile.Push.Context;

namespace Clinic.Sync.Mobile.Push.Helpers;

public static class MobilePushConflictHelper
{
    public static void EnsureNotConflicted(
        IAuditableEntity entity,
        MobilePushSyncContext context,
        string tableName,
        string id)
    {
        if (entity.LastModifiedAt > context.LastPulledSince)
            throw new MobilePushConflictException(tableName, id);
    }
}
