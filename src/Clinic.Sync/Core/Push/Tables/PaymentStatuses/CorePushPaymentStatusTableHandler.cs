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
    : CorePushSyncTableHandlerBase<CorePushPaymentStatusPayload, CorePushPaymentStatusSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushPaymentStatusSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.PaymentStatuses;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushPaymentStatusPayload record, List<CorePushPaymentStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushPaymentStatusPayload record, List<CorePushPaymentStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushPaymentStatusPayload record, List<CorePushPaymentStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushPaymentStatusSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushPaymentStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushPaymentStatusSyncEntity Map(CorePushSyncContext context, CorePushPaymentStatusPayload record, SyncEntityOperation operation)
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
