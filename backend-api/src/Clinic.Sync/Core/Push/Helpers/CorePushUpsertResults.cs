using Clinic.Contracts.Common;
using Clinic.Sync.Core.Push.Context;

namespace Clinic.Sync.Core.Push.Helpers;

public static class CorePushUpsertResults
{
    public static void AlreadyExists(CorePushSyncContext context, string entityLabel, object id)
    {
        context.Results.AddWarning(new ResponseError
        {
            Code = "UPDATE_RECORD_ALREADY_EXISTS",
            Message = $"{entityLabel} create record with id {id} already exists, so it was updated."
        });
        context.Results.AddUpdated();
    }

    public static void DoesNotExistCreated(CorePushSyncContext context, string entityLabel, object id)
    {
        context.Results.AddWarning(new ResponseError
        {
            Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
            Message = $"{entityLabel} update record with id {id} does not exist, so it was created."
        });
        context.Results.AddCreated();
    }

    public static void DoesNotExistSkipped(CorePushSyncContext context, string entityLabel, object id)
    {
        context.Results.AddWarning(new ResponseError
        {
            Code = "DELETE_RECORD_DOES_NOT_EXISTS",
            Message = $"{entityLabel} delete record with id {id} does not exist, so it was skipped."
        });
    }
}
