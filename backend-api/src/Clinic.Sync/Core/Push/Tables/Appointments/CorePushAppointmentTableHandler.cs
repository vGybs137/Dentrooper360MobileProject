using Clinic.Contracts.Sync.Core.Push.Appointments;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Appointments;

public sealed class CorePushAppointmentTableHandler(
    IValidator<CorePushAppointmentPayload> validator,
    ICorePushSyncTableRepository<CorePushAppointmentSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushAppointmentPayload, CorePushAppointmentSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Appointments;

    protected override CorePushAppointmentSyncEntity MapDelete(CorePushSyncContext context, CorePushAppointmentPayload record)
    {
        return new CorePushAppointmentSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            ProviderId = string.Empty,
            Subject = string.Empty,
            Status = string.Empty,
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushAppointmentSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushAppointmentPayload record, SyncEntityOperation operation)
    {
        return new CorePushAppointmentSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            ProviderId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.ProviderId!)),
            PatientId = string.IsNullOrWhiteSpace(record.PatientId) ? null : Guid.Parse(record.PatientId),
            TypeId = CoreSyncIdHelper.BuildOptionalId(context.CustomerId, record.TypeId),
            LocationId = CoreSyncIdHelper.BuildOptionalId(context.CustomerId, record.LocationId),
            Subject = StringNormalizer.Capitalize(record.Subject!),
            Status = StringNormalizer.NormalizeOptional(record.Status) ?? "New",
            Description = StringNormalizer.NormalizeOptional(record.Description),
            StartTime = record.StartTime!.Value,
            EndTime = record.EndTime!.Value,
            Operation = operation
        };
    }
}
