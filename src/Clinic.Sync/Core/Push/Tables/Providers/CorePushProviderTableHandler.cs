using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Providers;

public sealed class CorePushProviderTableHandler(
    IValidator<CorePushProviderPayload> validator,
    ICorePushSyncTableRepository<CorePushProviderSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushProviderPayload, CorePushProviderSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Providers;

    protected override CorePushProviderSyncEntity MapDelete(CorePushSyncContext context, CorePushProviderPayload record)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        return new CorePushProviderSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushProviderSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushProviderPayload record, SyncEntityOperation operation)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        return new CorePushProviderSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            PersonId = Guid.Parse(record.PersonId!),
            Username = StringNormalizer.NormalizeOptional(record.Username),
            Password = record.Password,
            Color = record.Color,
            WorkingHoursStart = record.WorkingHoursStart!.Value,
            WorkingHoursEnd = record.WorkingHoursEnd!.Value,
            Operation = operation
        };
    }
}
