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
    : CorePushSyncTableHandlerBase<CorePushPaymentTypePayload, CorePushPaymentTypeSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushPaymentTypeSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.PaymentTypes;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushPaymentTypePayload record, List<CorePushPaymentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushPaymentTypePayload record, List<CorePushPaymentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushPaymentTypePayload record, List<CorePushPaymentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushPaymentTypeSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushPaymentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushPaymentTypeSyncEntity Map(CorePushSyncContext context, CorePushPaymentTypePayload record, SyncEntityOperation operation)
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
