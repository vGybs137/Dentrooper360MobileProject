using Clinic.Contracts.Sync.Core.Push.PaymentMethods;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.PaymentMethods;

public sealed class CorePushPaymentMethodTableHandler(
    IValidator<CorePushPaymentMethodPayload> validator,
    ICorePushSyncTableRepository<CorePushPaymentMethodSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushPaymentMethodPayload, CorePushPaymentMethodSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.PaymentMethods;

    protected override CorePushPaymentMethodSyncEntity MapDelete(CorePushSyncContext context, CorePushPaymentMethodPayload record)
    {
        return new CorePushPaymentMethodSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushPaymentMethodSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushPaymentMethodPayload record, SyncEntityOperation operation)
    {
        return new CorePushPaymentMethodSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Operation = operation
        };
    }
}
