using Clinic.Contracts.Sync.Core.Push.Services;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Services;

public sealed class CorePushServiceTableHandler(
    IValidator<CorePushServicePayload> validator,
    ICorePushSyncTableRepository<CorePushServiceSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushServicePayload, CorePushServiceSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Services;

    protected override CorePushServiceSyncEntity MapDelete(CorePushSyncContext context, CorePushServicePayload record)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        return new CorePushServiceSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            ProviderId = string.Empty,
            StatusId = string.Empty,
            NameEn = string.Empty,
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushServiceSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushServicePayload record, SyncEntityOperation operation)
    {
        var coreId = StringNormalizer.Normalize(record.CoreId!);

        return new CorePushServiceSyncEntity
        {
            Id = CoreSyncIdHelper.BuildId(context.CustomerId, coreId),
            CoreId = coreId,
            ProviderId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.ProviderId!)),
            PatientId = Guid.Parse(record.PatientId!),
            StatusId = CoreSyncIdHelper.BuildId(context.CustomerId, StringNormalizer.Normalize(record.StatusId!)),
            Code = StringNormalizer.NormalizeOptional(record.Code),
            NameEn = StringNormalizer.Capitalize(record.NameEn!),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Date = record.Date!.Value,
            Note = StringNormalizer.NormalizeOptional(record.Note),
            Fee = record.Fee!.Value,
            Color = record.Color,
            PostedDate = record.PostedDate,
            IsPosted = record.IsPosted ?? false,
            Operation = operation
        };
    }
}
