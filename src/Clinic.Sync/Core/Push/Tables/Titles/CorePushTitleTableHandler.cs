using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Titles;

public sealed class CorePushTitleTableHandler(
    IValidator<CorePushTitlePayload> validator,
    ICorePushSyncTableRepository<CorePushTitleSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushTitlePayload, CorePushTitleSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushTitleSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.Titles;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushTitlePayload record, List<CorePushTitleSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        var id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!);

        syncEntities.Add(new CorePushTitleSyncEntity()
        {
            Id = id,
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Operation = SyncEntityOperation.Created
        });

        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushTitlePayload record, List<CorePushTitleSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        var id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!);

        syncEntities.Add(new CorePushTitleSyncEntity()
        {
            Id = id,
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Operation = SyncEntityOperation.Updated
        });

        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushTitlePayload record, List<CorePushTitleSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        var id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!);

        syncEntities.Add(new CorePushTitleSyncEntity()
        {
            Id = id,
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushTitleSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }
}
