using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Genders;

public sealed class CorePushGenderTableHandler(
    IValidator<CorePushGenderPayload> validator,
    ICorePushSyncTableRepository<CorePushGenderSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushGenderPayload, CorePushGenderSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Genders;

    protected override CorePushGenderSyncEntity MapDelete(CorePushSyncContext context, CorePushGenderPayload record)
    {
        return new CorePushGenderSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(SyncServerScope.ServerCustomerId, record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushGenderSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushGenderPayload record, SyncEntityOperation operation)
    {
        return new CorePushGenderSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(SyncServerScope.ServerCustomerId, record.CoreId!),
            NameEn = StringNormalizer.CapitalizeOptional(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Operation = operation
        };
    }
}
