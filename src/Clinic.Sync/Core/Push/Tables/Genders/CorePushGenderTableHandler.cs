using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Genders;

public sealed class CorePushGenderTableHandler(
    IValidator<CorePushGenderPayload> validator,
    ICorePushSyncTableRepository<CorePushGenderSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushGenderPayload, CorePushGenderSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushGenderSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.Genders;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushGenderPayload record, List<CorePushGenderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushGenderPayload record, List<CorePushGenderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushGenderPayload record, List<CorePushGenderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushGenderSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushGenderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushGenderSyncEntity Map(CorePushSyncContext context, CorePushGenderPayload record, SyncEntityOperation operation)
    {
        return new CorePushGenderSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Operation = operation
        };
    }
}
