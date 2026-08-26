using Clinic.Domain;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;

namespace Clinic.Sync.Mobile.Pull.Helpers;

public static class MobilePullChangeClassifier
{
    public static SyncEntityOperation Classify(IAuditableEntity entity, DateTimeOffset lastPulledSince)
    {
        if (entity.DeletedAt is not null)
            return SyncEntityOperation.Deleted;

        // Mobile uses client-assigned IDs. After first sync, emit Updated even for newly
        // created rows so the creating device does not get "already exists locally" when
        // pulling its own pushes. Other devices create missing Updated rows via
        // sendCreatedAsUpdated on the client.
        if (entity.CreatedAt > lastPulledSince && lastPulledSince <= TimeHelper.UnixEpoch)
            return SyncEntityOperation.Created;

        return SyncEntityOperation.Updated;
    }
}
