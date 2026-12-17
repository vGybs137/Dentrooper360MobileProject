using Clinic.Contracts.Sync.Core.Push.Locations;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Locations;

public sealed class CorePushLocationTableHandler(
    IValidator<CorePushLocationPayload> validator,
    ICorePushSyncTableRepository<CorePushLocationSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushLocationPayload, CorePushLocationSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Locations;

    protected override CorePushLocationSyncEntity MapDelete(CorePushSyncContext context, CorePushLocationPayload record)
    {
        return new CorePushLocationSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushLocationSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushLocationPayload record, SyncEntityOperation operation)
    {
        return new CorePushLocationSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Operation = operation
        };
    }
}
