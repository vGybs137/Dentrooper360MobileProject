using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Persons;

public sealed class CorePushPersonTableHandler(
    IValidator<CorePushPersonPayload> validator,
    ICorePushSyncTableRepository<CorePushPersonSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushPersonPayload, CorePushPersonSyncEntity>(validator)
{
    private readonly ICorePushSyncTableRepository<CorePushPersonSyncEntity> _repository = repository;

    public override string TableName => SyncTableNames.Persons;

    protected override Task ApplyCreatedAsync(CorePushSyncContext context, CorePushPersonPayload record, List<CorePushPersonSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Created));
        return Task.CompletedTask;
    }

    protected override Task ApplyUpdatedAsync(CorePushSyncContext context, CorePushPersonPayload record, List<CorePushPersonSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(Map(context, record, SyncEntityOperation.Updated));
        return Task.CompletedTask;
    }

    protected override Task ApplyDeletedAsync(CorePushSyncContext context, CorePushPersonPayload record, List<CorePushPersonSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        syncEntities.Add(new CorePushPersonSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        });

        return Task.CompletedTask;
    }

    protected override Task PersistAsync(CorePushSyncContext context, List<CorePushPersonSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        return _repository.ApplyAsync(context, syncEntities, cancellationToken);
    }

    private static CorePushPersonSyncEntity Map(CorePushSyncContext context, CorePushPersonPayload record, SyncEntityOperation operation)
    {
        return new CorePushPersonSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            GenderId = BuildOptionalLookupId(context.CustomerId, record.GenderId),
            BloodTypeId = BuildOptionalLookupId(context.CustomerId, record.BloodTypeId),
            TitleId = BuildOptionalLookupId(context.CustomerId, record.TitleId),
            FirstName = StringNormalizer.CapitalizeOptional(record.FirstName),
            FatherName = StringNormalizer.CapitalizeOptional(record.FatherName),
            LastName = StringNormalizer.CapitalizeOptional(record.LastName),
            BirthDate = record.BirthDate,
            Address = StringNormalizer.NormalizeOptional(record.Address),
            CountryCode = StringNormalizer.NormalizeOptional(record.CountryCode, toUpper: true),
            PhoneNumber = StringNormalizer.NormalizeOptional(record.PhoneNumber),
            EmailAddress = StringNormalizer.NormalizeOptional(record.EmailAddress, toLower: true),
            IsActive = record.IsActive ?? true,
            ProfilePhoto = DecodeProfilePhoto(record.ProfilePhoto),
            Operation = operation
        };
    }

    private static string? BuildOptionalLookupId(Guid customerId, string? coreId)
    {
        var normalizedCoreId = StringNormalizer.NormalizeOptional(coreId);

        return normalizedCoreId is null
            ? null
            : CoreSyncIdHelper.BuildId(customerId, normalizedCoreId);
    }

    private static byte[]? DecodeProfilePhoto(string? profilePhoto)
    {
        if (string.IsNullOrWhiteSpace(profilePhoto))
            return null;

        return Convert.FromBase64String(profilePhoto.Trim());
    }
}
