using Clinic.Contracts.Sync.Core.Push.AppointmentTypes;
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
    : CorePushSyncTableHandlerBase<CorePushAppointmentTypePayload, CorePushAppointmentTypeSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.AppointmentTypes;

    protected override CorePushAppointmentTypeSyncEntity MapDelete(CorePushSyncContext context, CorePushAppointmentTypePayload record)
    {
        return new CorePushAppointmentTypeSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushAppointmentTypeSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushAppointmentTypePayload record, SyncEntityOperation operation)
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
