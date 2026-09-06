using Clinic.Domain.Enums;

namespace Clinic.Sync.Mobile.Push.Records;

public readonly record struct MobilePushSyncOutboxEntry(
    SyncEntityType EntityType,
    string EntityId,
    SyncEntityOperation Operation);
