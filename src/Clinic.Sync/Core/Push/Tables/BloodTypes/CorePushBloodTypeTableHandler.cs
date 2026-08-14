using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.BloodTypes;

public sealed class CorePushBloodTypeTableHandler(
    IValidator<CorePushBloodTypePayload> validator,
    ICorePushSyncTableRepository<CorePushBloodTypeSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushBloodTypePayload, CorePushBloodTypeSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushBloodTypeSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.BloodTypes;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushBloodTypePayload record, List<CorePushBloodTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushBloodTypePayload record, List<CorePushBloodTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushBloodTypePayload record, List<CorePushBloodTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushBloodTypeSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushBloodTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushBloodTypeSyncEntity Map(CorePushSyncContext context, CorePushBloodTypePayload record, SyncEntityOperation operation)
    {
        return new CorePushBloodTypeSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Name = StringNormalizer.NormalizeOptional(record.Name, toUpper: true),
            Operation = operation
        };
    }
}
