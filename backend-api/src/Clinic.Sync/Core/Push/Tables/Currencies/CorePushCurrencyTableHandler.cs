using Clinic.Contracts.Sync.Core.Push.Currencies;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Currencies;

public sealed class CorePushCurrencyTableHandler(
    IValidator<CorePushCurrencyPayload> validator,
    ICorePushSyncTableRepository<CorePushCurrencySyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushCurrencyPayload, CorePushCurrencySyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Currencies;

    protected override CorePushCurrencySyncEntity MapDelete(CorePushSyncContext context, CorePushCurrencyPayload record)
    {
        return new CorePushCurrencySyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushCurrencySyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushCurrencyPayload record, SyncEntityOperation operation)
    {
        return new CorePushCurrencySyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Symbol = StringNormalizer.NormalizeOptional(record.Symbol),
            Decimals = record.Decimals,
            Operation = operation
        };
    }
}
