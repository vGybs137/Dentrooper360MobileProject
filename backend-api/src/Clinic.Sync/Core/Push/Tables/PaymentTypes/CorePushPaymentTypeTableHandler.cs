using Clinic.Contracts.Sync.Core.Push.PaymentTypes;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.PaymentTypes;

public sealed class CorePushPaymentTypeTableHandler(
    IValidator<CorePushPaymentTypePayload> validator,
    ICorePushSyncTableRepository<CorePushPaymentTypeSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushPaymentTypePayload, CorePushPaymentTypeSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.PaymentTypes;

    protected override CorePushPaymentTypeSyncEntity MapDelete(CorePushSyncContext context, CorePushPaymentTypePayload record)
    {
        return new CorePushPaymentTypeSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushPaymentTypeSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushPaymentTypePayload record, SyncEntityOperation operation)
    {
        return new CorePushPaymentTypeSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Operation = operation
        };
    }
}
