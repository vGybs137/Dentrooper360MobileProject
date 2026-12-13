using Clinic.Contracts.Sync.Core.Push.ProviderWorkingHours;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.ProviderWorkingHours;

public sealed class CorePushProviderWorkingHoursTableHandler(
    IValidator<CorePushProviderWorkingHoursPayload> validator,
    ICorePushSyncTableRepository<CorePushProviderWorkingHoursSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushProviderWorkingHoursPayload, CorePushProviderWorkingHoursSyncEntity>(
        validator,
        repository)
{
    public override string TableName => SyncTableNames.ProviderWorkingHours;

    protected override CorePushProviderWorkingHoursSyncEntity MapDelete(
        CorePushSyncContext context,
        CorePushProviderWorkingHoursPayload record)
    {
        return new CorePushProviderWorkingHoursSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };
    }

    protected override CorePushProviderWorkingHoursSyncEntity MapCreateOrUpdate(
        CorePushSyncContext context,
        CorePushProviderWorkingHoursPayload record,
        SyncEntityOperation operation)
    {
        return new CorePushProviderWorkingHoursSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, record.CoreId!),
            ProviderId = CoreSyncIdHelper.BuildId(
                context.CustomerId,
                StringNormalizer.Normalize(record.ProviderId!)),
            DayOfWeek = record.DayOfWeek!.Value,
            StartHour = record.StartHour!.Value,
            EndHour = record.EndHour!.Value,
            Operation = operation
        };
    }
}
