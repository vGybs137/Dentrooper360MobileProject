using Clinic.Contracts.Sync.Core.Push.Providers;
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
            RoleId = string.Empty,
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
            RoleId = StringNormalizer.Normalize(record.RoleId!),
            Operation = operation
        };
    }
}
