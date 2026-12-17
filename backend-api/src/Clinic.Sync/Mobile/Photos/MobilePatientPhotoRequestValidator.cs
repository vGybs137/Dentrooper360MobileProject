using Clinic.Contracts.Sync.Mobile.Photos;
using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Mobile.Photos;

public sealed class MobilePatientPhotoRequestValidator : AbstractValidator<MobilePatientPhotoRequestPayload>
{
    public MobilePatientPhotoRequestValidator()
    {
        RuleFor(payload => payload.CustomerId)
            .NotEmpty()
            .WithErrorCode("PHOTO_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("PHOTO_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.Limit)
            .InclusiveBetween(1, MobilePatientPhotoPagePlanner.MaxPhotos)
            .WithErrorCode("PHOTO_LIMIT_INVALID")
            .WithMessage($"limit must be from 1 to {MobilePatientPhotoPagePlanner.MaxPhotos}.")
            .When(payload => payload.Limit.HasValue);

        RuleFor(payload => payload.UpdatedAfter)
            .GreaterThanOrEqualTo(0)
            .WithErrorCode("PHOTO_UPDATED_AFTER_INVALID")
            .WithMessage("updated_after must be greater than or equal to 0.")
            .When(payload => payload.UpdatedAfter.HasValue);

        RuleFor(payload => payload.AfterPatientId)
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("PHOTO_AFTER_PATIENT_ID_INVALID")
            .WithMessage("after_patient_id must be a valid non-empty GUID.")
            .When(payload => !string.IsNullOrWhiteSpace(payload.AfterPatientId));

        RuleFor(payload => payload.UpdatedAfter)
            .NotNull()
            .WithErrorCode("PHOTO_UPDATED_AFTER_REQUIRED")
            .WithMessage("updated_after is required when after_patient_id is set.")
            .When(payload => !string.IsNullOrWhiteSpace(payload.AfterPatientId));
    }
}
