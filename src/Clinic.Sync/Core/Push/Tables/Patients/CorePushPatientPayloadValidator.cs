using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Patients;

public sealed class CorePushPatientPayloadValidator : AbstractValidator<CorePushPatientPayload>
{
    public CorePushPatientPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            AddIdentityRules();

            RuleFor(payload => payload.PersonId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PATIENT_PERSON_ID_REQUIRED")
                .WithMessage("Patient person_id is required.")
                .Must(GuidValidator.BeValidNonEmptyGuid)
                .WithErrorCode("CORE_PUSH_PATIENT_PERSON_ID_INVALID")
                .WithMessage("Patient person_id must be a valid non-empty GUID.");

            RuleFor(payload => payload.CurrencyId)
                .MaximumLength(150)
                .When(payload => !string.IsNullOrWhiteSpace(payload.CurrencyId))
                .WithErrorCode("CORE_PUSH_PATIENT_CURRENCY_ID_TOO_LONG")
                .WithMessage("Patient currency_id has a maximum length of 150 characters.");
        });

        RuleSet("delete", AddIdentityRules);
    }

    private void AddIdentityRules()
    {
        RuleFor(payload => payload.MobileId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_PATIENT_MOBILE_ID_REQUIRED")
            .WithMessage("Patient mobile_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("CORE_PUSH_PATIENT_MOBILE_ID_INVALID")
            .WithMessage("Patient mobile_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.CoreId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_PATIENT_CORE_ID_REQUIRED")
            .WithMessage("Patient core_id is required.")
            .MaximumLength(150)
            .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
            .WithMessage("Patient core_id has a maximum length of 150 characters.");
    }
}
