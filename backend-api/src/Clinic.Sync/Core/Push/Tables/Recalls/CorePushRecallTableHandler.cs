using Clinic.Contracts.Sync.Core.Push.Recalls;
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
    : CorePushSyncTableHandlerBase<CorePushRecallPayload, CorePushRecallSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Recalls;

    protected override CorePushRecallSyncEntity MapDelete(CorePushSyncContext context, CorePushRecallPayload record)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        return new CorePushRecallSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            ProviderId = string.Empty,
            ServiceNameEn = string.Empty,
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushRecallSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushRecallPayload record, SyncEntityOperation operation)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        return new CorePushRecallSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            ProviderId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.ProviderId!)),
            PatientId = Guid.Parse(record.PatientId!),
            AppointmentId = string.IsNullOrWhiteSpace(record.AppointmentId)
                ? null
                : Guid.Parse(record.AppointmentId),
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
