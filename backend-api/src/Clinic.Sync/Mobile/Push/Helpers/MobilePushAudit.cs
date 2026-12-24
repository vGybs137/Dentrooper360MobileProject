using Clinic.Domain;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Push.Context;

namespace Clinic.Sync.Mobile.Push.Helpers;

public static class MobilePushAudit
{
    public static void StampCreate(IAuditableEntity entity, MobilePushSyncContext context)
    {
        entity.CreatedAt = context.SyncTimestamp;
        Touch(entity, context);
    }

    public static void StampUpdate(IAuditableEntity entity, MobilePushSyncContext context)
    {
        entity.UpdatedAt = context.SyncTimestamp;
        entity.UpdatedByProviderId = ResolveActorProviderId(context);
        entity.DeletedAt = null;
        entity.DeletedByProviderId = null;
        Touch(entity, context);
    }

    public static void StampDelete(IAuditableEntity entity, MobilePushSyncContext context)
    {
        entity.DeletedAt = context.SyncTimestamp;
        entity.DeletedByProviderId = ResolveActorProviderId(context);
        Touch(entity, context);
    }

    public static string ResolveActorProviderId(MobilePushSyncContext context) =>
        string.IsNullOrWhiteSpace(context.ProviderId)
            ? SyncServerScope.ServerId
            : context.ProviderId;

    private static void Touch(IAuditableEntity entity, MobilePushSyncContext context)
    {
        DateTimeOffset cursor = context.LastModifiedCursor;
        AuditHelper.Touch(entity, ref cursor);
        context.LastModifiedCursor = cursor;
    }
}
