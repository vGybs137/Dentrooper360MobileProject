using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.AppointmentTypes;

public sealed class CorePushAppointmentTypeTableHandler(
    IValidator<CorePushAppointmentTypePayload> validator,
    ICorePushSyncTableRepository<CorePushAppointmentTypeSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushAppointmentTypePayload, CorePushAppointmentTypeSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushAppointmentTypeSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.AppointmentTypes;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushAppointmentTypePayload record, List<CorePushAppointmentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushAppointmentTypePayload record, List<CorePushAppointmentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushAppointmentTypePayload record, List<CorePushAppointmentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushAppointmentTypeSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushAppointmentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushAppointmentTypeSyncEntity Map(CorePushSyncContext context, CorePushAppointmentTypePayload record, SyncEntityOperation operation)
    {
        return new CorePushAppointmentTypeSyncEntity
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
