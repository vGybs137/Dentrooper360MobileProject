using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Patients;

public sealed class CorePushPatientTableHandler(
    IValidator<CorePushPatientPayload> validator,
    ICorePushSyncTableRepository<CorePushPatientSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushPatientPayload, CorePushPatientSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushPatientSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.Patients;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushPatientPayload record, List<CorePushPatientSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushPatientPayload record, List<CorePushPatientSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushPatientPayload record, List<CorePushPatientSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushPatientSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushPatientSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushPatientSyncEntity Map(CorePushSyncContext context, CorePushPatientPayload record, SyncEntityOperation operation)
    {
        var currencyCoreId = StringNormalizer.NormalizeOptional(record.CurrencyId);

        return new CorePushPatientSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            PersonId = Guid.Parse(record.PersonId!),
            CurrencyId = currencyCoreId is null
                ? null
                : CoreSyncIdHelper.BuildId(context.CustomerId, currencyCoreId),
            IsVip = record.IsVip ?? false,
            VipStatusDate = record.VipStatusDate,
            Balance = record.Balance ?? 0,
            Operation = operation
        };
    }
}
