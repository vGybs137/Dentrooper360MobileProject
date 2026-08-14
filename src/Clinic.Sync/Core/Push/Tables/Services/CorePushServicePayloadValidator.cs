using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Services;

public sealed class CorePushServicePayloadValidator : AbstractValidator<CorePushServicePayload>
{
    public CorePushServicePayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            AddCoreIdRules();

            RuleFor(payload => payload.ProviderId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_SERVICE_PROVIDER_ID_REQUIRED")
                .WithMessage("Service provider_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_SERVICE_PROVIDER_ID_TOO_LONG")
                .WithMessage("Service provider_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.PatientId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_SERVICE_PATIENT_ID_REQUIRED")
                .WithMessage("Service patient_id is required.")
                .Must(GuidValidator.BeValidNonEmptyGuid)
                .WithErrorCode("CORE_PUSH_SERVICE_PATIENT_ID_INVALID")
                .WithMessage("Service patient_id must be a valid non-empty GUID.");

            RuleFor(payload => payload.StatusId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_SERVICE_STATUS_ID_REQUIRED")
                .WithMessage("Service status_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_SERVICE_STATUS_ID_TOO_LONG")
                .WithMessage("Service status_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.Code)
                .MaximumLength(50)
                .When(payload => !string.IsNullOrWhiteSpace(payload.Code))
                .WithErrorCode("CORE_PUSH_SERVICE_CODE_TOO_LONG")
                .WithMessage("Service code has a maximum length of 50 characters.");

            RuleFor(payload => payload.NameEn)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_SERVICE_NAME_EN_REQUIRED")
                .WithMessage("Service name_en is required.")
                .MaximumLength(255)
                .WithErrorCode("CORE_PUSH_SERVICE_NAME_EN_TOO_LONG")
                .WithMessage("Service name_en has a maximum length of 255 characters.");

            RuleFor(payload => payload.NameAr)
                .MaximumLength(255)
                .When(payload => !string.IsNullOrWhiteSpace(payload.NameAr))
                .WithErrorCode("CORE_PUSH_SERVICE_NAME_AR_TOO_LONG")
                .WithMessage("Service name_ar has a maximum length of 255 characters.");

            RuleFor(payload => payload.NameFr)
                .MaximumLength(255)
                .When(payload => !string.IsNullOrWhiteSpace(payload.NameFr))
                .WithErrorCode("CORE_PUSH_SERVICE_NAME_FR_TOO_LONG")
                .WithMessage("Service name_fr has a maximum length of 255 characters.");

            RuleFor(payload => payload.Date)
                .NotNull()
                .WithErrorCode("CORE_PUSH_SERVICE_DATE_REQUIRED")
                .WithMessage("Service date is required.");

            RuleFor(payload => payload.Fee)
                .NotNull()
                .WithErrorCode("CORE_PUSH_SERVICE_FEE_REQUIRED")
                .WithMessage("Service fee is required.");
        });

        RuleSet("delete", AddCoreIdRules);
    }

    private void AddCoreIdRules()
    {
        RuleFor(payload => payload.CoreId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_SERVICE_CORE_ID_REQUIRED")
            .WithMessage("Service core_id is required.")
            .MaximumLength(150)
            .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
            .WithMessage("Service core_id has a maximum length of 150 characters.");
    }
}
