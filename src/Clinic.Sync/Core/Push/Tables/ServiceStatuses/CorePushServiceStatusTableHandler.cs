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
    : CorePushSyncTableHandlerBase<CorePushServiceStatusPayload, CorePushServiceStatusSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushServiceStatusSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.ServiceStatuses;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushServiceStatusPayload record, List<CorePushServiceStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushServiceStatusPayload record, List<CorePushServiceStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushServiceStatusPayload record, List<CorePushServiceStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushServiceStatusSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushServiceStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushServiceStatusSyncEntity Map(CorePushSyncContext context, CorePushServiceStatusPayload record, SyncEntityOperation operation)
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
