using Clinic.Domain.Enums;

namespace Clinic.Sync.Mobile.Push.Helpers;

public static class MobilePushOutboxOperationMerger
{
    public static SyncEntityOperation Merge(SyncEntityOperation existing, SyncEntityOperation incoming)
    {
        if (existing == SyncEntityOperation.Deleted || incoming == SyncEntityOperation.Deleted)
            return SyncEntityOperation.Deleted;

        if (existing == SyncEntityOperation.Created || incoming == SyncEntityOperation.Created)
            return SyncEntityOperation.Created;

        return SyncEntityOperation.Updated;
    }
}
