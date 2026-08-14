using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Recalls;

public sealed class CorePushRecallTableHandler(
    IValidator<CorePushRecallPayload> validator,
    ICorePushSyncTableRepository<CorePushRecallSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushRecallPayload, CorePushRecallSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushRecallSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.Recalls;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushRecallPayload record, List<CorePushRecallSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushRecallPayload record, List<CorePushRecallSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushRecallPayload record, List<CorePushRecallSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        syncEntities.Add(new CorePushRecallSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            ProviderId = string.Empty,
            ServiceNameEn = string.Empty,
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushRecallSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushRecallSyncEntity Map(CorePushSyncContext context, CorePushRecallPayload record, SyncEntityOperation operation)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        return new CorePushRecallSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            ProviderId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.ProviderId!)),
            PatientId = Guid.Parse(record.PatientId!),
            ServiceCode = StringNormalizer.NormalizeOptional(record.ServiceCode),
            ServiceNameEn = StringNormalizer.Capitalize(record.ServiceNameEn!),
            ServiceNameAr = StringNormalizer.CapitalizeOptional(record.ServiceNameAr),
            ServiceNameFr = StringNormalizer.CapitalizeOptional(record.ServiceNameFr),
            Interval = record.Interval!.Value,
            ReminderInterval = record.ReminderInterval!.Value,
            Date = record.Date!.Value,
            DueDate = record.DueDate!.Value,
            Note = StringNormalizer.NormalizeOptional(record.Note),
            IsActive = record.IsActive ?? true,
            Operation = operation
        };
    }
}
