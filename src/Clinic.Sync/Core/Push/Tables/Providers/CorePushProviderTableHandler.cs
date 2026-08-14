using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Providers;

public sealed class CorePushProviderTableHandler(
    IValidator<CorePushProviderPayload> validator,
    ICorePushSyncTableRepository<CorePushProviderSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushProviderPayload, CorePushProviderSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushProviderSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.Providers;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushProviderPayload record, List<CorePushProviderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushProviderPayload record, List<CorePushProviderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushProviderPayload record, List<CorePushProviderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        syncEntities.Add(new CorePushProviderSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushProviderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushProviderSyncEntity Map(CorePushSyncContext context, CorePushProviderPayload record, SyncEntityOperation operation)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        return new CorePushProviderSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            PersonId = Guid.Parse(record.PersonId!),
            Username = StringNormalizer.NormalizeOptional(record.Username),
            Password = record.Password,
            Color = record.Color,
            WorkingHoursStart = record.WorkingHoursStart!.Value,
            WorkingHoursEnd = record.WorkingHoursEnd!.Value,
            Operation = operation
        };
    }
}
