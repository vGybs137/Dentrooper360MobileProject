using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Recalls;

public sealed class CorePushRecallPayloadValidator : AbstractValidator<CorePushRecallPayload>
{
    public CorePushRecallPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            AddCoreIdRules();

            RuleFor(payload => payload.ProviderId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_RECALL_PROVIDER_ID_REQUIRED")
                .WithMessage("Recall provider_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_RECALL_PROVIDER_ID_TOO_LONG")
                .WithMessage("Recall provider_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.PatientId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_RECALL_PATIENT_ID_REQUIRED")
                .WithMessage("Recall patient_id is required.")
                .Must(GuidValidator.BeValidNonEmptyGuid)
                .WithErrorCode("CORE_PUSH_RECALL_PATIENT_ID_INVALID")
                .WithMessage("Recall patient_id must be a valid non-empty GUID.");

            RuleFor(payload => payload.ServiceCode)
                .MaximumLength(50)
                .When(payload => !string.IsNullOrWhiteSpace(payload.ServiceCode))
                .WithErrorCode("CORE_PUSH_RECALL_SERVICE_CODE_TOO_LONG")
                .WithMessage("Recall service_code has a maximum length of 50 characters.");

            RuleFor(payload => payload.ServiceNameEn)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_RECALL_SERVICE_NAME_EN_REQUIRED")
                .WithMessage("Recall service_name_en is required.")
                .MaximumLength(255)
                .WithErrorCode("CORE_PUSH_RECALL_SERVICE_NAME_EN_TOO_LONG")
                .WithMessage("Recall service_name_en has a maximum length of 255 characters.");

            RuleFor(payload => payload.ServiceNameAr)
                .MaximumLength(255)
                .When(payload => !string.IsNullOrWhiteSpace(payload.ServiceNameAr))
                .WithErrorCode("CORE_PUSH_RECALL_SERVICE_NAME_AR_TOO_LONG")
                .WithMessage("Recall service_name_ar has a maximum length of 255 characters.");

            RuleFor(payload => payload.ServiceNameFr)
                .MaximumLength(255)
                .When(payload => !string.IsNullOrWhiteSpace(payload.ServiceNameFr))
                .WithErrorCode("CORE_PUSH_RECALL_SERVICE_NAME_FR_TOO_LONG")
                .WithMessage("Recall service_name_fr has a maximum length of 255 characters.");

            RuleFor(payload => payload.Interval)
                .NotNull()
                .WithErrorCode("CORE_PUSH_RECALL_INTERVAL_REQUIRED")
                .WithMessage("Recall interval is required.");

            RuleFor(payload => payload.ReminderInterval)
                .NotNull()
                .WithErrorCode("CORE_PUSH_RECALL_REMINDER_INTERVAL_REQUIRED")
                .WithMessage("Recall reminder_interval is required.");

            RuleFor(payload => payload.Date)
                .NotNull()
                .WithErrorCode("CORE_PUSH_RECALL_DATE_REQUIRED")
                .WithMessage("Recall date is required.");

            RuleFor(payload => payload.DueDate)
                .NotNull()
                .WithErrorCode("CORE_PUSH_RECALL_DUE_DATE_REQUIRED")
                .WithMessage("Recall due_date is required.");
        });

        RuleSet("delete", AddCoreIdRules);
    }

    private void AddCoreIdRules()
    {
        RuleFor(payload => payload.CoreId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_RECALL_CORE_ID_REQUIRED")
            .WithMessage("Recall core_id is required.")
            .MaximumLength(150)
            .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
            .WithMessage("Recall core_id has a maximum length of 150 characters.");
    }
}
