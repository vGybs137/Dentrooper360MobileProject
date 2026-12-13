using Clinic.Contracts.Sync.Core.Push.ServiceStatuses;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.ServiceStatuses;

public sealed class CorePushServiceStatusTableHandler(
    IValidator<CorePushServiceStatusPayload> validator,
    ICorePushSyncTableRepository<CorePushServiceStatusSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushServiceStatusPayload, CorePushServiceStatusSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.ServiceStatuses;

    protected override CorePushServiceStatusSyncEntity MapDelete(CorePushSyncContext context, CorePushServiceStatusPayload record)
    {
        return new CorePushServiceStatusSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushServiceStatusSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushServiceStatusPayload record, SyncEntityOperation operation)
    {
        return new CorePushServiceStatusSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Color = record.Color,
            Operation = operation
        };
    }
}
