using Clinic.Domain.Enums;

namespace Clinic.Sync.Mobile.Push.Records;

public readonly record struct MobilePushSyncOutboxEntry(
    SyncEntityType EntityType,
    Guid EntityId,
    SyncEntityOperation Operation);
