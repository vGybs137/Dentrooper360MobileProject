using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Persons;

public sealed class CorePushPersonPayloadValidator : AbstractValidator<CorePushPersonPayload>
{
    public CorePushPersonPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            AddIdentityRules();

            RuleFor(payload => payload.GenderId)
                .MaximumLength(150)
                .When(payload => !string.IsNullOrWhiteSpace(payload.GenderId))
                .WithErrorCode("CORE_PUSH_PERSON_GENDER_ID_TOO_LONG")
                .WithMessage("Person gender_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.BloodTypeId)
                .MaximumLength(150)
                .When(payload => !string.IsNullOrWhiteSpace(payload.BloodTypeId))
                .WithErrorCode("CORE_PUSH_PERSON_BLOOD_TYPE_ID_TOO_LONG")
                .WithMessage("Person blood_type_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.TitleId)
                .MaximumLength(150)
                .When(payload => !string.IsNullOrWhiteSpace(payload.TitleId))
                .WithErrorCode("CORE_PUSH_PERSON_TITLE_ID_TOO_LONG")
                .WithMessage("Person title_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.FirstName)
                .MaximumLength(75)
                .WithErrorCode("CORE_PUSH_PERSON_FIRST_NAME_TOO_LONG")
                .WithMessage("Person first_name has a maximum length of 75 characters.");

            RuleFor(payload => payload.FatherName)
                .MaximumLength(75)
                .WithErrorCode("CORE_PUSH_PERSON_FATHER_NAME_TOO_LONG")
                .WithMessage("Person father_name has a maximum length of 75 characters.");

            RuleFor(payload => payload.LastName)
                .MaximumLength(75)
                .WithErrorCode("CORE_PUSH_PERSON_LAST_NAME_TOO_LONG")
                .WithMessage("Person last_name has a maximum length of 75 characters.");

            RuleFor(payload => payload.Address)
                .MaximumLength(450)
                .WithErrorCode("CORE_PUSH_PERSON_ADDRESS_TOO_LONG")
                .WithMessage("Person address has a maximum length of 450 characters.");

            RuleFor(payload => payload.CountryCode)
                .MaximumLength(5)
                .WithErrorCode("CORE_PUSH_PERSON_COUNTRY_CODE_TOO_LONG")
                .WithMessage("Person country_code has a maximum length of 5 characters.");

            RuleFor(payload => payload.PhoneNumber)
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_PERSON_PHONE_NUMBER_TOO_LONG")
                .WithMessage("Person phone_number has a maximum length of 50 characters.");

            RuleFor(payload => payload.EmailAddress)
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_PERSON_EMAIL_ADDRESS_TOO_LONG")
                .WithMessage("Person email_address has a maximum length of 150 characters.");

            RuleFor(payload => payload.ProfilePhoto)
                .Must(BeValidBase64)
                .When(payload => !string.IsNullOrWhiteSpace(payload.ProfilePhoto))
                .WithErrorCode("CORE_PUSH_PERSON_PROFILE_PHOTO_INVALID")
                .WithMessage("Person profile_photo must be a valid base64 string.");
        });

        RuleSet("delete", AddIdentityRules);
    }

    private void AddIdentityRules()
    {
        RuleFor(payload => payload.MobileId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_PERSON_MOBILE_ID_REQUIRED")
            .WithMessage("Person mobile_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("CORE_PUSH_PERSON_MOBILE_ID_INVALID")
            .WithMessage("Person mobile_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.CoreId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_PERSON_CORE_ID_REQUIRED")
            .WithMessage("Person core_id is required.")
            .MaximumLength(150)
            .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
            .WithMessage("Person core_id has a maximum length of 150 characters.");
    }

    private static bool BeValidBase64(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        try
        {
            Convert.FromBase64String(value.Trim());
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
