using Clinic.Domain;
using Clinic.Domain.Enums;

namespace Clinic.Sync.Mobile.Pull.Helpers;

public static class MobilePullChangeClassifier
{
    public static SyncEntityOperation Classify(IAuditableEntity entity, DateTimeOffset lastPulledSince)
    {
        if (entity.DeletedAt is not null)
            return SyncEntityOperation.Deleted;

        if (entity.CreatedAt > lastPulledSince)
            return SyncEntityOperation.Created;

        return SyncEntityOperation.Updated;
    }
}
