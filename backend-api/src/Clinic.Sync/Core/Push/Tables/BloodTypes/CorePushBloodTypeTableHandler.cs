using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.BloodTypes;

public sealed class CorePushBloodTypeTableHandler(
    IValidator<CorePushBloodTypePayload> validator,
    ICorePushSyncTableRepository<CorePushBloodTypeSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushBloodTypePayload, CorePushBloodTypeSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.BloodTypes;

    protected override CorePushBloodTypeSyncEntity MapDelete(CorePushSyncContext context, CorePushBloodTypePayload record)
    {
        return new CorePushBloodTypeSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(SyncServerScope.ServerCustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushBloodTypeSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushBloodTypePayload record, SyncEntityOperation operation)
    {
        return new CorePushBloodTypeSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(SyncServerScope.ServerCustomerId, record.CoreId!),
            Name = StringNormalizer.NormalizeOptional(record.Name, toUpper: true),
            Operation = operation
        };
    }
}
