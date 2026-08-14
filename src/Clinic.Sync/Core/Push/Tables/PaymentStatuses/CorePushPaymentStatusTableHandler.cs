using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.PaymentStatuses;

public sealed class CorePushPaymentStatusTableHandler(
    IValidator<CorePushPaymentStatusPayload> validator,
    ICorePushSyncTableRepository<CorePushPaymentStatusSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushPaymentStatusPayload, CorePushPaymentStatusSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.PaymentStatuses;

    protected override CorePushPaymentStatusSyncEntity MapDelete(CorePushSyncContext context, CorePushPaymentStatusPayload record)
    {
        return new CorePushPaymentStatusSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushPaymentStatusSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushPaymentStatusPayload record, SyncEntityOperation operation)
    {
        return new CorePushPaymentStatusSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Operation = operation
        };
    }
}
