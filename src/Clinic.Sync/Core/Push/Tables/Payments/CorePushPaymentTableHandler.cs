using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Payments;

public sealed class CorePushPaymentTableHandler(
    IValidator<CorePushPaymentPayload> validator,
    ICorePushSyncTableRepository<CorePushPaymentSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushPaymentPayload, CorePushPaymentSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushPaymentSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.Payments;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushPaymentPayload record, List<CorePushPaymentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushPaymentPayload record, List<CorePushPaymentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushPaymentPayload record, List<CorePushPaymentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        syncEntities.Add(new CorePushPaymentSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            ProviderId = string.Empty,
            TypeId = string.Empty,
            MethodId = string.Empty,
            CurrencyId = string.Empty,
            StatusId = string.Empty,
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushPaymentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushPaymentSyncEntity Map(CorePushSyncContext context, CorePushPaymentPayload record, SyncEntityOperation operation)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        return new CorePushPaymentSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            ProviderId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.ProviderId!)),
            PatientId = Guid.Parse(record.PatientId!),
            TypeId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.TypeId!)),
            MethodId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.MethodId!)),
            CurrencyId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.CurrencyId!)),
            StatusId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.StatusId!)),
            Amount = record.Amount!.Value,
            Date = record.Date!.Value,
            PostedDate = record.PostedDate,
            Description = StringNormalizer.NormalizeOptional(record.Description),
            IsPosted = record.IsPosted ?? false,
            IsActive = record.IsActive ?? true,
            Operation = operation
        };
    }
}
