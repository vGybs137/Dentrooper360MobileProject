using Clinic.Domain.Enums;
using Clinic.Sync.Mobile.Push.Context;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Helpers;

public static class MobilePushOutboxRecorder
{
    public static void Record(
        MobilePushSyncContext context,
        SyncEntityType entityType,
        Guid entityId,
        SyncEntityOperation operation)
    {
        Record(context, entityType, entityId.ToString(), operation);
    }

    public static void Record(
        MobilePushSyncContext context,
        SyncEntityType entityType,
        string entityId,
        SyncEntityOperation operation)
    {
        context.OutboxEntries.Add(new MobilePushSyncOutboxEntry(entityType, entityId, operation));
    }
}
