using Clinic.Contracts.Sync.Core.Push.CustomerDefaultCurrencies;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.CustomerDefaultCurrencies;

public sealed class CorePushCustomerDefaultCurrencyTableHandler(
    IValidator<CorePushCustomerDefaultCurrencyPayload> validator,
    ICorePushSyncTableRepository<CorePushCustomerDefaultCurrencySyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushCustomerDefaultCurrencyPayload, CorePushCustomerDefaultCurrencySyncEntity>(
        validator,
        repository)
{
    public override string TableName => SyncTableNames.CustomerDefaultCurrencies;

    protected override bool TryGetBatchIdentityKey(
        CorePushSyncContext context,
        CorePushCustomerDefaultCurrencyPayload payload,
        out string? identityKey)
    {
        identityKey = context.CustomerId.ToString("D");
        return true;
    }

    protected override CorePushCustomerDefaultCurrencySyncEntity MapDelete(
        CorePushSyncContext context,
        CorePushCustomerDefaultCurrencyPayload record) =>
        new()
        {
            Operation = SyncEntityOperation.Deleted
        };

    protected override CorePushCustomerDefaultCurrencySyncEntity MapCreateOrUpdate(
        CorePushSyncContext context,
        CorePushCustomerDefaultCurrencyPayload record,
        SyncEntityOperation operation) =>
        new()
        {
            CurrencyId = CoreSyncIdHelper.BuildId(context.CustomerId, record.CurrencyId!),
            Operation = operation
        };
}
