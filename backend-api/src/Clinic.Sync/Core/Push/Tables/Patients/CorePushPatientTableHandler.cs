using Clinic.Contracts.Sync.Core.Push.Patients;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Patients;

public sealed class CorePushPatientTableHandler(
    IValidator<CorePushPatientPayload> validator,
    ICorePushSyncTableRepository<CorePushPatientSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushPatientPayload, CorePushPatientSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Patients;

    protected override CorePushPatientSyncEntity MapDelete(CorePushSyncContext context, CorePushPatientPayload record)
    {
        return new CorePushPatientSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushPatientSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushPatientPayload record, SyncEntityOperation operation)
    {
        return new CorePushPatientSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            PersonId = Guid.Parse(record.PersonId!),
            CurrencyId = CoreSyncIdHelper.BuildOptionalId(context.CustomerId, record.CurrencyId),
            IsVip = record.IsVip ?? false,
            FileDate = record.FileDate,
            ReferralSource = StringNormalizer.NormalizeOptional(record.ReferralSource),
            Balance = record.Balance ?? 0,
            Operation = operation
        };
    }
}
