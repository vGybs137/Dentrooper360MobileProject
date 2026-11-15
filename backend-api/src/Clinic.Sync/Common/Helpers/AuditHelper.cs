using Clinic.Domain;

namespace Clinic.Sync.Common.Helpers;

public static class AuditHelper
{
    public static DateTimeOffset Touch(IAuditableEntity entity, ref DateTimeOffset cursor)
    {
        if (entity.LastModifiedAt >= cursor)
            cursor = entity.LastModifiedAt.AddMilliseconds(1);

        entity.LastModifiedAt = cursor;
        cursor = cursor.AddMilliseconds(1);
        return entity.LastModifiedAt;
    }
}
