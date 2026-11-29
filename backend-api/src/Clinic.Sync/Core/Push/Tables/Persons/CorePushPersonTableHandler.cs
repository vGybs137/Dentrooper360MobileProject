using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Sync.Common;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Persons;

public sealed class CorePushPersonTableHandler(
    IValidator<CorePushPersonPayload> validator,
    ICorePushSyncTableRepository<CorePushPersonSyncEntity> repository)
    : CorePushSyncTableHandlerBase<CorePushPersonPayload, CorePushPersonSyncEntity>(validator, repository)
{
    public override string TableName => SyncTableNames.Persons;

    protected override CorePushPersonSyncEntity MapDelete(CorePushSyncContext context, CorePushPersonPayload record)
    {
        return new CorePushPersonSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            Operation = SyncEntityOperation.Deleted
        };

    }

    protected override CorePushPersonSyncEntity MapCreateOrUpdate(CorePushSyncContext context, CorePushPersonPayload record, SyncEntityOperation operation)
    {
        return new CorePushPersonSyncEntity
        {
            Id = Guid.Parse(record.MobileId!),
            CoreId = StringNormalizer.Normalize(record.CoreId!),
            GenderId = CoreSyncIdHelper.BuildOptionalId(SyncServerScope.ServerCustomerId, record.GenderId),
            BloodTypeId = CoreSyncIdHelper.BuildOptionalId(SyncServerScope.ServerCustomerId, record.BloodTypeId),
            TitleId = CoreSyncIdHelper.BuildOptionalId(SyncServerScope.ServerCustomerId, record.TitleId),
            FirstName = StringNormalizer.CapitalizeOptional(record.FirstName),
            FatherName = StringNormalizer.CapitalizeOptional(record.FatherName),
            LastName = StringNormalizer.CapitalizeOptional(record.LastName),
            BirthDate = record.BirthDate,
            Address = StringNormalizer.NormalizeOptional(record.Address),
            CountryCode = StringNormalizer.NormalizeOptional(record.CountryCode, toUpper: true),
            PhoneNumber = StringNormalizer.NormalizeOptional(record.PhoneNumber),
            EmailAddress = StringNormalizer.NormalizeOptional(record.EmailAddress, toLower: true),
            IsActive = record.IsActive ?? true,
            ProfilePhoto = PhotoWasSpecified(record) ? DecodeProfilePhoto(record.ProfilePhoto) : null,
            ProfilePhotoSpecified = PhotoWasSpecified(record),
            Operation = operation
        };
    }

    /// <summary>
    /// A missing photo property preserves the stored photo.
    /// The specified flag marks an explicit clear. A present image replaces the photo
    /// even when an older sender does not send the flag.
    /// </summary>
    private static bool PhotoWasSpecified(CorePushPersonPayload record) =>
        record.ProfilePhotoSpecified || !string.IsNullOrWhiteSpace(record.ProfilePhoto);

    private static byte[]? DecodeProfilePhoto(string? profilePhoto)
    {
        if (string.IsNullOrWhiteSpace(profilePhoto))
            return null;

        if (ProfilePhotoLimit.ExceedsEncodedLimit(profilePhoto))
            throw new InvalidOperationException("Photo exceeds the 4 MB encoded limit.");

        return Convert.FromBase64String(profilePhoto.Trim());
    }
}
