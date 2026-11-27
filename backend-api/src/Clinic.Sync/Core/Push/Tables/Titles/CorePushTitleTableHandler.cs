using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Titles;

public sealed class CorePushTitleTableHandler(
    IValidator<CorePushTitlePayload> validator,
    ICorePushSyncTableRepository<CorePushTitleSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushTitlePayload, CorePushTitleSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Titles;

    protected override CorePushTitleSyncEntity MapDelete(CorePushSyncContext context, CorePushTitlePayload record)
    {
        return new CorePushTitleSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(SyncServerScope.ServerCustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };
    }

    protected override CorePushTitleSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushTitlePayload record, SyncEntityOperation operation)
    {
        return new CorePushTitleSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(SyncServerScope.ServerCustomerId, record.CoreId!),
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Operation = operation
        };
    }
}
