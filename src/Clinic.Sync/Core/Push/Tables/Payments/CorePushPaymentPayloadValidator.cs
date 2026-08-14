using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Payments;

public sealed class CorePushPaymentPayloadValidator : AbstractValidator<CorePushPaymentPayload>
{
    public CorePushPaymentPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            AddCoreIdRules();

            RuleFor(payload => payload.ProviderId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PAYMENT_PROVIDER_ID_REQUIRED")
                .WithMessage("Payment provider_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_PAYMENT_PROVIDER_ID_TOO_LONG")
                .WithMessage("Payment provider_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.PatientId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PAYMENT_PATIENT_ID_REQUIRED")
                .WithMessage("Payment patient_id is required.")
                .Must(GuidValidator.BeValidNonEmptyGuid)
                .WithErrorCode("CORE_PUSH_PAYMENT_PATIENT_ID_INVALID")
                .WithMessage("Payment patient_id must be a valid non-empty GUID.");

            RuleFor(payload => payload.TypeId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PAYMENT_TYPE_ID_REQUIRED")
                .WithMessage("Payment type_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_PAYMENT_TYPE_ID_TOO_LONG")
                .WithMessage("Payment type_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.MethodId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PAYMENT_METHOD_ID_REQUIRED")
                .WithMessage("Payment method_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_PAYMENT_METHOD_ID_TOO_LONG")
                .WithMessage("Payment method_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.CurrencyId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PAYMENT_CURRENCY_ID_REQUIRED")
                .WithMessage("Payment currency_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_PAYMENT_CURRENCY_ID_TOO_LONG")
                .WithMessage("Payment currency_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.StatusId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PAYMENT_STATUS_ID_REQUIRED")
                .WithMessage("Payment status_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_PAYMENT_STATUS_ID_TOO_LONG")
                .WithMessage("Payment status_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.Amount)
                .NotNull()
                .WithErrorCode("CORE_PUSH_PAYMENT_AMOUNT_REQUIRED")
                .WithMessage("Payment amount is required.");

            RuleFor(payload => payload.Date)
                .NotNull()
                .WithErrorCode("CORE_PUSH_PAYMENT_DATE_REQUIRED")
                .WithMessage("Payment date is required.");
        });

        RuleSet("delete", AddCoreIdRules);
    }

    private void AddCoreIdRules()
    {
        RuleFor(payload => payload.CoreId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_PAYMENT_CORE_ID_REQUIRED")
            .WithMessage("Payment core_id is required.")
            .MaximumLength(150)
            .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
            .WithMessage("Payment core_id has a maximum length of 150 characters.");
    }
}
