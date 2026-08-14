using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.PaymentStatuses;

public sealed class CorePushPaymentStatusPayloadValidator : AbstractValidator<CorePushPaymentStatusPayload>
{
    public CorePushPaymentStatusPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PAYMENT_STATUS_CORE_ID_REQUIRED")
                .WithMessage("Payment status core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Payment status core_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.NameEn)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PAYMENT_STATUS_NAME_EN_REQUIRED")
                .WithMessage("Payment status name_en is required.")
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_PAYMENT_STATUS_NAME_EN_TOO_LONG")
                .WithMessage("Payment status name_en has a maximum length of 50 characters.");

            RuleFor(payload => payload.NameAr)
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_PAYMENT_STATUS_NAME_AR_TOO_LONG")
                .WithMessage("Payment status name_ar has a maximum length of 50 characters.");

            RuleFor(payload => payload.NameFr)
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_PAYMENT_STATUS_NAME_FR_TOO_LONG")
                .WithMessage("Payment status name_fr has a maximum length of 50 characters.");
        });

        RuleSet("delete", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PAYMENT_STATUS_CORE_ID_REQUIRED")
                .WithMessage("Payment status core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Payment status core_id has a maximum length of 150 characters.");
        });
    }
}
