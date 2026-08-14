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
    : CorePushSyncTableHandlerBase<CorePushCurrencyPayload, CorePushCurrencySyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushCurrencySyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.Currencies;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushCurrencyPayload record, List<CorePushCurrencySyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushCurrencyPayload record, List<CorePushCurrencySyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushCurrencyPayload record, List<CorePushCurrencySyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushCurrencySyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushCurrencySyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushCurrencySyncEntity Map(CorePushSyncContext context, CorePushCurrencyPayload record, SyncEntityOperation operation)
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
