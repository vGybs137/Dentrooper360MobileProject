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
    : CorePushSyncTableHandlerBase<CorePushPaymentMethodPayload, CorePushPaymentMethodSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushPaymentMethodSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.PaymentMethods;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushPaymentMethodPayload record, List<CorePushPaymentMethodSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushPaymentMethodPayload record, List<CorePushPaymentMethodSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushPaymentMethodPayload record, List<CorePushPaymentMethodSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushPaymentMethodSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushPaymentMethodSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushPaymentMethodSyncEntity Map(CorePushSyncContext context, CorePushPaymentMethodPayload record, SyncEntityOperation operation)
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
